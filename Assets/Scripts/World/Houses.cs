using UnityEngine;

namespace SnowVR
{
    /// <summary>Stone houses of the high Pyrenees: thick walls, very steep slate roofs with snow, little roof windows and wooden balconies.</summary>
    public static class Houses
    {
        static readonly Color Slate = MeshKit.C(0.075f, 0.082f, 0.098f, 0.35f), Timber = MeshKit.C(0.17f, 0.085f, 0.038f, 0.25f), Snow = MeshKit.C(0.80f, 0.84f, 0.90f, 0.1f), Pane = MeshKit.C(0.025f, 0.035f, 0.05f, 0.9f), White = MeshKit.C(1, 1, 1, 0.1f);

        /// <summary>A flat piece with a picture that has the right size everywhere. Same corner order as MeshKit.Quad.</summary>
        public static void Wall(MeshKit k, Vector3 a, Vector3 b, Vector3 c, Vector3 d, float perMetre = 0.36f)
        {
            var n = Vector3.Cross(b - a, d - a).normalized; var x = Mathf.Abs(n.y) > 0.95f ? Vector3.right : Vector3.Cross(Vector3.up, n).normalized; var y = Vector3.Cross(n, x); int i = k.v.Count;
            foreach (var p in new[] { a, b, c, d }) { k.v.Add(p); k.n.Add(n); k.c.Add(k.paint); k.uv.Add(new Vector2(Vector3.Dot(p, x), Vector3.Dot(p, y)) * perMetre); } k.t.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
        }
        /// <summary>The four sides of a stone block, and its top.</summary>
        public static void Block(MeshKit k, Vector3 at, float w, float d, float low, float high, bool top = false)
        {
            foreach (var n in new[] { Vector3.forward, Vector3.back, Vector3.right, Vector3.left }) { var x = Vector3.Cross(Vector3.up, n); float half = n.x == 0 ? w / 2 : d / 2, far = n.x == 0 ? d / 2 : w / 2; Vector3 P(float s, float y) => at + n * far + x * (s * half) + Vector3.up * y; Wall(k, P(-1, low), P(1, low), P(1, high), P(-1, high)); }
            if (top) Wall(k, at + new Vector3(-w / 2, high, -d / 2), at + new Vector3(-w / 2, high, d / 2), at + new Vector3(w / 2, high, d / 2), at + new Vector3(w / 2, high, -d / 2));
        }

        /// <summary>For houses far away: no balconies, bars or small roofs.</summary>
        static bool far;

        static void Window(MeshKit k, MeshKit glow, Vector3 at, Vector3 n, float w, float h, bool lit)
        {
            var x = Vector3.Cross(Vector3.up, n) * 0.5f; var y = Vector3.up * 0.5f; void Q(MeshKit m, float a, float b, float o) { var c = at + n * o; m.Quad(c - x * a - y * b, c + x * a - y * b, c + x * a + y * b, c - x * a + y * b); }
            k.paint = Timber; Q(k, w + 0.30f, h + 0.30f, 0.03f); if (lit) { glow.paint = MeshKit.C(1.9f, 1.15f, 0.45f, 0.4f); Q(glow, w, h, 0.05f); } else { k.paint = Pane; Q(k, w, h, 0.05f); } if (far) return; k.paint = Timber; Q(k, 0.07f, h, 0.07f); Q(k, w, 0.07f, 0.07f); k.paint = Snow; Q(k, w + 0.34f, 0.10f, 0.09f + 0.0f * h);
        }

