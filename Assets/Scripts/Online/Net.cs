using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;

namespace SnowVR
{
    public enum Msg : byte { Hello, Welcome, Left, Pose, Seed, Start, Clock }

    /// <summary>
    /// Skiing together. Everybody rides on their own headset and tells the others where they are, 20 times a second.
    /// The run is one number (the seed), so everybody has the same track colour, trees, jumps and weather.
    /// </summary>
    public class Net : MonoBehaviour
    {
        /// <summary>First two bytes of every message: this is SnowVR, this version. Other games' rooms are ignored.</summary>
        public const byte Mark = 0x5E, Version = 6;
        public static readonly string[] Names = { "RED", "BLUE", "YELLOW", "GREEN" };

        public static Net I { get; private set; }
        public static bool Online => I != null && I.ready;
        public static bool Host => Online && I.link.IsHost;
        public static string Problem = "";
        /// <summary>The newest mountain anybody in the room went to.</summary>
        public static int RoomSeed;

        public string Code => link != null ? link.Code : "";
        public int Me { get; private set; }
        public bool Busy { get; private set; }
        public readonly Dictionary<int, Rider> riders = new();
        public int Friends => riders.Count;
        NetLink link; bool ready; float nextPose, nextClock, giveUp;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Fresh() { I = null; Problem = ""; RoomSeed = 0; }
        static Net Make() => I != null ? I : I = new GameObject("Net").AddComponent<Net>();

        public static Task HostOnline() => Make().Begin(NetLink.HostOnline, true);
        public static Task JoinOnline(string code) => Make().Begin(() => NetLink.JoinOnline(code), false);
        public static Task HostLocal(ushort port) => Make().Begin(() => Task.FromResult(NetLink.HostLocal(port)), true);
        public static Task JoinLocal(ushort port) => Make().Begin(() => Task.FromResult(NetLink.JoinLocal(port)), false);

        async Task Begin(Func<Task<NetLink>> open, bool host)
        {
            if (Busy || link != null) return; Busy = true; Problem = "Connecting...";
            try
            {
                var l = await open(); if (this == null) { l.Dispose(); return; }
                link = l; link.Got += OnGot; link.Joined += OnJoined; link.Left += OnLeft; giveUp = Time.unscaledTime + 15;
                if (host) { Me = 0; RoomSeed = Game.I.Seed; ready = true; Busy = false; Problem = ""; Game.I.RemakeCrew(); }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Net] " + e); Busy = false; Problem = !host && e is Unity.Services.Relay.RelayServiceException ? "No room with that code" : "Can't connect. Is the Wi-Fi on?";
            }
        }

        public static void Leave(string why = "")
        {
            if (I == null || I.link == null) return; I.link.Dispose(); I.link = null; bool was = I.ready; I.ready = I.Busy = false; I.Me = 0; Problem = why; foreach (var r in I.riders.Values) if (r != null) Destroy(r.gameObject); I.riders.Clear();
            if (was && Game.I != null && Game.I.mode == Mode.Lodge) Game.I.ToVillage();
        }

        void OnJoined(int id) { if (!link.IsHost) link.Send(0, Pack(Msg.Hello, null)); } // the host answers only to a SnowVR hello
        void OnLeft(int id)
        {
            if (!link.IsHost) { Leave(ready ? "The room was closed" : "Can't reach that room"); return; }
            Forget(id); link.SendAll(Pack(Msg.Left, w => w.Write((byte)id)));
        }
        void Forget(int id) { if (riders.TryGetValue(id, out var r) && r != null) Destroy(r.gameObject); riders.Remove(id); }

        // ---------- Messages ----------

        public static byte[] Pack(Msg m, Action<BinaryWriter> body, int from = -1)
        {
            using var s = new MemoryStream(); using var w = new BinaryWriter(s); w.Write(Mark); w.Write(Version); w.Write((byte)m); w.Write((byte)(from >= 0 ? from : I != null ? I.Me : 0)); body?.Invoke(w); w.Flush(); return s.ToArray();
        }
        static void Send(Msg m, Action<BinaryWriter> body, bool sure = true) { if (Online) I.link.SendAll(Pack(m, body), sure); }
        public static void SendSeed(int s) => Send(Msg.Seed, w => w.Write(s));
        /// <summary>lift: I take the chairlift to this mountain, come along! Otherwise: I start skiing at the top.</summary>
        public static void SendStart(int s, bool lift) => Send(Msg.Start, w => { w.Write(s); w.Write(lift); });

