using System.Collections.Generic;
using UnityEngine;

namespace SnowVR
{
    /// <summary>Builds shapes with code. Vertex colour = paint, its alpha = how shiny.</summary>
    public class MeshKit
    {
        public readonly List<Vector3> v = new(), n = new();
        public readonly List<Color> c = new();
        public readonly List<Vector2> uv = new();
        public readonly List<int> t = new();
        public Color paint = Color.white;
        public Vector2 plain = new(0.5f, 0.01f); // the white corner of a picture

        public static Color C(float r, float g, float b, float shiny = 0.3f) => new(r, g, b, shiny);
        public static Color Shiny(Color x, float s) => new(x.r, x.g, x.b, s);

        int P(Vector3 p, Vector3 nn, Vector2? u = null) { v.Add(p); n.Add(nn); c.Add(paint); uv.Add(u ?? plain); return v.Count - 1; }

        public MeshKit Quad(Vector3 a, Vector3 b, Vector3 cc, Vector3 d, bool picture = false)
        {
            var nn = Vector3.Cross(b - a, d - a).normalized;
            int i = P(a, nn, picture ? new Vector2(0, 0) : null); P(b, nn, picture ? new Vector2(0, 1) : null); P(cc, nn, picture ? new Vector2(1, 1) : null); P(d, nn, picture ? new Vector2(1, 0) : null);
            t.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
            return this;
        }

        /// <summary>Shapes for far away: straight and cheap.</summary>
        public bool hard;

