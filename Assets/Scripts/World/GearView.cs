using UnityEngine;

namespace SnowVR
{
    /// <summary>The board or skis you see under a rider, with boots. Also tells where the ankles are, for the legs.</summary>
    public class GearView : MonoBehaviour
    {
        public Gear gear { get; private set; }
        /// <summary>Board riders: true = right foot in front.</summary>
        public bool goofy;
        Transform a, b, bootL, bootR, bindL, bindR; int shown = -1;
        /// <summary>0 = the foot stands beside the binding, 1 = clicked in.</summary>
        public float onL = 1, onR = 1;
        float roll, spread;

        public static GearView Make(string name, int index) { var g = new GameObject("Gear of " + name).AddComponent<GearView>(); g.Use(index); return g; }

        public void Use(int index)
        {
            if (index == shown) return; shown = index; gear = Gear.All[index]; var art = Art.I;
            foreach (var t in new[] { a, b, bootL, bootR, bindL, bindR }) if (t != null) Destroy(t.gameObject);
            a = Art.Show("Plank", art.planks[index], art.wear, transform).transform;
            b = gear.board ? null : Art.Show("Plank2", art.planks[index], art.wear, transform).transform;
            bootL = Art.Show("BootL", art.boots[gear.board ? 0 : 1], art.paint, transform, false).transform; bootR = Art.Show("BootR", art.boots[gear.board ? 0 : 1], art.paint, transform, false).transform;
            bindL = Art.Show("BindingL", art.bindings[gear.board ? 0 : 1], art.paint, transform).transform; bindR = Art.Show("BindingR", art.bindings[gear.board ? 0 : 1], art.paint, transform).transform; Dress(outfit); if (bare) Bare = true;
        }

        Outfit outfit;
        public void Dress(Outfit o) { outfit = o; foreach (var t in new[] { a, b }) if (t != null) PaintDeck(t.GetComponent<Renderer>(), gear, o); }
        public static void PaintDeck(Renderer r, Gear g, Outfit o) => Art.Paint(r, o, Slot.Deck, 0, new Vector4(g.tip, g.length, g.board ? 1 : 0, 0));

        public Transform Left => bootL; public Transform Right => bootR;
        /// <summary>Where this ski touches the snow.</summary>
        public Vector3 Sole(bool left) => b == null ? a.position : (left ? a : b).position;
        public Vector3 Ankle(bool left) => (left ? bootL : bootR).TransformPoint(new Vector3(0, 0.30f, -0.01f));
        /// <summary>Which way the knee bends.</summary>
        public Vector3 Knee(bool left) => (left ? bootL : bootR).forward;
        public bool Visible { set { foreach (var r in GetComponentsInChildren<Renderer>()) r.enabled = value; } }

        bool bare;
        /// <summary>true: only your boots, the skis are not here.</summary>
        public bool Bare { set { bare = value; foreach (var t in new[] { a, b, bindL, bindR }) if (t != null) t.gameObject.SetActive(!value); } get => bare; }

        /// <summary>Walking in your boots. phase counts the steps, much = 0 standing .. 1 running.</summary>
        public void Walk(Vector3 pos, float yaw, float phase, float much)
        {
            if (!bare) Bare = true; var q = Quaternion.Euler(0, yaw * Mathf.Rad2Deg, 0); transform.SetPositionAndRotation(pos, q);
            foreach (int s in new[] { -1, 1 }) { float p = phase + (s > 0 ? Mathf.PI : 0), up = Mathf.Max(0, Mathf.Cos(p)) * 0.16f * much; var at = pos + q * new Vector3(s * 0.12f, 0, Mathf.Sin(p) * 0.34f * much); at.y += up; (s < 0 ? bootL : bootR).SetPositionAndRotation(at, q * Quaternion.Euler(up * 130, s * 6, 0)); }
        }

        /// <summary>Riding: on the snow at pos.</summary>
        public void Ride(Vector3 pos, Vector3 normal, float yaw, float edge, float brake, bool backwards, float dt)
        {
            if (bare) Bare = false; var fwd = Quaternion.Euler(0, yaw * Mathf.Rad2Deg + (backwards ? 180 : 0), 0) * Vector3.forward; if (backwards) edge = -edge;
            var f = Vector3.ProjectOnPlane(fwd, normal).normalized;
            Set(pos, Quaternion.LookRotation(f, normal), edge, brake, dt);
        }