        /// <summary>One house. Its front looks to +z.</summary>
        static void House(MeshKit stone, MeshKit k, MeshKit glow, Vector3 o, float w, float d, float h, int seed)
        {
            var r = new System.Random(seed); const float steep = 1.14f; float half = w / 2 + 0.55f, rise = w / 2 * steep, top = h + rise + 0.22f, angle = Mathf.Atan(steep) * Mathf.Rad2Deg, len = half / Mathf.Cos(angle * Mathf.Deg2Rad); k.hard = true; stone.paint = White;
            Block(stone, o, w, d, -5, h); foreach (int s in new[] { -1, 1 }) { var c = o + new Vector3(0, 0, s * d / 2); Vector3 a = c + new Vector3(-s * w / 2, h, 0), b = c + new Vector3(s * w / 2, h, 0), t = c + new Vector3(0, h + rise, 0); Wall(stone, a, b, t, t); }
            foreach (int s in new[] { -1, 1 })
            {
                var q = Quaternion.Euler(0, 0, -s * angle); var c = o + new Vector3(s * half / 2, top - half * steep / 2, 0); k.paint = Slate; k.Box(c, new Vector3(len, 0.20f, d + 1.3f), q); k.paint = Timber; if (!far) foreach (int e in new[] { -1, 1 }) k.Box(c + q * new Vector3(0, -0.05f, e * (d / 2 + 0.68f)), new Vector3(len, 0.34f, 0.09f), q);
                k.hard = far; k.paint = Snow; k.Box(c + q * new Vector3(-s * len * 0.07f, 0.20f, 0), new Vector3(len * 0.84f, 0.34f, d + 1.2f), q, 0, 0.12f); k.hard = true;
                int n = Mathf.Max(1, Mathf.RoundToInt(d / 5)); for (int i = 0; i < n; i++)
                {
                    float z = (i + 0.5f - n / 2f) * d / n, x = half * 0.56f; var p = o + new Vector3(s * x, top - x * steep + 0.62f, z); Block(stone, p - Vector3.right * (s * 0.55f), 2.1f, 1.45f, -0.9f, 0.62f); if (far) { k.paint = Snow; k.Box(p + new Vector3(-s * 0.5f, 0.85f, 0), new Vector3(2.4f, 0.5f, 1.6f)); r.Next(5); continue; } var f = p + Vector3.right * (s * 0.50f); Window(k, glow, f, Vector3.right * s, 0.75f, 0.85f, r.Next(5) < 2);
                    k.paint = Slate; k.Quad(f + new Vector3(0, 0.62f, s * 0.72f), f + new Vector3(0, 0.62f, -s * 0.72f), f + new Vector3(0, 1.36f, 0), f + new Vector3(0, 1.36f, 0)); k.paint = Snow; foreach (int e in new[] { -1, 1 }) k.Box(p + new Vector3(-s * 0.5f, 1.02f, e * 0.42f), new Vector3(2.5f, 0.24f, 1.30f), Quaternion.Euler(e * 46, 0, 0));
                }
            }
            k.paint = Snow; k.Box(o + new Vector3(0, top + 0.12f, 0), new Vector3(0.7f, 0.3f, d + 1.25f));
            int floors = Mathf.Max(1, Mathf.RoundToInt(h / 2.9f)); foreach (var n in new[] { Vector3.forward, Vector3.back, Vector3.right, Vector3.left })
            {
                float wide = n.x == 0 ? w : d, far = n.x == 0 ? d / 2 : w / 2; int m = Mathf.Max(2, Mathf.RoundToInt(wide / 3.1f)); var x = Vector3.Cross(Vector3.up, n);
                for (int f = 0; f < floors; f++) for (int i = 0; i < m; i++) { if (n == Vector3.forward && f == 0 && i == m / 2 || r.Next(9) == 0) continue; Window(k, glow, o + n * far + x * ((i + 0.5f - m / 2f) * wide / m) + Vector3.up * (1.65f + f * 2.9f), n, 0.95f, 1.2f, r.Next(5) < 2); }
                if (n.x == 0) Window(k, glow, o + n * far + Vector3.up * (h + rise * 0.30f), n, 1.1f, 1.3f, r.Next(2) == 0);
            }
            if (far) { k.hard = false; return; }
            // the front: a door with a little roof, and a long balcony
            { int m = Mathf.Max(2, Mathf.RoundToInt(w / 3.1f)); float x = (m / 2 + 0.5f - m / 2f) * w / m, f = d / 2; k.paint = Timber; k.Box(o + new Vector3(x, 1.1f, f), new Vector3(1.25f, 2.3f, 0.16f)); k.paint = Slate; k.Box(o + new Vector3(x, 2.62f, f + 0.6f), new Vector3(2.3f, 0.12f, 1.5f), Quaternion.Euler(24, 0, 0)); k.paint = Snow; k.Box(o + new Vector3(x, 2.76f, f + 0.6f), new Vector3(2.3f, 0.20f, 1.4f), Quaternion.Euler(24, 0, 0)); }
            if (floors > 1) for (int f = 1; f < floors; f++) { float y = f * 2.9f + 0.25f, z = d / 2 + 0.6f, b = w * 0.86f; k.paint = Timber; k.Box(o + new Vector3(0, y, z), new Vector3(b, 0.14f, 1.25f)); foreach (float e in new[] { 0.45f, 0.95f }) k.Box(o + new Vector3(0, y + e, z + 0.58f), new Vector3(b, 0.09f, 0.07f)); int n = Mathf.RoundToInt(b / 1.5f); for (int i = 0; i <= n; i++) k.Box(o + new Vector3((i / (float)n - 0.5f) * b, y + 0.5f, z + 0.58f), new Vector3(0.08f, 1.0f, 0.08f)); k.paint = Snow; k.Box(o + new Vector3(0, y + 1.03f, z + 0.58f), new Vector3(b, 0.09f, 0.12f)); }
            { var c = o + new Vector3(w * 0.20f, 0, -d * 0.22f); float y = top - w * 0.20f * steep; Block(stone, c, 1.0f, 1.3f, y - 1.2f, y + 1.7f); k.paint = Slate; k.Box(c + Vector3.up * (y + 1.95f), new Vector3(1.3f, 0.10f, 1.6f)); foreach (int s in new[] { -1, 1 }) k.Box(c + new Vector3(0, y + 1.8f, s * 0.5f), new Vector3(0.8f, 0.3f, 0.14f)); k.paint = Snow; k.Box(c + Vector3.up * (y + 2.07f), new Vector3(1.25f, 0.16f, 1.5f)); }
            k.hard = false;
        }