        /// <summary>A block with soft round edges. uvScale > 0: the picture (wood, for example) repeats this many times per metre. round = radius of the edges.</summary>
        public MeshKit Box(Vector3 at, Vector3 size, Quaternion? rot = null, float uvScale = 0, float round = -1)
        {
            var q = rot ?? Quaternion.identity; var h = new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z)) * 0.5f; float thin = Mathf.Min(h.x, Mathf.Min(h.y, h.z)), r = hard ? 0 : Mathf.Min(round >= 0 ? round : Mathf.Min(thin * 0.62f, 0.16f), thin * 0.98f);
            int arc = r < 0.0008f ? 0 : uvScale > 0 ? 1 : r > 0.2f ? 3 : r > 0.09f ? 2 : 1; var core = h - Vector3.one * r;
            foreach (var (nn, a, b) in new[] { (Vector3.up, Vector3.forward, Vector3.right), (Vector3.down, Vector3.right, Vector3.forward), (Vector3.right, Vector3.up, Vector3.forward), (Vector3.left, Vector3.forward, Vector3.up), (Vector3.forward, Vector3.right, Vector3.up), (Vector3.back, Vector3.up, Vector3.right) })
            {
                float ha = Vector3.Dot(a, h), hb = Vector3.Dot(b, h); int m = arc == 0 ? 2 : 2 * arc + 2, first = v.Count; float lx = ha * 2 * uvScale, ly = hb * 2 * uvScale; bool flip = lx > ly;
                float Line(int i, float half) { if (arc == 0) return i == 0 ? -half : half; bool low = i <= arc; int k = low ? arc - i : i - arc - 1; float x = half - r + r * Mathf.Tan(k * 0.25f * Mathf.PI / arc); return low ? -x : x; }
                for (int i = 0; i < m; i++) for (int j = 0; j < m; j++)
                {
                    float x = Line(i, ha), y = Line(j, hb); var p = Vector3.Scale(nn, h) + a * x + b * y; var n0 = nn;
                    if (arc > 0) { var c0 = new Vector3(Mathf.Clamp(p.x, -core.x, core.x), Mathf.Clamp(p.y, -core.y, core.y), Mathf.Clamp(p.z, -core.z, core.z)); n0 = (p - c0).normalized; p = c0 + n0 * r; }
                    float s = x / ha * 0.5f + 0.5f, w = y / hb * 0.5f + 0.5f; P(at + q * p, q * n0, uvScale > 0 ? (flip ? new Vector2(w * ly, s * lx) : new Vector2(s * lx, w * ly)) : null);
                }
                for (int i = 0; i + 1 < m; i++) for (int j = 0; j + 1 < m; j++) { int o = first + i * m + j; t.AddRange(new[] { o, o + m, o + m + 1, o, o + m + 1, o + 1 }); }
            }
            return this;
        }

        /// <summary>A smooth body along a path. half(0..1) = half width and half height there, side = which way its width points. square 2 = oval, 5 = a rectangle with very round corners. turns > 0: the picture runs along it, one turn per that many metres.</summary>
        public MeshKit Sweep(IList<Vector3> path, System.Func<float, Vector2> half, Vector3 side, float square = 2, int seg = 16, bool caps = true, float turns = 0)
        {
            int n = path.Count, start = v.Count; float along = 0; var x = side; var rim = new Vector3[2][]; var ends = new Vector3[2];
            for (int i = 0; i < n; i++)
            {
                var d = (path[Mathf.Min(i + 1, n - 1)] - path[Mathf.Max(i - 1, 0)]).normalized; x = Vector3.ProjectOnPlane(x, d); if (x.sqrMagnitude < 1e-6f) x = Vector3.Cross(d, Mathf.Abs(d.y) > 0.9f ? Vector3.right : Vector3.up); x.Normalize(); var y = Vector3.Cross(d, x); if (i > 0) along += (path[i] - path[i - 1]).magnitude;
                float f = i / (n - 1f); var w = half(f); var w0 = half(Mathf.Max(0, f - 0.5f / (n - 1))); var w1 = half(Mathf.Min(1, f + 0.5f / (n - 1))); float len = Mathf.Max(1e-4f, (path[Mathf.Min(i + 1, n - 1)] - path[Mathf.Max(i - 1, 0)]).magnitude * 0.5f); var ring = new Vector3[seg + 1];
                for (int j = 0; j <= seg; j++)
                {
                    float a = j * 2 * Mathf.PI / seg, c0 = Mathf.Cos(a), s0 = Mathf.Sin(a), e = 2 / square, cx = Mathf.Sign(c0) * Mathf.Pow(Mathf.Abs(c0), e), sy = Mathf.Sign(s0) * Mathf.Pow(Mathf.Abs(s0), e); if (Mathf.Abs(c0) < 1e-5f) cx = 0; if (Mathf.Abs(s0) < 1e-5f) sy = 0;
                    var nn = x * (Mathf.Sign(c0) * Mathf.Pow(Mathf.Abs(cx), square - 1) / Mathf.Max(w.x, 1e-4f)) + y * (Mathf.Sign(s0) * Mathf.Pow(Mathf.Abs(sy), square - 1) / Mathf.Max(w.y, 1e-4f)); nn.Normalize(); float slope = (Mathf.Abs(cx) * (w1.x - w0.x) + Mathf.Abs(sy) * (w1.y - w0.y)) / len / Mathf.Max(0.7f, Mathf.Abs(cx) + Mathf.Abs(sy)); nn = (nn - d * slope).normalized;
                    ring[j] = path[i] + x * (cx * w.x) + y * (sy * w.y); P(ring[j], nn, turns > 0 ? new Vector2(j / (float)seg, along / turns) : null);
                }
                if (i == 0) { rim[0] = ring; ends[0] = -d; } if (i == n - 1) { rim[1] = ring; ends[1] = d; }
            }
            for (int i = 0; i + 1 < n; i++) for (int j = 0; j < seg; j++) { int a = start + i * (seg + 1) + j, b = a + seg + 1; t.AddRange(new[] { a, a + 1, b, a + 1, b + 1, b }); }
            if (caps) for (int e = 0; e < 2; e++) { int m = P(path[e == 0 ? 0 : n - 1], ends[e]); foreach (var p in rim[e]) P(p, ends[e]); for (int j = 1; j <= seg; j++) t.AddRange(e == 0 ? new[] { m, m + j + 1, m + j } : new[] { m, m + j, m + j + 1 }); }
            return this;
        }

        /// <summary>A bent tube: smooth in every corner.</summary>
        public MeshKit Pipe(IList<Vector3> path, float r, int seg = 10, float turns = 0) => Sweep(path, _ => new Vector2(r, r), Vector3.right, 2, seg, true, turns);

        /// <summary>The same path, but its corners are bends.</summary>
        public static List<Vector3> Bend(IList<Vector3> p, float radius, int steps = 5)
        {
            var l = new List<Vector3> { p[0] };
            for (int i = 1; i + 1 < p.Count; i++) { Vector3 a = p[i - 1] - p[i], b = p[i + 1] - p[i]; float r = Mathf.Min(radius, Mathf.Min(a.magnitude, b.magnitude) * 0.48f); a = p[i] + a.normalized * r; b = p[i] + b.normalized * r; for (int k = 0; k <= steps; k++) { float s = k / (float)steps; l.Add(Vector3.Lerp(Vector3.Lerp(a, p[i], s), Vector3.Lerp(p[i], b, s), s)); } }
            l.Add(p[^1]); return l;
        }

        public MeshKit Cyl(Vector3 a, Vector3 b, float ra, float rb = -1, int seg = 10, bool caps = true)
        {
            if (rb < 0) rb = ra;
            var d = (b - a).normalized; var x = Vector3.Cross(d, Mathf.Abs(d.y) > 0.9f ? Vector3.right : Vector3.up).normalized; var y = Vector3.Cross(d, x);
            return Loft(new[] { (a, x * ra, y * ra), (b, x * rb, y * rb) }, seg, caps);
        }

        /// <summary>A skin over a row of ovals.</summary>
        public MeshKit Loft((Vector3 at, Vector3 x, Vector3 y)[] rings, int seg = 12, bool caps = true)
        {
            int start = v.Count;
            var way = rings[^1].at - rings[0].at; bool flip = Vector3.Dot(Vector3.Cross(rings[0].x, rings[0].y), way) < 0;
            for (int r = 0; r < rings.Length; r++)
            {
                var (at, x, y) = rings[r];
                var up = rings[Mathf.Min(r + 1, rings.Length - 1)].at - rings[Mathf.Max(r - 1, 0)].at;
                for (int i = 0; i <= seg; i++)
                {
                    float a = i * 2 * Mathf.PI / seg; Vector3 o = x * Mathf.Cos(a) + y * Mathf.Sin(a), along = -x * Mathf.Sin(a) + y * Mathf.Cos(a);
                    // lean the normal with the slope of the side
                    Vector3 o0 = rings[Mathf.Max(r - 1, 0)].at + rings[Mathf.Max(r - 1, 0)].x * Mathf.Cos(a) + rings[Mathf.Max(r - 1, 0)].y * Mathf.Sin(a), o1 = rings[Mathf.Min(r + 1, rings.Length - 1)].at + rings[Mathf.Min(r + 1, rings.Length - 1)].x * Mathf.Cos(a) + rings[Mathf.Min(r + 1, rings.Length - 1)].y * Mathf.Sin(a);
                    var nn = Vector3.Cross(along, o1 - o0); if (Vector3.Dot(nn, o) < 0) nn = -nn; if (nn.sqrMagnitude < 1e-12f) nn = o.sqrMagnitude > 0 ? o : up;
                    P(at + o, nn.normalized);
                }
            }
            for (int r = 0; r + 1 < rings.Length; r++) for (int i = 0; i < seg; i++)
            {
                int a = start + r * (seg + 1) + i, b = a + seg + 1;
                t.AddRange(flip ? new[] { a, b, a + 1, a + 1, b, b + 1 } : new[] { a, a + 1, b, a + 1, b + 1, b });
            }
            if (caps) foreach (int r in new[] { 0, rings.Length - 1 })
            {
                var (at, x, y) = rings[r]; if (x.sqrMagnitude < 1e-8f) continue;
                var nn = (r == 0 ? -way : way).normalized; int m = P(at, nn);
                for (int i = 0; i <= seg; i++) { float a = i * 2 * Mathf.PI / seg; P(at + x * Mathf.Cos(a) + y * Mathf.Sin(a), nn); }
                for (int i = 1; i <= seg; i++) t.AddRange((r == 0) != flip ? new[] { m, m + i + 1, m + i } : new[] { m, m + i, m + i + 1 });
            }
            return this;
        }

        public MeshKit Tube(IList<Vector3> path, float r, int seg = 8) => Pipe(path.Count > 2 && !hard ? Bend(path, 0.2f, 3) : path, r, seg);

        /// <summary>A soft blob, like snow lying on something.</summary>
        public MeshKit Blob(Vector3 at, Vector3 size, float bumpy = 0, int seg = 14, float from = -0.3f)
        {
            var rings = new List<(Vector3, Vector3, Vector3)>();
            for (int i = 0; i <= 6; i++)
            {
                float y = Mathf.Lerp(from, 0.999f, i / 6f), r = Mathf.Sqrt(1 - y * y); if (bumpy > 0) r *= 1 + bumpy * Mathf.Sin(i * 2.1f + at.x * 3);
                rings.Add((at + new Vector3(0, y * size.y, 0), Vector3.right * (r * size.x), Vector3.back * (r * size.z)));
            }
            return Loft(rings.ToArray(), seg, false);
        }

        public MeshKit Add(MeshKit o, Matrix4x4 m)
        {
            int s = v.Count; var nm = m.inverse.transpose; bool flip = m.determinant < 0;
            foreach (var p in o.v) v.Add(m.MultiplyPoint3x4(p)); foreach (var p in o.n) n.Add(nm.MultiplyVector(p).normalized);
            c.AddRange(o.c); uv.AddRange(o.uv);
            for (int i = 0; i < o.t.Count; i += 3) { t.Add(s + o.t[i]); t.Add(s + o.t[i + (flip ? 2 : 1)]); t.Add(s + o.t[i + (flip ? 1 : 2)]); }
            return this;
        }

        public Mesh Build(string name)
        {
            var m = new Mesh { name = name };
            if (v.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(v); m.SetNormals(n); m.SetColors(c); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateBounds();
            return m;
        }
    }
}