        /// <summary>Your hands are your boots: each ski stands exactly where its hand says.</summary>
        public void Feet(Vector3 pos, float viewYaw, Foot l, Foot r, float yawL, float yawR, bool air, RunPlan plan, float dt)
        {
            soft = dt <= 0 || (pos - lastAt).sqrMagnitude > 9 ? 1 : 1 - Mathf.Exp(-18 * dt); lastAt = pos;
            // Your feet stand left and right of where the skis point. So your legs turn with the skis and can never cross.
            float apart = Mathf.Clamp(Mathf.DeltaAngle(yawL * Mathf.Rad2Deg, yawR * Mathf.Rad2Deg), -75, 75) * Mathf.Deg2Rad, mid = yawL + Mathf.DeltaAngle(yawL * Mathf.Rad2Deg, yawR * Mathf.Rad2Deg) * Mathf.Deg2Rad / 2; yawL = mid - apart / 2; yawR = mid + apart / 2;
            float wide = Mathf.Clamp(r.x - l.x, 0.22f, 0.72f), step = Mathf.Clamp(r.z - l.z, -0.36f, 0.36f) * Mathf.Cos(mid - viewYaw * Mathf.Deg2Rad) + 0.09f * Mathf.Clamp((l.edge + r.edge) / 80, -1, 1), to = Mathf.Clamp((l.x + r.x) / 2, -0.25f, 0.25f) * 0.5f; l.x = -wide / 2; r.x = wide / 2; l.z = -step / 2; r.z = step / 2;
            transform.SetPositionAndRotation(pos + Quaternion.Euler(0, viewYaw, 0) * new Vector3(to, 0, 0), Quaternion.Euler(0, mid * Mathf.Rad2Deg, 0)); roll = spread = 0;
            // Tips and tails never go through each other: like in a real plough, the heels slide out instead.
            float half = gear.length * 0.52f, sl = Mathf.Sin(yawL - mid) * half, sr = Mathf.Sin(yawR - mid) * half, gap = Mathf.Min(r.x + sr - l.x - sl, r.x - sr - l.x + sl), need = 0.17f - gap; if (need > 0) { l.x -= need / 2; r.x += need / 2; }
            FootSki(0, a, bootL, bindL, onL, l, yawL, air, plan); FootSki(1, b, bootR, bindR, onR, r, yawR, air, plan);
        }
        // Edges of ramps, bumps and landings reach the ski softly, never in one picture.
        readonly Vector3[] softUp = { Vector3.up, Vector3.up }; readonly float[] softHigh = new float[2], softFree = new float[2]; float soft = 1; Vector3 lastAt;
        void FootSki(int k, Transform ski, Transform boot, Transform bind, float on, Foot f, float yaw, bool air, RunPlan plan)
        {
            var p = transform.TransformPoint(new Vector3(f.x, 0, f.z)); float free = softFree[k] = Mathf.Lerp(softFree[k], air ? 1 : Mathf.Clamp01(f.lift / 0.08f), soft); float ground = plan.Height(p.x, p.z) + 0.012f;
            var n = softUp[k] = Vector3.Slerp(softUp[k], air ? Vector3.Lerp(Vector3.up, Mountain.Normal(p.x, p.z), 0.5f) : plan.Normal(p.x, p.z), soft).normalized;
            softHigh[k] = Mathf.Lerp(softHigh[k], air ? 0 : ground - transform.position.y, soft); p.y = Mathf.Max(transform.position.y + softHigh[k], ground - 0.01f); p += n * (f.lift + Mathf.Sin(Mathf.Abs(f.edge) * Mathf.Deg2Rad) * 0.045f); var d = Vector3.ProjectOnPlane(new Vector3(Mathf.Sin(yaw), 0, Mathf.Cos(yaw)), n).normalized;
            ski.SetPositionAndRotation(p, Quaternion.LookRotation(d, n) * Quaternion.Euler(Mathf.Clamp(f.pitch, -35, 35) * free, 0, -f.edge)); bind.SetPositionAndRotation(ski.TransformPoint(new Vector3(0, 0.046f, -0.06f)), ski.rotation); Stand(boot, bind, on); Slide(ski, 1 - on, bind, null);
        }