        public const int Kinds = 4;
        public static (MeshKit stone, MeshKit paint, MeshKit glow) Make(int kind, bool simple = false)
        {
            far = simple;
            MeshKit s = new(), k = new(), g = new(); var o = Vector3.zero;
            if (kind == 0) House(s, k, g, o, 9, 11, 5.8f, 3);
            else if (kind == 1) { House(s, k, g, o, 10, 9, 5.8f, 8); House(s, k, g, new Vector3(-6.6f, 0, -1.5f), 6, 7, 3.2f, 9); }
            else if (kind == 2) { House(s, k, g, o, 13, 12, 8.7f, 12); House(s, k, g, new Vector3(9.5f, 0, -1), 9, 10, 5.8f, 13); }
            else
            {
                House(s, k, g, new Vector3(0, 0, -9), 10, 17, 6.5f, 21); s.paint = White; var t = new Vector3(0, 0, 3); const float w = 5.6f, h = 19, tip = 34; Block(s, t, w, w, -5, h); k.hard = true;
                foreach (var n in new[] { Vector3.forward, Vector3.back, Vector3.right, Vector3.left }) { foreach (float y in new[] { 9f, 16.2f }) foreach (int e in new[] { -1, 1 }) Window(k, g, t + n * (w / 2) + Vector3.Cross(Vector3.up, n) * (e * 0.95f) + Vector3.up * y, n, 0.9f, 2.0f, y > 10); var x = Vector3.Cross(Vector3.up, n); Vector3 a = t + n * (w / 2 + 0.4f) - x * (w / 2 + 0.4f) + Vector3.up * h, b = a + x * (w + 0.8f), top = t + Vector3.up * tip; k.paint = Slate; k.Quad(a, b, top, top); k.paint = Snow; Vector3 L(Vector3 p, float f) => Vector3.Lerp(p, top, f) + n * 0.05f; k.Quad(L(a, 0.02f), L(b, 0.02f), L(b, 0.22f), L(a, 0.22f)); }
                k.paint = Timber; k.Box(t + new Vector3(0, 1.6f, w / 2), new Vector3(2.0f, 3.3f, 0.2f)); k.paint = MeshKit.C(0.75f, 0.55f, 0.15f, 0.9f); k.Box(t + Vector3.up * (tip + 0.7f), new Vector3(0.12f, 1.8f, 0.12f)); k.Box(t + Vector3.up * (tip + 1.0f), new Vector3(0.9f, 0.12f, 0.12f)); k.paint = MeshKit.C(0.85f, 0.85f, 0.82f, 0.3f); k.Cyl(t + new Vector3(0, 12.8f, w / 2), t + new Vector3(0, 12.8f, w / 2 + 0.08f), 1.05f, -1, 24); k.paint = Pane; k.Box(t + new Vector3(0, 13.2f, w / 2 + 0.10f), new Vector3(0.12f, 0.8f, 0.04f)); k.Box(t + new Vector3(0.25f, 12.8f, w / 2 + 0.10f), new Vector3(0.6f, 0.12f, 0.04f)); k.hard = false;
            }
            far = false; return (s, k, g);
        }

        /// <summary>The stone terrace under a mountain restaurant.</summary>
        public static MeshKit Terrace() { var k = new MeshKit { paint = White }; Block(k, Vector3.zero, 13, 18, -11, 0, true); return k; }

