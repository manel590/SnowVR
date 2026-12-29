using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Collections;
using Unity.Networking.Transport;
using Unity.Networking.Transport.Relay;
using Unity.Networking.Transport.Utilities;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;

namespace SnowVR
{
    /// <summary>
    /// The wire between headsets. One player hosts, the others connect to them, either through Unity's Relay
    /// (over the internet, with a join code) or directly (tests on one PC). Peer 0 is the host, guests are 1 to 3.
    /// </summary>
    public sealed class NetLink : IDisposable
    {
        public const int MaxGuests = 3;

        class Peer { public int id; public NetworkConnection connection; public readonly Queue<byte[]> waiting = new(); public bool open; }

        NetworkDriver driver;
        NetworkPipeline reliable;
        readonly List<Peer> peers = new();
        public bool IsHost { get; private set; }
        public string Code { get; private set; } = "";

        public event Action<int> Joined, Left;
        public event Action<int, byte[]> Got;

        static NetworkSettings Settings()
        {
            var s = new NetworkSettings();
            s.WithNetworkConfigParameters(connectTimeoutMS: 1000, maxConnectAttempts: 15, disconnectTimeoutMS: 20000);
            s.WithReliableStageParameters(windowSize: 64);
            return s;
        }

        void Open(NetworkSettings s)
        {
            driver = NetworkDriver.Create(s);
            reliable = driver.CreatePipeline(typeof(ReliableSequencedPipelineStage));
        }

        static async Task SignIn()
        {
            if (UnityServices.State != ServicesInitializationState.Initialized) await UnityServices.InitializeAsync();
            // No account or name needed: every headset just gets an anonymous number.
            if (!AuthenticationService.Instance.IsSignedIn) await AuthenticationService.Instance.SignInAnonymouslyAsync();
        }

        /// <summary>Opens a room on the internet. Code is what friends type.</summary>
        public static async Task<NetLink> HostOnline()
        {
            await SignIn();
            var a = await RelayService.Instance.CreateAllocationAsync(MaxGuests);
            var code = await RelayService.Instance.GetJoinCodeAsync(a.AllocationId);
            var data = a.ToRelayServerData("dtls");
            var s = Settings();
            s.WithRelayParameters(ref data);
            var l = new NetLink { IsHost = true, Code = code };
            l.Open(s);
            l.StartListening(NetworkEndpoint.AnyIpv4);
            return l;
        }

        public static async Task<NetLink> JoinOnline(string code)
        {
            await SignIn();
            var a = await RelayService.Instance.JoinAllocationAsync(code);
            var data = a.ToRelayServerData("dtls");
            var s = Settings();
            s.WithRelayParameters(ref data);
            var l = new NetLink { Code = code };
            l.Open(s);
            l.ConnectTo(data.Endpoint);
            return l;
        }

        public static NetLink HostLocal(ushort port)
        {
            var l = new NetLink { IsHost = true, Code = "LOCAL" };
            l.Open(Settings());
            l.StartListening(NetworkEndpoint.LoopbackIpv4.WithPort(port));
            return l;
        }

        public static NetLink JoinLocal(ushort port)
        {
            var l = new NetLink { Code = "LOCAL" };
            l.Open(Settings());
            l.ConnectTo(NetworkEndpoint.LoopbackIpv4.WithPort(port));
            return l;
        }

        void StartListening(NetworkEndpoint at)
        {
            if (driver.Bind(at) != 0 || driver.Listen() != 0) { Dispose(); throw new Exception("Could not open the room."); }
        }

        void ConnectTo(NetworkEndpoint at) => peers.Add(new Peer { id = 0, connection = driver.Connect(at) });

        public void Send(int to, byte[] data, bool mustArrive = true)
        {
            foreach (var p in peers)
            {
                if (!p.open || p.id != to) continue;
                if (mustArrive) { p.waiting.Enqueue(data); Flush(p); }
                else TrySend(p, NetworkPipeline.Null, data);
            }
        }

        public void SendAll(byte[] data, bool mustArrive = true, int except = -1)
        {
            for (int i = 0; i < peers.Count; i++) if (peers[i].id != except) Send(peers[i].id, data, mustArrive);
        }

        bool TrySend(Peer p, NetworkPipeline pipe, byte[] data)
        {
            if (driver.BeginSend(pipe, p.connection, out var w) != 0) return false;
            using var bytes = new NativeArray<byte>(data, Allocator.Temp);
            w.WriteBytes(bytes);
            return driver.EndSend(w) >= 0;
        }

        void Flush(Peer p) { while (p.waiting.Count > 0 && TrySend(p, reliable, p.waiting.Peek())) p.waiting.Dequeue(); }

        /// <summary>The internet room itself is gone (long sleep, no Wi-Fi).</summary>
        public bool Lost => driver.IsCreated && driver.GetRelayConnectionStatus() == RelayConnectionStatus.AllocationInvalid;

        public void Update()
        {
            if (!driver.IsCreated) return;
            driver.ScheduleUpdate().Complete();
            if (IsHost)
            {
                NetworkConnection c;
                while ((c = driver.Accept()) != default)
                {
                    int id = 1;
                    while (peers.Exists(p => p.id == id)) id++;
                    if (id > MaxGuests) { driver.Disconnect(c); continue; }
                    peers.Add(new Peer { id = id, connection = c, open = true });
                    Joined?.Invoke(id);
                }
            }
            for (int i = peers.Count - 1; i >= 0 && driver.IsCreated; i--)
            {
                var p = peers[i];
                NetworkEvent.Type e;
                while (driver.IsCreated && (e = driver.PopEventForConnection(p.connection, out var r)) != NetworkEvent.Type.Empty)
                {
                    if (e == NetworkEvent.Type.Connect) { p.open = true; Joined?.Invoke(p.id); }
                    else if (e == NetworkEvent.Type.Data)
                    {
                        using var bytes = new NativeArray<byte>(r.Length, Allocator.Temp);
                        r.ReadBytes(bytes);
                        Got?.Invoke(p.id, bytes.ToArray());
                    }
                    else if (e == NetworkEvent.Type.Disconnect) { p.open = false; peers.Remove(p); Left?.Invoke(p.id); break; }
                }
                if (driver.IsCreated && p.open) Flush(p);
            }
        }

        public void Dispose()
        {
            if (!driver.IsCreated) return;
            foreach (var p in peers) driver.Disconnect(p.connection);
            driver.ScheduleUpdate().Complete(); // so the others hear it straight away
            driver.Dispose();
            peers.Clear();
        }
    }
}