        /// <summary>Anywhere: hanging from the chairlift, standing in the snow.</summary>
        public void Set(Vector3 pos, Quaternion rot, float edge, float brake, float dt)
        {
            float k = dt <= 0 ? 1 : 1 - Mathf.Exp(-14 * dt); roll = Mathf.Lerp(roll, edge, k); spread = Mathf.Lerp(spread, brake, k);
            transform.SetPositionAndRotation(pos, rot);
            if (gear.board)
            {
                // The board tips over its edge, not over its middle.
                float w = gear.waist * 0.5f; a.localRotation = Quaternion.Euler(0, brake > 0.02f ? spread * 55 : 0, 0) * Quaternion.Euler(0, 0, -roll);
                a.localPosition = new Vector3(0, Mathf.Sin(Mathf.Abs(roll) * Mathf.Deg2Rad) * w * 0.9f, 0);
                float toes = goofy ? -90 : 90;
                Foot(bootL, bindL, onL, new Vector3(0, 0.024f, goofy ? -0.26f : 0.26f), toes + (goofy ? 6 : -15)); Foot(bootR, bindR, onR, new Vector3(0, 0.024f, goofy ? 0.26f : -0.26f), toes + (goofy ? 15 : 6)); Slide(a, 1 - Mathf.Max(onL, onR), bindL, bindR);
            }
            else
            {
                float apart = 0.115f + 0.05f * Mathf.Abs(roll) / 56, ahead = 0.07f * Mathf.Clamp(roll / 40, -1, 1);
                One(a, bootL, bindL, onL, -apart - spread * 0.16f, ahead, spread * 17); One(b, bootR, bindR, onR, apart + spread * 0.16f, -ahead, -spread * 17);
            }
        }

        void One(Transform ski, Transform boot, Transform bind, float on, float x, float z, float turn)
        {
            float r = roll + (turn > 0 ? 1 : -1) * spread * 14; ski.localRotation = Quaternion.Euler(0, turn, -r); ski.localPosition = new Vector3(x, Mathf.Sin(Mathf.Abs(r) * Mathf.Deg2Rad) * 0.045f, z);
            bind.SetPositionAndRotation(ski.TransformPoint(new Vector3(0, 0.046f, -0.06f)), ski.rotation); Stand(boot, bind, on); Slide(ski, 1 - on, bind, null);
        }

        void Foot(Transform boot, Transform bind, float on, Vector3 at, float turn) { bind.position = a.TransformPoint(at); bind.rotation = a.rotation * Quaternion.Euler(0, turn, 0); Stand(boot, bind, on); }

        // Lift the foot, put it in.
        void Stand(Transform boot, Transform bind, float on) { float s = Mathf.SmoothStep(0, 1, on); boot.SetPositionAndRotation(bind.position + transform.up * (Mathf.Sin(on * Mathf.PI) * 0.09f - 0.03f * (1 - s)), bind.rotation * Quaternion.Euler(-Mathf.Sin(on * Mathf.PI) * 14, 0, 0)); }
        // Gear that isn't on your feet yet lies in front of you.
        void Slide(Transform ski, float off, Transform x, Transform y) { if (off <= 0.001f) return; var d = transform.forward * (0.75f * Mathf.SmoothStep(0, 1, off)); ski.position += d; x.position += d; if (y != null) y.position += d; }
    }

    /// <summary>Your own legs in ski pants, from hip to boot.</summary>
    public class Legs : MonoBehaviour
    {
        const int R = 9, S = 12; Mesh mesh; readonly Vector3[] v = new Vector3[2 * R * (S + 1)], n = new Vector3[2 * R * (S + 1)];