        /// <summary>A gondola cabin, hanging from the rope at its own zero point.</summary>
        public static MeshKit Cabin()
        {
            var k = new MeshKit { paint = MeshKit.C(0.40f, 0.42f, 0.45f, 0.6f) }; k.Box(new Vector3(0, 0, 0), new Vector3(0.22f, 0.22f, 0.9f), null, 0, 0.05f); k.Pipe(MeshKit.Bend(new[] { new Vector3(0, 0, 0), new Vector3(0.42f, -0.7f, 0), new Vector3(0.42f, -1.3f, 0), new Vector3(0, -1.85f, 0) }, 0.25f, 2), 0.06f, 6);
            var red = MeshKit.C(0.62f, 0.025f, 0.03f, 0.75f); k.paint = red; k.Box(new Vector3(0, -3.62f, 0), new Vector3(1.9f, 0.95f, 2.3f), null, 0, 0.085f); k.paint = Pane; k.Box(new Vector3(0, -2.75f, 0), new Vector3(1.78f, 1.35f, 2.16f), null, 0, 0.085f); k.paint = red; k.Box(new Vector3(0, -2.02f, 0), new Vector3(1.86f, 0.26f, 2.26f), null, 0, 0.08f);
            k.hard = true; foreach (int s in new[] { -1, 1 }) foreach (int e in new[] { -1, 1 }) k.Box(new Vector3(s * 0.86f, -2.7f, e * 1.02f), new Vector3(0.10f, 1.3f, 0.12f)); k.paint = MeshKit.C(0.8f, 0.8f, 0.8f, 0.5f); foreach (int s in new[] { -1, 1 }) k.Box(new Vector3(s * 0.96f, -3.45f, 0), new Vector3(0.03f, 0.10f, 1.7f)); k.paint = Snow; k.Box(new Vector3(0, -1.86f, 0), new Vector3(1.6f, 0.10f, 2.0f)); k.hard = false; return k;
        }
    }

    /// <summary>Draws the stone houses: with all details close by, simply when they are far away, not at all behind you.</summary>
    public static class Town
    {
        const float Close = 75, Farthest = 1300; static readonly System.Collections.Generic.List<(Vector3 at, Matrix4x4 m, int kind)> all = new(); static readonly Matrix4x4[][] group = new Matrix4x4[Houses.Kinds * 2][]; static readonly int[] n = new int[Houses.Kinds * 2];
        public static void Build()
        {
            all.Clear(); foreach (var part in new[] { Landmarks.Village, Landmarks.Hamlets }) foreach (var h in part) { var p = new Vector3(h.x, Mountain.Height(h.x, h.z) - 0.1f, h.z); all.Add((p, Matrix4x4.TRS(p, Quaternion.Euler(0, h.turn, 0), Vector3.one), h.kind)); }
            for (int i = 0; i < group.Length; i++) group[i] = new Matrix4x4[all.Count];
        }
        public static (int draws, long triangles) Draw(Plane[] view, Vector3 eye)
        {
            System.Array.Clear(n, 0, n.Length);
            foreach (var (at, m, kind) in all) { float d = (at - eye).sqrMagnitude; if (d > Farthest * Farthest) continue; var mid = at + Vector3.up * (kind == 3 ? 16 : 5); float r = kind == 3 ? 24 : 15; bool see = true; foreach (var q in view) if (q.GetDistanceToPoint(mid) < -r) { see = false; break; } if (!see) continue; int g = kind + (d < Close * Close ? 0 : Houses.Kinds); group[g][n[g]++] = m; }
            int draws = 0; long tris = 0; var box = new Bounds(eye, Vector3.one * 2800); var a = Art.I;
            for (int g = 0; g < n.Length; g++) if (n[g] > 0) foreach (var (mesh, mat) in new[] { (a.houseStone[g], a.stone), (a.housePaint[g], a.paint), (a.houseGlow[g], a.glow) }) { Graphics.RenderMeshInstanced(new RenderParams(mat) { worldBounds = box, receiveShadows = false }, mesh, 0, group[g], n[g]); draws++; tris += n[g] * mesh.GetIndexCount(0) / 3; }
            return (draws, tris);
        }
    }

    /// <summary>The red gondola on the side of the resort. It runs all day from the village to the high mountain.</summary>
    public static class Gondola
    {
        const float Step = 4, Gap = 72, Speed = 5; const float X = Landmarks.GondolaX, Low = Landmarks.GondolaLow; static float Long => Low - Landmarks.GondolaHigh;
        static float[] high; static Mesh rope; static GameObject shown; static readonly Matrix4x4[] cabins = new Matrix4x4[60];

