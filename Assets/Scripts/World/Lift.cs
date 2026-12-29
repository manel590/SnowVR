using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SnowVR
{
    /// <summary>All 24 chairlifts of the resort: always running. The one of your run goes all the way up, and you can really ride it.</summary>
    [DefaultExecutionOrder(-30)] // before the game, so you and your chair always move in the same picture
    public class Lift : MonoBehaviour
    {
        public static Lift I { get; private set; }
        public const float Speed = 5;
        /// <summary>How far the rope has moved.</summary>
        public float phase;
        readonly List<Transform> chairs = new(); readonly List<Mesh> ropes = new(); readonly List<Renderer> others = new();
        /// <summary>The chair somebody sits in: its safety bar is down.</summary>
        public int mine = -1;
        Transform bar, built; float barAngle = -75;
        public readonly List<LiftLine> lines = new(); readonly List<(Vector3 at, float turn, int colour)> stations = new(); readonly List<(Vector3 at, float foot, int colour)> towers = new(); readonly List<(Vector3 at, int colour, GameObject words)> gates = new();

        /// <summary>Many copies of one shape, collected again for every picture.</summary>
        class Many
        {
            public Mesh mesh; public bool shadow; readonly Matrix4x4[] all = new Matrix4x4[600]; int n;
            public void Add(Matrix4x4 m) { if (n < all.Length) all[n++] = m; }
            public void Draw(Material mat, Bounds box, ref int draws, ref long triangles)
            {
                if (n == 0 || mesh == null) { n = 0; return; } Graphics.RenderMeshInstanced(new RenderParams(mat) { worldBounds = box, shadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off, receiveShadows = true }, mesh, 0, all, n);
                int k = shadow ? 2 : 1; draws += k; triangles += (long)n * k * mesh.GetIndexCount(0) / 3; n = 0;
            }
        }
        Many[] chairNear, chairMid, chairFar, guestNear, guestFar, foot, stationMid, stationNear, stationFar, gateNear, gateFar; Many top, topFar, pole, ladder, bars; readonly List<Many> everything = new();

        void Awake()
        {
            I = this; var a = Art.I;
            for (int i = 0; i < Count; i++) { var c = new GameObject("Chair").transform; c.SetParent(transform, false); chairs.Add(c); }
            bar = Art.Show("Bar", a.bar, a.paint, transform).transform; Many One(Mesh m, bool shadow) { var x = new Many { mesh = m, shadow = shadow }; everything.Add(x); return x; } Many[] Four(Mesh[] m, bool shadow) => System.Array.ConvertAll(m, q => One(q, shadow));
            chairNear = Four(a.chairs, true); chairMid = Four(a.chairsMid, false); chairFar = Four(a.chairsFar, false); stationNear = Four(a.stations, true); stationMid = Four(a.stationsMid, false); stationFar = Four(a.stationsFar, false); guestNear = Four(a.guests, false); guestFar = Four(a.guestsFar, false); foot = Four(a.towerBases, true); ladder = One(a.towerLadder, false); bars = One(a.bar, false); gateNear = Four(a.gates, true); gateFar = Four(a.gatesFar, false); top = One(a.towerTop, true); topFar = One(a.towerFar, false); pole = One(a.towerPole, false);
        }

        /// <summary>Towers, stations, gates and ropes for the mountain as it is shaped now.</summary>
        public void Build()
        {
            foreach (var m in ropes) Destroy(m); ropes.Clear(); others.Clear(); if (built != null) { built.gameObject.SetActive(false); Destroy(built.gameObject); } built = new GameObject("Built").transform; built.SetParent(transform, false); lines.Clear(); stations.Clear(); towers.Clear(); gates.Clear();
            for (int k = 0; k < Runs.Count; k++)
            {
                var l = k == Mountain.Lift ? LiftPath.Line : new LiftLine(k); lines.Add(l); int c = k / Runs.Each;
                stations.Add((new Vector3(l.x, l.supports[0].y - LiftLine.RopeHigh, LiftPath.BottomZ), 180, c)); stations.Add((new Vector3(l.x, l.supports[^1].y - LiftLine.RopeHigh, LiftPath.BottomZ - l.length), 0, c));
                for (int i = 2; i < l.supports.Count - 2; i++) { var s = l.supports[i]; var p = new Vector3(l.x, l.High(s.x), LiftPath.BottomZ - s.x); towers.Add((p, Mountain.Height(p.x, p.z) - 1, c)); }
                var g = new Vector3(l.x, Mountain.Height(l.x, Square.GateZ), Square.GateZ); var w = new GameObject("Gate words").transform; w.SetParent(built, false); w.SetPositionAndRotation(g, Quaternion.Euler(0, 180, 0));
                var name = Art.Text("Name", w, new Vector3(0.52f, 3.46f, -0.075f), 0.060f, new Color(0.055f, 0.085f, 0.15f)); name.text = Runs.Name(k); var sub = Art.Text("About", w, new Vector3(0.52f, 3.02f, -0.075f), 0.030f, new Color(0.27f, 0.32f, 0.40f)); sub.fontStyle = FontStyle.Normal; sub.text = Panel.Nice(Runs.Colour(k).name) + ", " + Runs.Kind(k).about; var no = Art.Text("Number", w, new Vector3(-1.62f, 3.27f, -0.085f), 0.072f, Color.white); no.text = Runs.Number(k).ToString();
                foreach (var t in new[] { name, sub, no }) t.gameObject.AddComponent<OneSided>(); gates.Add((g, c, w.gameObject));
            }
            Motor(new Vector3(Mountain.LiftX, 0, LiftPath.TopZ)); Motor(new Vector3(Mountain.LiftX, 0, LiftPath.BottomZ));
            // The long rope is cut every 300 m, so what is behind you isn't drawn. The others hang together, one mesh for every colour.
            var own = LiftPath.Line; for (float d = 0; d < own.length; d += 300) { var k = new MeshKit(); Cable(k, own, d, Mathf.Min(d + 300, own.length), 4, 6); Rope(k); }
            for (int c = 0; c < Track.All.Length; c++) { var k = new MeshKit(); foreach (var l in lines) if (l.lift / Runs.Each == c && l != own) Cable(k, l, 0, l.length, 11, 3); others.Add(Rope(k)); }
        }

        static void Cable(MeshKit k, LiftLine l, float from, float to, float step, int seg)
        {
            foreach (int side in new[] { -1, 1 }) { var p = new List<Vector3>(); for (float d = from; d < to - 0.5f; d += step) p.Add(l.Rope(d, side)); p.Add(l.Rope(to, side)); k.Sweep(p, _ => new Vector2(0.025f, 0.025f), Vector3.right, 2, seg, false, 0.42f); }
            // the rope goes around the wheel in the station
            foreach (bool low in new[] { true, false }) { float at = low ? 0 : l.length; if (at < from || at > to) continue; var c = new List<Vector3>(); for (int i = 0; i <= 12; i++) { float a = i * Mathf.PI / 12; c.Add(new Vector3(l.x + Mathf.Cos(a) * LiftLine.Half, l.supports[low ? 0 : ^1].y, LiftPath.BottomZ - at + (low ? 1 : -1) * Mathf.Sin(a) * LiftLine.Half)); } k.Sweep(c, _ => new Vector2(0.025f, 0.025f), Vector3.up, 2, seg, false, 0.42f); }
        }
        Renderer Rope(MeshKit k) { var mesh = k.Build("Rope"); ropes.Add(mesh); return Art.Show("Rope", mesh, Art.I.rope, built, false).GetComponent<Renderer>(); }

        /// <summary>One full round of the rope, slow stations included.</summary>
        public static float Cycle => LiftPath.Pace.length;
        public static int Count => Mathf.FloorToInt(Cycle / LiftPath.Spacing);
        static float Gap => Cycle / Count;

        void Motor(Vector3 at)
        {
            at.y = Mountain.Height(at.x, at.z) + 5; var s = new GameObject("Motor").AddComponent<AudioSource>(); s.transform.SetParent(built); s.transform.position = at;
            s.clip = Art.Clip("lift_motor"); s.loop = true; s.spatialBlend = 1; s.minDistance = 5; s.maxDistance = 90; s.rolloffMode = AudioRolloffMode.Linear; s.dopplerLevel = 0; s.volume = 0.6f; s.Play();
        }

        public static float At(int chair, float phase) => LiftPath.Pace.Place(phase + chair * Gap);
        public Transform Chair(int i) => chairs[i];
        public float Where(int i) => At(i, phase);

        /// <summary>Other guests sit in every third chair.</summary>
        public static bool Taken(int chair) => chair % 3 == 1;

        /// <summary>The next chair that comes to the people who wait at the bottom.</summary>
        public int NextToLoad()
        {
            int best = 0; float d = 1e9f;
            for (int i = 0; i < Count; i++) { if (Taken(i)) continue; float s = Mathf.Repeat(LiftPath.Load - 2.5f - Where(i), LiftPath.Loop); if (s < d) { d = s; best = i; } }
            return best;
        }

        void Update()
        {
            phase = Mathf.Repeat(phase + Speed * Body.Dt, Cycle); float t = Time.time;
            for (int i = 0; i < chairs.Count; i++) { var p = LiftPath.Chair(Where(i), out float turn); float swing = i == mine ? 0 : Mathf.Abs(p.z - LiftPath.BottomZ) < 25 ? 0.15f : 1.1f; chairs[i].SetPositionAndRotation(p, Quaternion.Euler(Mathf.Sin(t * 0.9f + i) * swing, turn, 0)); }
            bool on = mine >= 0; bar.gameObject.SetActive(on); if (!on) { barAngle = -75; return; }
            if (Where(mine) > LiftPath.Load + 7) barAngle = Mathf.MoveTowards(barAngle, 0, 45 * Time.deltaTime); bar.SetPositionAndRotation(chairs[mine].TransformPoint(new Vector3(0, -2.32f, -0.36f)), chairs[mine].rotation * Quaternion.Euler(barAngle, 0, 0));
        }

        /// <summary>Draws every lift: close things with all their details, far things simply, things behind you not at all.</summary>
        public (int draws, long triangles) Draw(Plane[] view, Vector3 eye)
        {
            bool Seen(Vector3 p, float r) { for (int i = 0; i < 6; i++) if (view[i].GetDistanceToPoint(p) < -r) return false; return true; }
            void Put(Vector3 p, Quaternion q, int c) { var mid = p + Vector3.down * 1.6f; float d = (mid - eye).sqrMagnitude; if (d > 260 * 260 || !Seen(mid, 2.4f)) return; (d < 11 * 11 ? chairNear : d < 40 * 40 ? chairMid : chairFar)[c].Add(Matrix4x4.TRS(p, q, Vector3.one)); }
            // Two or three people in one chair, always the same ones. Their safety bar is down.
            void Sitting(Vector3 p, Quaternion q, int who) { var mid = p + Vector3.down * 2.6f; float d = (mid - eye).sqrMagnitude; if (d > 150 * 150 || !Seen(mid, 2)) return; for (int i = 0; i < 4; i++) { int h = who * 7 + i * 5; if (h % 3 == 0) continue; (d < 34 * 34 ? guestNear : guestFar)[h % 4].Add(Matrix4x4.TRS(p + q * new Vector3(-0.825f + 0.55f * i, 0, 0), q, Vector3.one)); } if (d < 26 * 26) bars.Add(Matrix4x4.TRS(p + q * new Vector3(0, -2.32f, -0.36f), q, Vector3.one)); }
            for (int i = 0; i < chairs.Count; i++) { Put(chairs[i].position, chairs[i].rotation, Mountain.Now); float s = Where(i); if (Taken(i) && i != mine && s > LiftPath.Load + 1 && s < LiftPath.Loop / 2 - 14) Sitting(chairs[i].position, chairs[i].rotation, i); }
            bool village = eye.z > LiftPath.BottomZ - 900; foreach (var r in others) if (r.enabled != village) r.enabled = village; if (village) foreach (var l in lines) { if (l.lift == Mountain.Lift) continue; int each = Mathf.FloorToInt(l.pace.length / LiftPath.Spacing); float gap = l.pace.length / each; for (int i = 0; i < each; i++) { float s = l.pace.Place(phase + i * gap + l.lift * 9); var p = l.Chair(s, out float yaw); var q = Quaternion.Euler(0, yaw, 0); Put(p, q, l.lift / Runs.Each); if ((i + l.lift) % 3 != 0 && s > LiftPath.Load + 1 && s < l.length - 8) Sitting(p, q, i + l.lift * 3); } }
            foreach (var (at, turn, c) in stations) { float d = (at - eye).sqrMagnitude; if (d > 1100 * 1100 || !Seen(at + Vector3.up * 3, 9)) continue; (d < 15 * 15 ? stationNear : d < 52 * 52 ? stationMid : stationFar)[c].Add(Matrix4x4.TRS(at, Quaternion.Euler(0, turn, 0), Vector3.one)); }
            foreach (var (at, low, c) in towers) { float d = (at - eye).sqrMagnitude; if (d > 1100 * 1100 || !Seen(at + Vector3.down * 5, 11)) continue; (d < 26 * 26 ? top : topFar).Add(Matrix4x4.TRS(at, Quaternion.identity, Vector3.one)); pole.Add(Matrix4x4.TRS(new Vector3(at.x, low, at.z), Quaternion.identity, new Vector3(1, at.y + 0.4f - low, 1)));
                var ground = new Vector3(at.x, low + 1, at.z); float g = (ground - eye).sqrMagnitude; if (g < 130 * 130) foot[c].Add(Matrix4x4.TRS(ground, Quaternion.identity, Vector3.one)); if (g < 70 * 70) { float tall = at.y - 0.4f - ground.y - 2.1f; int n = Mathf.Max(1, Mathf.RoundToInt(tall / 2)); for (int i = 0; i < n; i++) ladder.Add(Matrix4x4.TRS(ground + Vector3.up * (2.1f + i * tall / n), Quaternion.identity, new Vector3(1, tall / n / 2, 1))); } }
            foreach (var (at, c, words) in gates) { float d = (at - eye).sqrMagnitude; bool read = d < 62 * 62; if (words.activeSelf != read) words.SetActive(read); if (d > 600 * 600 || !Seen(at + Vector3.up * 2, 4)) continue; (d < 13 * 13 ? gateNear : gateFar)[c].Add(Matrix4x4.TRS(at, Quaternion.Euler(0, 180, 0), Vector3.one)); }
            int draws = 0; long tris = 0; var box = new Bounds(eye, Vector3.one * 2600); foreach (var m in everything) m.Draw(Art.I.paint, box, ref draws, ref tris); return (draws, tris);
        }
    }
}