        public static Legs Make()
        {
            var l = new GameObject("Legs").AddComponent<Legs>(); l.mesh = new Mesh { name = "Legs" }; l.mesh.MarkDynamic(); var uv = new Vector2[l.v.Length]; var c = new Color[l.v.Length]; var t = new System.Collections.Generic.List<int>();
            for (int leg = 0; leg < 2; leg++) for (int i = 0; i < R; i++) for (int j = 0; j <= S; j++) { int a = (leg * R + i) * (S + 1) + j; uv[a] = new Vector2(j * 3f / S, i * 0.9f); c[a] = new Color(1, 1, 1, 0.3f); if (i < R - 1 && j < S) t.AddRange(new[] { a, a + 1, a + S + 1, a + 1, a + S + 2, a + S + 1 }); }
            l.mesh.vertices = l.v; l.mesh.normals = l.n; l.mesh.uv = uv; l.mesh.colors = c; l.mesh.SetTriangles(t, 0); {
                // The jacket you see when you look down: open at the neck, wide at the hem.
                var k = new MeshKit { paint = MeshKit.C(1, 1, 1, 0.3f) }; const int n = 25; var rings = new (Vector3, Vector3, Vector3)[n]; for (int i = 0; i < n; i++) { float a = i / (n - 1f), w = Mathf.Lerp(0.208f, 0.190f, a) + 0.003f * Mathf.Sin(a * 21 + Mathf.Sin(a * 8)) - 0.09f * Mathf.Pow(a, 6); rings[i] = (new Vector3(0, 0, -0.16f + 0.50f * a), Vector3.right * w, Vector3.up * (w * 0.68f)); } k.Loft(rings, 22);
                l.coat = Art.Show("Coat", k.Build("Coat"), Art.I.wearSoft, l.transform).GetComponent<Renderer>();
            }
            l.look = Art.Show("LegMesh", l.mesh, Art.I.wearSoft, l.transform).GetComponent<Renderer>(); return l;
        }
        Renderer look, coat; public void Dress(Outfit o) { Art.Paint(look, o, Slot.Pants, 4); Art.Paint(coat, o, Slot.Jacket, 3); }

        public Vector3 HipL { get; private set; } public Vector3 HipR { get; private set; }
        /// <summary>chest = where your neck is.</summary>
        public void Pose(Vector3 hipL, Vector3 hipR, GearView g, Vector3 neck)
        {
            HipL = hipL; HipR = hipR; var mid = (hipL + hipR) / 2; var up = neck - mid; var right = hipR - hipL; if (up.y < 0.05f) up = Vector3.up; coat.transform.SetPositionAndRotation(mid, Quaternion.LookRotation(up, Vector3.Cross(right, up)));
            One(0, hipL, g.Ankle(true), g.Knee(true)); One(1, hipR, g.Ankle(false), g.Knee(false));
            mesh.vertices = v; mesh.normals = n; mesh.RecalculateBounds();
        }

        void One(int leg, Vector3 hip, Vector3 ankle, Vector3 knee)
        {
            var d = ankle - hip; float len = d.magnitude, half = Mathf.Max(len / 2 + 0.005f, 0.42f); var dir = d / Mathf.Max(len, 0.01f); var bend = Vector3.ProjectOnPlane(knee, dir).normalized;
            var mid = hip + d * 0.5f + bend * Mathf.Sqrt(Mathf.Max(0, half * half - len * len / 4));
            for (int i = 0; i < R; i++)
            {
                float t = i / (R - 1f); Vector3 p = Vector3.Lerp(Vector3.Lerp(hip, mid, t), Vector3.Lerp(mid, ankle, t), t); p = Vector3.Lerp(p, t < 0.5f ? Vector3.Lerp(hip, mid, t * 2) : Vector3.Lerp(mid, ankle, t * 2 - 1), 0.75f);
                var axis = Vector3.Slerp((mid - hip).normalized, (ankle - mid).normalized, Mathf.SmoothStep(0, 1, t)); var x = Vector3.Cross(axis, bend).normalized; var y = Vector3.Cross(x, axis); float r = Mathf.Lerp(0.105f, 0.082f, t) * (1 + 0.05f * Mathf.Sin(i * 2.4f)) + (i == R - 1 ? 0.012f : 0);
                for (int j = 0; j <= S; j++) { float a = j * 2 * Mathf.PI / S; var o = x * Mathf.Cos(a) + y * Mathf.Sin(a); int k = (leg * R + i) * (S + 1) + j; v[k] = p + o * r; n[k] = o; }
            }
        }
        void OnDestroy() { if (mesh != null) Destroy(mesh); }
    }
}
