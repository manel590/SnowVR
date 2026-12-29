using UnityEngine;

namespace SnowVR
{
    /// <summary>What a rider does to the snow: tracks that stay behind, and spray from the edges.</summary>
    public class SnowFx : MonoBehaviour
    {
        const int N = 220; const float Gap = 0.42f;
        Mesh mesh; Vector3[] v; Vector2[] uv; Color[] c; int head; Vector3 last; bool wasDown;
        ParticleSystem spray; ParticleSystem.EmitParams one; float owed;
        GameObject track;

        public static SnowFx Make(string name)
        {
            var f = new GameObject("Snow of " + name).AddComponent<SnowFx>();
            f.mesh = new Mesh { name = "Track" }; f.mesh.MarkDynamic(); f.v = new Vector3[N * 8]; f.uv = new Vector2[N * 8]; f.c = new Color[N * 8]; var t = new int[N * 12];
            for (int i = 0; i < N * 2; i++) { int a = i * 4, b = i * 6; t[b] = a; t[b + 1] = a + 1; t[b + 2] = a + 2; t[b + 3] = a + 2; t[b + 4] = a + 1; t[b + 5] = a + 3; for (int j = 0; j < 4; j++) f.uv[a + j] = new Vector2(j % 2, j / 2); }
            f.mesh.vertices = f.v; f.mesh.uv = f.uv; f.mesh.colors = f.c; f.mesh.triangles = t;
            f.track = Art.Show("Track", f.mesh, Art.I.veilTrack, null, false);
            var go = new GameObject("Spray"); go.transform.SetParent(f.transform); f.spray = go.AddComponent<ParticleSystem>(); f.spray.Stop();
            var m = f.spray.main; m.loop = false; m.playOnAwake = false; m.simulationSpace = ParticleSystemSimulationSpace.World; m.maxParticles = 260; m.gravityModifier = 0.55f; m.startLifetime = 0.8f;
            var e = f.spray.emission; e.enabled = false; var s = f.spray.shape; s.enabled = false;
            var size = f.spray.sizeOverLifetime; size.enabled = true; size.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, 0.35f, 1, 1));
            var col = f.spray.colorOverLifetime; col.enabled = true; var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(0.8f, 0.08f), new GradientAlphaKey(0, 1) }); col.color = g;
            var drag = f.spray.limitVelocityOverLifetime; drag.enabled = true; drag.drag = 1.6f; drag.limit = 100;
            var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = Art.I.veilSpray; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.maxParticleSize = 0.35f;
            return f;
        }

        /// <summary>Call every frame. "on" = touching the snow.</summary>
        public void Ride(Vector3 pos, Vector3 vel, float yaw, float edge, float skid, bool board, bool on, float dt)
        {
            float speed = vel.magnitude; var side = new Vector3(Mathf.Cos(yaw), 0, -Mathf.Sin(yaw));
            if (!on) wasDown = false;
            else if (!wasDown || (pos - last).sqrMagnitude > 25) { last = pos; wasL = atL; wasR = atR; wasDown = true; }
            else if ((pos - last).sqrMagnitude > Gap * Gap)
            {
                float soft = Deep(pos), cut = Mathf.Clamp01(Mathf.Abs(edge) / 40), slide = Mathf.Clamp01(skid / 5);
                for (int k = 0; k < 2; k++)
                {
                    int a = (head * 2 + k) * 4; float off = board ? 0 : (k == 0 ? -0.13f : 0.13f), wide = (board ? Mathf.Lerp(0.14f, 0.05f, cut) : Mathf.Lerp(0.045f, 0.025f, cut)) * (1 + soft) + slide * 0.35f, dark = board && k == 1 ? 0 : Mathf.Min(1, 0.35f + 0.4f * cut + 0.45f * soft);
                    off += Mathf.Sign(edge) * cut * (board ? 0.09f : 0.03f);
                    bool chain = joined; Vector3 A = own ? k == 0 ? wasL : wasR : last + side * off, B = own ? k == 0 ? atL : atR : pos + side * off, w = side * wide;
                    v[a] = chain ? v[(((head + N - 1) % N) * 2 + k) * 4 + 2] : Ground(A - w); v[a + 1] = chain ? v[(((head + N - 1) % N) * 2 + k) * 4 + 3] : Ground(A + w); v[a + 2] = Ground(B - w); v[a + 3] = Ground(B + w);
                    var q = new Color(1, 1, 1, own && !(k == 0 ? touchL : touchR) ? 0 : dark); c[a] = c[a + 1] = c[a + 2] = c[a + 3] = q;
                }
                joined = true; head = (head + 1) % N; last = pos; wasL = atL; wasR = atR; mesh.vertices = v; mesh.colors = c; mesh.RecalculateBounds();
            }
            if (!wasDown) joined = false;

            float power = on ? Mathf.Clamp01(speed / 14) * (Mathf.Clamp01(Mathf.Abs(edge) / 45) * 0.5f + Mathf.Clamp01(skid / 4) + Deep(pos) * 1.0f) : 0;
            owed = Mathf.Min(owed + power * 130 * dt, 9);
            float outwards = Mathf.Abs(edge) > 5 ? -Mathf.Sign(edge) : 0;
            while (owed > 1) { owed--; Puff(pos + side * Random.Range(-0.15f, 0.15f) - new Vector3(Mathf.Sin(yaw), 0, Mathf.Cos(yaw)) * Random.Range(-0.2f, 0.8f), vel * Random.Range(0.25f, 0.6f) + side * (outwards * Random.Range(1f, 4.5f) * power) + Vector3.up * Random.Range(0.6f, 3.2f) * (0.4f + power), Random.Range(0.10f, 0.34f) * (1 + 0.7f * Deep(pos))); }
        }
        static float Deep(Vector3 p) => World.I != null && World.I.Plan != null ? World.I.Plan.Deep(p.x, p.z) : 0;
        bool joined;
        /// <summary>Set for your own skis: where each one really is, and if it touches the snow.</summary>
        public bool own, touchL = true, touchR = true; public Vector3 atL, atR; Vector3 wasL, wasR;

        static Vector3 Ground(Vector3 p) { p.y = Mountain.Height(p.x, p.z) + (World.I != null && World.I.Plan != null ? World.I.Plan.JumpHeight(p.x, p.z) : 0) + 0.02f; return p; }

        void Puff(Vector3 at, Vector3 vel, float size)
        {
            one.position = at + Vector3.up * 0.04f; one.velocity = vel; one.startSize = size; one.startLifetime = Random.Range(0.45f, 1.1f); one.rotation = Random.Range(0, 360f); var k = Weather.I.SprayColor; k.a = 0.62f; one.startColor = k; spray.Emit(one, 1);
        }

        public void Burst(Vector3 at, Vector3 vel, int n, float strong) { for (int i = 0; i < n; i++) { var d = Random.insideUnitSphere; d.y = Mathf.Abs(d.y); Puff(at + d * 0.3f, vel * 0.4f + d * strong, Random.Range(0.2f, 0.6f)); } }
        public void Clear() { System.Array.Clear(v, 0, v.Length); mesh.vertices = v; wasDown = joined = false; }
        void OnDestroy() { if (track != null) Destroy(track); if (mesh != null) Destroy(mesh); }
    }
}
