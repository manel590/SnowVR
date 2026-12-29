using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SnowVR
{
    /// <summary>Many copies of one shape, drawn together. Only what is in front of you and close enough is drawn.</summary>
    public class Crowd
    {
        public Mesh mesh; public Material mat; public Matrix4x4[] all; public Bounds box; public float range = 9999; public bool shadows;

        public static void Fill(List<Crowd> into, Mesh mesh, Material mat, List<Matrix4x4> all, float range, bool shadows = false, float strip = 150)
        {
            var parts = new Dictionary<int, List<Matrix4x4>>();
            foreach (var m in all) { int k = Mathf.FloorToInt(m.m23 / strip) * 2 + (m.m03 > Mountain.Center(m.m23) ? 1 : 0); if (!parts.TryGetValue(k, out var l)) parts[k] = l = new(); l.Add(m); }
            foreach (var l in parts.Values)
                for (int s = 0; s < l.Count; s += 500)
                {
                    var a = l.GetRange(s, Mathf.Min(500, l.Count - s)).ToArray(); var b = new Bounds(a[0].GetColumn(3), Vector3.zero);
                    foreach (var m in a) { var q = mesh.bounds; b.Encapsulate(m.MultiplyPoint3x4(q.min)); b.Encapsulate(m.MultiplyPoint3x4(q.max)); }
                    b.Expand(1); into.Add(new Crowd { mesh = mesh, mat = mat, all = a, box = b, range = range, shadows = shadows });
                }
        }

        public bool Draw(Plane[] view, Vector3 eye)
        {
            if (box.SqrDistance(eye) > range * range || !GeometryUtility.TestPlanesAABB(view, box)) return false;
            Graphics.RenderMeshInstanced(new RenderParams(mat) { worldBounds = box, shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off, receiveShadows = true }, mesh, 0, all);
            return true;
        }
    }

    /// <summary>The mountain you see: chooses detailed or simple snow by distance, plants the forest, and builds this run's jumps.</summary>
    public class World : MonoBehaviour
    {
        public static World I { get; private set; }
        /// <summary>One mountain for every colour. Only one is switched on.</summary>
        public GameObject[] tracks;
        public Renderer[] near, far; // strips of snow, 50 m each, one colour after the other
        public float firstZ = -300, strip = 50;
        /// <summary>Whose eyes we draw for (the tests use other cameras).</summary>
        public Camera eye;
        public RunPlan Plan { get; private set; }
        public int Drawn { get; private set; }
        public long DrawnTriangles { get; private set; }

        readonly List<Crowd> crowds = new(), fixedCrowds = new();
        readonly List<GameObject> jumps = new(); readonly List<(Renderer r, int track)> houses = new();
        const float Close = 42;
        readonly Matrix4x4[][] closeTrees = { new Matrix4x4[200], new Matrix4x4[200], new Matrix4x4[200] };
        readonly Plane[] view = new Plane[6];
        Dictionary<int, List<int>> treesAt;

        void Awake()
        {
            I = this; old = new List<GameObject>[tracks.Length]; for (int i = 0; i < old.Length; i++) { old[i] = new(); foreach (Transform t in tracks[i].transform) if (t.name == "OldTracks") old[i].Add(t.gameObject); }
            for (int i = 0; i < tracks.Length; i++) foreach (Transform t in tracks[i].transform) foreach (Transform c in t) if ((c.name is "Wood" or "Paint" or "Glow") && c.TryGetComponent<Renderer>(out var r)) houses.Add((r, i));
        }

        int shaped = -1, lift = -1;
        void Shape()
        {
            if (lift != Mountain.Lift && Lift.I != null) { lift = Mountain.Lift; Lift.I.Build(); } if (shaped == Mountain.Now) return; shaped = Mountain.Now; for (int i = 0; i < tracks.Length; i++) tracks[i].SetActive(i == shaped); fixedCrowds.Clear();
            var a = Art.I != null ? Art.I : FindFirstObjectByType<Art>();
            var poles = new List<Matrix4x4>(); var lamps = new List<Matrix4x4>(); int side = 1;
            for (float z = 26; z < Mountain.Finish - 30; z += 26) foreach (int s in new[] { -1, 1 }) poles.Add(Matrix4x4.Translate(Mountain.On(s * (Mountain.HalfWidth(z) + 0.7f), z)));
            for (float z = 12; z < Mountain.Finish + 30; z += LampGap, side = -side) lamps.Add(LampAt(z, side)); foreach (var q in VillageLamps) lamps.Add(q);
            Crowd.Fill(fixedCrowds, a.edgePoles[shaped], a.paint, poles, 170); Crowd.Fill(fixedCrowds, a.lamp, a.paint, lamps, 420); Crowd.Fill(fixedCrowds, a.lampGlow, a.glow, lamps, 1500);
            Town.Build();
            Gondola.Build(transform, fixedCrowds, a);
        }

        public const float LampGap = 48;
        /// <summary>The lamps on the square in front of the lodge.</summary>
        static readonly float[] lampsAt = { -170, -135, -100, -65, -30, 30, 62, 92.5f, 118, 148, 180 }; static Matrix4x4[] villageLamps; static int lampsFor = -1;
        public static Matrix4x4[] VillageLamps { get { if (lampsFor == Mountain.Now) return villageLamps; lampsFor = Mountain.Now; var l = villageLamps = new Matrix4x4[lampsAt.Length]; for (int i = 0; i < l.Length; i++) { float x = lampsAt[i], z = Mountain.VillageZ - 13; l[i] = Matrix4x4.TRS(new Vector3(x, Mountain.Height(x, z), z), Quaternion.Euler(0, 90, 0), Vector3.one); } return l; } }
        public static Matrix4x4 LampAt(float z, int side) { var p = Mountain.On(side * (Mountain.HalfWidth(z) + 2.4f), z); return Matrix4x4.TRS(p, Quaternion.Euler(0, Mountain.Direction(z) + (side > 0 ? 180 : 0), 0), Vector3.one); }

        /// <summary>Changes the mountain to a new run.</summary>
        public void Dress(RunPlan plan)
        {
            Shader.SetGlobalFloat("_Fresh", plan.fresh); if (Plan != null && Plan.seed == plan.seed) { Plan = plan; return; }
            Plan = plan; var a = Art.I; Shape(); foreach (Transform t in tracks[shaped].transform) if (t.name == "OldTracks") t.gameObject.SetActive(plan.fresh < 0.5f); // new snow has covered them
            crowds.Clear(); foreach (var g in jumps) { Destroy(g.GetComponent<MeshFilter>().sharedMesh); Destroy(g); } jumps.Clear();
            var trees = new[] { new List<Matrix4x4>(), new List<Matrix4x4>(), new List<Matrix4x4>() };
            treesAt = new();
            for (int i = 0; i < plan.trees.Count; i++)
            {
                var t = plan.trees[i]; trees[t.kind].Add(Place(t));
                int k = Mathf.FloorToInt(t.at.z / 20); if (!treesAt.TryGetValue(k, out var l)) treesAt[k] = l = new(); l.Add(i);
            }
            // Forest you can never reach, further up and down the sides.
            var r = new System.Random(plan.seed + 1);
            for (int i = 0; i < 4600; i++)
            {
                float z = -200 + (float)r.NextDouble() * 2050, u = (r.Next(2) == 0 ? -1 : 1) * (150 + (float)r.NextDouble() * 165), x = Mountain.Center(z) + u;
                if (LiftLine.Under(x, z, 7) || Mountain.Village(x, z) > 0.02f || Landmarks.At(x, z) || Mountain.Noise(x / 70, z / 70) < Mathf.Lerp(0.30f, -0.12f, Mountain.Smooth(350, 1200, z))) continue;
                trees[i % 3].Add(Matrix4x4.TRS(new Vector3(x, Mountain.Height(x, z) - 0.2f, z), Quaternion.Euler(0, i * 77, 0), Vector3.one * (0.9f + 0.7f * (float)r.NextDouble())));
            }
            for (int k = 0; k < 3; k++) Crowd.Fill(crowds, a.firFar[k], a.firs[k], trees[k], 1500);
            foreach (int kind in new[] { 0, 1 }) { var l = new List<Matrix4x4>(); for (int i = kind; i < plan.rocks.Count; i += 2) { var q = plan.rocks[i]; l.Add(Matrix4x4.TRS(q.at, Quaternion.Euler(0, q.turn, 0), Vector3.one * q.size)); } Crowd.Fill(crowds, a.rocks[kind], a.rockSnow, l, 500, true); }
            foreach (var k in plan.kickers) { var go = Art.Show("Jump", JumpMesh(plan, k), a.snow, transform); jumps.Add(go); }
            foreach (var q in plan.rails) jumps.Add(Art.Show("Rail", Props.Rail(q).Build("Rail"), a.paint, transform));
        }

        // ---------- shade of the whole forest ----------
        // Real shadows only reach 38 m. Farther away every tree lays a soft painted shadow on the snow.
        readonly List<GameObject> shades = new(); Vector3 shadeDir; int shadeSeed = int.MinValue;

        public void Shade(Vector3 sun, float strong)
        {
            if (Plan == null) return; if (strong > 0 && shadeSeed == Plan.seed && (shadeDir - sun).sqrMagnitude < 1e-5f) return; shadeSeed = Plan.seed; shadeDir = sun;
            foreach (var g in shades) { Destroy(g.GetComponent<MeshFilter>().sharedMesh); Destroy(g); } shades.Clear(); if (strong <= 0) return;
            var flat = new Vector3(sun.x, 0, sun.z); float drop = -sun.y / flat.magnitude; flat.Normalize(); var side = new Vector3(flat.z, 0, -flat.x); var kits = new Dictionary<int, MeshKit>(); const int N = 5;
            foreach (var t in Plan.trees)
            {
                if (Mathf.Abs(t.at.x - Mountain.Center(t.at.z)) > Mountain.HalfWidth(t.at.z) + 62) continue; int key = Mathf.FloorToInt(t.at.z / 120); if (!kits.TryGetValue(key, out var k)) kits[key] = k = new MeshKit();
                float tall = t.size * 9, len = Mathf.Min(tall / Mathf.Max(0.12f, drop), 34), w = t.size * 2.5f, tip = len * drop / tall; int f = k.v.Count;
                for (int i = 0; i <= N; i++) for (int s = -1; s <= 1; s += 2) { float a = i / (float)N; var p = t.at + flat * (a * len) + side * (s * w); p.y = Mountain.Height(p.x, p.z) + 0.07f; k.v.Add(p); k.n.Add(Vector3.up); k.c.Add(new Color(1, 1, 1, strong * (1 - 0.35f * a))); k.uv.Add(new Vector2(s * 0.5f + 0.5f, a * Mathf.Min(1, tip) * 0.98f + 0.01f)); }
                for (int i = 0; i < N; i++) { int a = f + i * 2; k.t.AddRange(new[] { a, a + 2, a + 1, a + 1, a + 2, a + 3 }); }
            }
            foreach (var k in kits.Values) shades.Add(Art.Show("Shade", k.Build("Shade"), Art.I.treeShade, transform, false));
        }

        static Matrix4x4 Place(RunPlan.Tree t) => Matrix4x4.TRS(t.at, Quaternion.Euler(0, t.turn, 0), new Vector3(t.size, t.size * 1.12f, t.size));

        static Mesh JumpMesh(RunPlan plan, RunPlan.Kicker k)
        {
            var m = new MeshKit(); const int A = 14, B = 12; float w = k.width / 2;
            Vector3 At(int i, int j, bool ground) { float z = k.at.y + k.length * Mathf.Min(i / (float)A, 0.9995f), u = k.at.x + (j * 2f / B - 1) * w * 0.9995f, x = Mountain.Center(z) + u; return new Vector3(x, (ground ? Mountain.Height(x, z) - 0.25f : plan.Height(x, z)) + 0.012f, z); }
            for (int i = 0; i <= A; i++) for (int j = 0; j <= B; j++) { var p = At(i, j, false); m.v.Add(p); float e = 0.2f; m.n.Add(new Vector3(plan.JumpHeight(p.x - e, p.z) - plan.JumpHeight(p.x + e, p.z), 2 * e, plan.Height(p.x, p.z - 2 * e) - plan.Height(p.x, p.z)).normalized); m.c.Add(new Color(0.15f, 0, i >= A - 1 ? 1 : (j == 1 || j == B - 1) && i > 2 ? 0.8f : 0, 0)); m.uv.Add(new Vector2(j * 2f / B * w, p.z)); }
            for (int i = 0; i < A; i++) for (int j = 0; j < B; j++) { int a = i * (B + 1) + j, b = a + B + 1; m.t.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 }); }
            m.paint = new Color(1, 0, 0, 0);
            for (int j = 0; j < B; j++) m.Quad(At(A, j + 1, true), At(A, j + 1, false), At(A, j, false), At(A, j, true));
            return m.Build("Jump");
        }

        List<GameObject>[] old;
        /// <summary>Small things on the snow are only drawn when you are close enough to see them.</summary>
        static void Near(List<GameObject> all, Vector3 eye, float range) { foreach (var g in all) if (g != null) { var r = g.GetComponent<Renderer>(); bool see = r.bounds.SqrDistance(eye) < range * range; if (r.enabled != see) r.enabled = see; } }

        void DrawAll(List<Crowd> l, Vector3 p) { for (int i = 0; i < l.Count; i++) { var c = l[i]; if (c.Draw(view, p)) { Drawn++; DrawnTriangles += c.all.Length * c.mesh.GetIndexCount(0) / 3; } } }

        void LateUpdate() => Draw(eye != null ? eye : Camera.main);

        /// <summary>Draws the forest and everything repeated for this camera, in this picture.</summary>
        public void Draw(Camera cam)
        {
            if (cam == null || Plan == null) return;
            GeometryUtility.CalculateFrustumPlanes(cam, view);
            // Two eyes see a bit more than one camera: open the view on the sides.
            for (int i = 0; i < 4; i++) { var n = view[i].normal; n = (n + cam.transform.forward * 0.12f).normalized; view[i] = new Plane(n, cam.transform.position - cam.transform.forward * 0.6f); }
            var p = cam.transform.position; Drawn = 0; DrawnTriangles = 0;
            int strips = near.Length / tracks.Length; for (int s = 0, i = strips * shaped; s < strips; s++, i++) { float z0 = firstZ + s * strip, d = p.z < z0 ? z0 - p.z : p.z > z0 + strip ? p.z - z0 - strip : 0; bool close = d < 105; if (near[i].enabled != close) { near[i].enabled = close; far[i].enabled = !close; } }
            foreach (var (r, k) in houses) if (k == shaped) { bool see = (r.transform.position - p).sqrMagnitude < 650 * 650; if (r.enabled != see) r.enabled = see; } // from far away only the snowy roofs
            Near(jumps, p, 420); Near(shades, p, 520); Near(old[shaped], p, 420);
            DrawAll(fixedCrowds, p); DrawAll(crowds, p); if (Lift.I != null) { var (d, t) = Lift.I.Draw(view, p); Drawn += d; DrawnTriangles += t; } { var (d, t) = Gondola.Draw(view, p); Drawn += d; DrawnTriangles += t; } { var (d, t) = Town.Draw(view, p); Drawn += d; DrawnTriangles += t; }
            // Close trees get their full branches and a shadow.
            int n0 = 0, n1 = 0, n2 = 0; var f = cam.transform.forward;
            for (int k = Mathf.FloorToInt((p.z - Close) / 20); k <= Mathf.FloorToInt((p.z + Close) / 20); k++)
                if (treesAt.TryGetValue(k, out var l)) foreach (int i in l)
                {
                    var t = Plan.trees[i]; var d = t.at - p; if (d.x * d.x + d.z * d.z > Close * Close || Vector3.Dot(d, f) < -12) continue;
                    int n = t.kind == 0 ? n0++ : t.kind == 1 ? n1++ : n2++; if (n < 200) closeTrees[t.kind][n] = Place(t);
                }
            for (int k = 0; k < 3; k++)
            {
                int n = Mathf.Min(200, k == 0 ? n0 : k == 1 ? n1 : n2); if (n == 0) continue; Drawn += 2; DrawnTriangles += n * Art.I.firNear[k].GetIndexCount(0) / 3 * 2;
                Graphics.RenderMeshInstanced(new RenderParams(Art.I.firs[k]) { worldBounds = new Bounds(p, Vector3.one * 130), shadowCastingMode = ShadowCastingMode.On, receiveShadows = true }, Art.I.firNear[k], 0, closeTrees[k], n);
            }
        }
    }
}