        static float Y(float d) { float f = Mathf.Clamp(d / Step, 0, high.Length - 1.001f); int i = (int)f; return Mathf.Lerp(high[i], high[i + 1], f - i); }
        static float Ground(float d) => Mountain.Height(X, Low - d);

        public static void Build(Transform parent, System.Collections.Generic.List<Crowd> into, Art a)
        {
            int n = Mathf.RoundToInt((Long - 60) / 105); var at = new float[n + 3]; var y = new float[n + 3]; at[n + 2] = Long; y[0] = Ground(0) + 6; y[n + 2] = Ground(Long) + 6; for (int i = 0; i <= n; i++) { at[i + 1] = Mathf.Lerp(30, Long - 30, i / (float)n); y[i + 1] = Ground(at[i + 1]) + 13; }
            float Between(int i, float f) { float w = at[i + 1] - at[i]; return Mathf.Lerp(y[i], y[i + 1], f) - 1.3f * 4 * f * (1 - f) * w * w / 11025; }
            for (int round = 0, bad = 1; round < 50 && bad > 0; round++) { bad = 0; for (int i = 1; i <= n; i++) for (float f = 0; f <= 1; f += 0.1f) if (Between(i, f) - Ground(Mathf.Lerp(at[i], at[i + 1], f)) < 8.5f) { y[i] += 0.4f; y[i + 1] += 0.4f; bad++; break; } }
            high = new float[Mathf.CeilToInt(Long / Step) + 2]; for (int k = 0, i = 0; k < high.Length; k++) { float d = Mathf.Min(Long, k * Step); while (i < n + 1 && at[i + 1] < d) i++; high[k] = Between(i, Mathf.Clamp01((d - at[i]) / (at[i + 1] - at[i]))); }
            var kit = new MeshKit(); foreach (int s in new[] { -1, 1 }) { var p = new System.Collections.Generic.List<Vector3>(); for (float d = 0; d < Long; d += 12) p.Add(new Vector3(X + s * LiftPath.Half, Y(d), Low - d)); p.Add(new Vector3(X + s * LiftPath.Half, Y(Long), Low - Long)); kit.Sweep(p, _ => new Vector2(0.035f, 0.035f), Vector3.right, 2, 3, false, 0.42f); }
            if (rope != null) Object.Destroy(rope); if (shown != null) Object.Destroy(shown); rope = kit.Build("GondolaRope"); shown = Art.Show("GondolaRope", rope, a.rope, parent, false);
            var tops = new System.Collections.Generic.List<Matrix4x4>(); var poles = new System.Collections.Generic.List<Matrix4x4>(); for (int i = 1; i <= n + 1; i++) { var p = new Vector3(X, y[i], Low - at[i]); float low = Ground(at[i]) - 1; tops.Add(Matrix4x4.Translate(p)); poles.Add(Matrix4x4.TRS(new Vector3(X, low, p.z), Quaternion.identity, new Vector3(1.5f, p.y + 0.4f - low, 1.5f))); }
            Crowd.Fill(into, a.towerFar, a.paint, tops, 1400, false, 600); Crowd.Fill(into, a.towerPole, a.paint, poles, 1400, false, 600);
        }

        public static (int draws, long triangles) Draw(Plane[] view, Vector3 eye)
        {
            if (high == null) return default; int each = Mathf.FloorToInt(Long / Gap), n = 0; float move = Mathf.Repeat(Time.time * Speed, Gap);
            foreach (int s in new[] { -1, 1 }) for (int i = 0; i < each; i++)
            {
                float d = i * Gap + move; if (s > 0) d = Long - d; var p = new Vector3(X + s * LiftPath.Half, Y(d), Low - d); if ((p - eye).sqrMagnitude > 800 * 800) continue; bool see = true; foreach (var q in view) if (q.GetDistanceToPoint(p + Vector3.down * 2.5f) < -3) see = false; if (see && n < cabins.Length) cabins[n++] = Matrix4x4.TRS(p, Quaternion.Euler(0, s < 0 ? 180 : 0, 0), Vector3.one);
            }
            if (n == 0) return default; Graphics.RenderMeshInstanced(new RenderParams(Art.I.paint) { worldBounds = new Bounds(eye, Vector3.one * 2600), receiveShadows = false }, Art.I.cabin, 0, cabins, n); return (1, n * Art.I.cabin.GetIndexCount(0) / 3);
        }
    }
}