        void OnGot(int from, byte[] data)
        {
            if (data.Length < 4 || data[0] != Mark) return;
            if (data[1] != Version) { if (!link.IsHost) Leave("Update the game: your friend has another version"); return; }
            var m = (Msg)data[2];
            if (link.IsHost)
            {
                data[3] = (byte)from; // nobody can pretend to be somebody else
                if (m == Msg.Hello) { link.Send(from, Pack(Msg.Welcome, w => { w.Write((byte)from); w.Write(RoomSeed); w.Write(Lift.I.phase); })); return; }
                if (m != Msg.Pose && m != Msg.Seed && m != Msg.Start) return;
                link.SendAll(data, m != Msg.Pose, from);
            }
            using var s = new MemoryStream(data, 3, data.Length - 3); using var r = new BinaryReader(s); int who = r.ReadByte();
            try { Handle(m, who, r); } catch (EndOfStreamException) { Debug.LogWarning("[Net] broken message " + m); }
        }

        void Handle(Msg m, int who, BinaryReader r)
        {
            if (m == Msg.Welcome) { Me = Mathf.Clamp(r.ReadByte(), 1, 3); RoomSeed = r.ReadInt32(); Clock(r.ReadSingle(), true); ready = true; Busy = false; Problem = ""; Game.I.JoinedRoom(RoomSeed); return; }
            if (!ready || who > NetLink.MaxGuests) return;
            switch (m)
            {
                case Msg.Left: Forget(r.ReadByte()); break;
                case Msg.Seed: RoomSeed = Mathf.Max(RoomSeed, r.ReadInt32()); break;
                case Msg.Start: { int s = r.ReadInt32(); bool lift = r.ReadBoolean(); if (s < 0) break; RoomSeed = Mathf.Max(RoomSeed, s); Game.I.Follow(s, lift); break; }
                case Msg.Clock: Clock(r.ReadSingle(), false); break;
                case Msg.Pose:
                    if (who == Me) break; var p = RiderPose.Read(r); if (riders.TryGetValue(who, out var f) && f != null && f.outfit.body != p.outfit.body) { Destroy(f.gameObject); f = null; } if (f == null) { riders[who] = f = Rider.Make(Names[who], p.outfit, true); f.remote = true; } if (!f.outfit.Same(p.outfit)) f.Dress(p.outfit); if (Track.Of(p.seed) != Mountain.Now) { var away = Vector3.down * 3000; p.pos += away; p.head += away; p.left += away; p.right += away; } f.Show(p); break; // on another mountain: out of sight
            }
        }

        // The chairs must be at the same place for everybody, or you couldn't sit together.
        static void Clock(float phase, bool now) { if (float.IsNaN(phase) || Lift.I == null) return; float off = Mathf.Repeat(phase - Lift.I.phase + Lift.Cycle / 2, Lift.Cycle) - Lift.Cycle / 2; Lift.I.phase = Mathf.Repeat(Lift.I.phase + (now || Mathf.Abs(off) > 5 ? off : off * 0.1f), Lift.Cycle); }

        /// <summary>The chair of a friend who has just sat down, or -1.</summary>
        public static int FriendChair()
        {
            if (Online) foreach (var r in I.riders.Values) if (r != null && r.target.mode == Mode.Lift) { int c = Mathf.RoundToInt(r.target.liftAt); if (c >= 0 && c < Lift.Count && Lift.I.Where(c) < 120) return c; }
            return -1;
        }

        void Update()
        {
            if (link == null) return; link.Update(); if (link != null && link.Lost) { Leave("The room was closed"); return; } if (link == null) return;
            float now = Time.unscaledTime; if (!ready) { if (now > giveUp) Leave("No SnowVR room with that code"); return; }
            if (now >= nextPose) { nextPose = now + 0.05f; var p = Game.I.MyPose(); Send(Msg.Pose, p.Write, false); }
            if (link.IsHost && now >= nextClock) { nextClock = now + 2; Send(Msg.Clock, w => w.Write(Lift.I.phase)); }
        }

        void OnDestroy() { link?.Dispose(); link = null; ready = false; if (I == this) I = null; }
    }
}
