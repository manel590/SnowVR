using System;
using UnityEngine;

namespace SnowVR
{
    /// <summary>The small things that make the square feel lived in: benches, ski racks, a terrace with parasols, a snowmobile, flags and the big map.</summary>
    public static class Village
    {
        public static readonly Vector2 Map = new(83.5f, 1768.5f); public const float MapTurn = -22;
        static readonly Color Oak = MeshKit.C(0.36f, 0.21f, 0.10f, 0.25f), Pale = MeshKit.C(0.52f, 0.35f, 0.19f, 0.25f), Iron = MeshKit.C(0.10f, 0.105f, 0.115f, 0.55f), Zinc = MeshKit.C(0.50f, 0.53f, 0.55f, 0.6f), White = MeshKit.C(0.90f, 0.91f, 0.93f, 0.45f), Snow = MeshKit.C(0.80f, 0.83f, 0.88f, 0.15f);
        static readonly Color[] Bright = { MeshKit.C(0.72f, 0.06f, 0.04f, 0.6f), MeshKit.C(0.03f, 0.24f, 0.60f, 0.6f), MeshKit.C(0.85f, 0.45f, 0.02f, 0.6f), MeshKit.C(0.03f, 0.45f, 0.30f, 0.6f), MeshKit.C(0.86f, 0.87f, 0.90f, 0.6f), MeshKit.C(0.36f, 0.10f, 0.45f, 0.6f) };
        static Quaternion E(float x, float y, float z) => Quaternion.Euler(x, y, z);

        /// <summary>Where, turned how, and what.</summary>
        public static readonly (float x, float z, float turn, Action<MeshKit> make)[] All =
        {
            (Map.x, Map.y, MapTurn, BigMap), (91.5f, 1771.5f, 12, k => { Rack(k, 1); Bench(k, new Vector3(2.7f, 0, 0.3f)); }), (128.5f, 1772.5f, -8, k => { Rack(k, 2); Bin(k, new Vector3(-2.2f, 0, 0)); }), (138, 1770, 0, Terrace), (156, 1768, 24, Mobile), (62, 1769.5f, 10, k => { Rack(k, 3); Bench(k, new Vector3(-2.8f, 0, 0.2f)); Bin(k, new Vector3(2.2f, 0, 0)); }),
            (49, 1771, -30, Mobile), (-52, 1770, 0, Terrace), (-78, 1768.5f, 14, k => { Rack(k, 4); Bench(k, new Vector3(2.7f, 0, 0.3f)); Bin(k, new Vector3(-2.2f, 0, 0)); }), (-112, 1769, -12, k => { Rack(k, 5); Bench(k, new Vector3(-2.8f, 0, 0.2f)); }), (-140, 1770, 200, Mobile), (174, 1770, 8, k => { Rack(k, 6); Bench(k, new Vector3(2.7f, 0, 0.3f)); }),
            (94.2f, 1777.5f, 0, Flags), (124.4f, 1777.5f, 0, Flags),
        };

        /// <summary>Round places you cannot walk through: x, z, radius.</summary>
        public static readonly Vector3[] Solid = { new(Map.x, Map.y, 1.6f), new(91.5f, 1771.5f, 1.5f), new(128.5f, 1772.5f, 1.5f), new(138, 1770, 4.0f), new(156, 1768, 1.5f), new(62, 1769.5f, 1.5f), new(49, 1771, 1.5f), new(-52, 1770, 4.0f), new(-78, 1768.5f, 1.5f), new(-112, 1769, 1.5f), new(-140, 1770, 1.5f), new(174, 1770, 1.5f) };

        static void Small(MeshKit k, Vector3 at, Vector3 size, Quaternion? q = null) { k.hard = true; k.Box(at, size, q); k.hard = false; }

        /// <summary>A rack where people leave their skis and boards.</summary>
        static void Rack(MeshKit k, int seed)
        {
            k.paint = Zinc; foreach (int s in new[] { -1, 1 }) k.Pipe(MeshKit.Bend(new[] { new Vector3(s * 1.55f, 0.03f, -0.45f), new Vector3(s * 1.55f, 0.03f, 0.35f), new Vector3(s * 1.55f, 1.12f, 0.12f), new Vector3(s * 1.55f, 0.03f, -0.45f) }, 0.12f, 3), 0.03f, 8); k.Cyl(new Vector3(-1.6f, 1.08f, 0.13f), new Vector3(1.6f, 1.08f, 0.13f), 0.028f, -1, 8); k.Cyl(new Vector3(-1.6f, 0.30f, 0.30f), new Vector3(1.6f, 0.30f, 0.30f), 0.028f, -1, 8);
            var r = new System.Random(seed); for (int i = 0; i < 9; i++)
            {
                if (r.Next(5) == 0) continue; float x = -1.36f + i * 0.34f, tall = 1.55f + 0.25f * (float)r.NextDouble(); bool board = r.Next(4) == 0; k.paint = Bright[r.Next(Bright.Length)]; var q = E(11, 0, (float)r.NextDouble() * 5 - 2.5f);
                foreach (float o in board ? new[] { 0f } : new[] { -0.045f, 0.045f }) { float w = board ? 0.13f : 0.042f; k.Sweep(new[] { new Vector3(x + o, 0.0f, -0.12f), new Vector3(x + o, 0, -0.12f) + q * new Vector3(0, 0.12f, 0), new Vector3(x + o, 0, -0.12f) + q * new Vector3(0, tall - 0.18f, 0), new Vector3(x + o, 0, -0.12f) + q * new Vector3(0, tall - 0.05f, -0.03f), new Vector3(x + o, 0, -0.12f) + q * new Vector3(0, tall, -0.07f) }, f => new Vector2(f > 0.9f ? w * 0.45f : w, 0.007f), Vector3.right, 3, 6); }
                if (!board) { k.paint = Iron; foreach (float o in new[] { -0.045f, 0.045f }) Small(k, new Vector3(x + o, 0, -0.12f) + q * new Vector3(0, tall * 0.45f, -0.035f), new Vector3(0.055f, 0.26f, 0.05f), q); }
            }
        }

        static void Bench(MeshKit k, Vector3 at)
        {
            k.paint = Iron; foreach (int s in new[] { -1, 1 }) { k.Pipe(MeshKit.Bend(new[] { at + new Vector3(s * 0.70f, 0, -0.24f), at + new Vector3(s * 0.70f, 0.42f, -0.22f), at + new Vector3(s * 0.70f, 0.42f, 0.18f), at + new Vector3(s * 0.70f, 0, 0.24f) }, 0.08f, 3), 0.024f, 8); k.Cyl(at + new Vector3(s * 0.70f, 0.42f, 0.18f), at + new Vector3(s * 0.70f, 0.86f, 0.30f), 0.022f, -1, 8); }
            k.paint = Pale; for (int i = 0; i < 4; i++) k.Box(at + new Vector3(0, 0.46f, -0.20f + i * 0.125f), new Vector3(1.75f, 0.035f, 0.10f), null, 0, 0.014f); for (int i = 0; i < 2; i++) k.Box(at + new Vector3(0, 0.64f + i * 0.16f, 0.235f + i * 0.045f), new Vector3(1.75f, 0.11f, 0.032f), E(15, 0, 0), 0, 0.014f); k.paint = Snow; k.Blob(at + new Vector3(0.45f, 0.47f, 0), new Vector3(0.38f, 0.06f, 0.2f), 0.05f, 10, 0);
        }

        static void Bin(MeshKit k, Vector3 at)
        {
            k.paint = Iron; k.Cyl(at, at + Vector3.up * 0.86f, 0.24f, 0.27f, 18); k.paint = Oak; for (int i = 0; i < 14; i++) { var q = E(0, i * 360f / 14, 0); Small(k, at + q * new Vector3(0, 0.43f, 0.275f), new Vector3(0.085f, 0.74f, 0.025f), q); } k.paint = Iron; k.Cyl(at + Vector3.up * 1.02f, at + Vector3.up * 1.05f, 0.30f, -1, 18); foreach (int s in new[] { -1, 1 }) k.Cyl(at + new Vector3(s * 0.24f, 0.8f, 0), at + new Vector3(s * 0.24f, 1.03f, 0), 0.014f, -1, 6); k.paint = Snow; k.Blob(at + Vector3.up * 1.05f, new Vector3(0.29f, 0.10f, 0.29f), 0.04f, 14, 0);
        }

        /// <summary>Tables with parasols, benches, cups and a menu.</summary>
        static void Terrace(MeshKit k)
        {
            for (int n = 0; n < 3; n++)
            {
                var o = new Vector3((n - 1) * 2.9f, 0, n == 1 ? 1.1f : -0.6f); var turn = E(0, n * 37, 0); k.paint = Oak; k.Cyl(o + Vector3.up * 0.70f, o + Vector3.up * 0.75f, 0.62f, -1, 28); k.paint = Iron; k.Cyl(o, o + Vector3.up * 0.70f, 0.045f, -1, 10); k.Cyl(o, o + Vector3.up * 0.05f, 0.34f, 0.30f, 18);
                k.paint = Pale; k.Cyl(o + Vector3.up * 0.75f, o + Vector3.up * 2.62f, 0.024f, -1, 8); var c = Bright[n == 1 ? 4 : n]; const int S = 8; for (int i = 0; i < S; i++) { k.paint = i % 2 == 0 ? c : MeshKit.Shiny(White, 0.2f); var a = turn * E(0, i * 360f / S, 0) * new Vector3(0, 0, 1.45f); var b = turn * E(0, (i + 1) * 360f / S, 0) * new Vector3(0, 0, 1.45f); Vector3 top = o + Vector3.up * 2.66f, p = o + a + Vector3.up * 2.12f, q = o + b + Vector3.up * 2.12f; k.Quad(p, q, top, top); var low = Vector3.down * 0.02f; k.Quad(p + low, top + low, top + low, q + low); k.Quad(p, p + Vector3.down * 0.16f, q + Vector3.down * 0.16f, q); k.Quad(q, q + Vector3.down * 0.16f, p + Vector3.down * 0.16f, p); }
                k.paint = Snow; k.Blob(o + Vector3.up * 2.57f, new Vector3(0.55f, 0.16f, 0.55f), 0.03f, 14, 0);
                for (int i = 0; i < 3; i++) { var q = turn * E(0, i * 120, 0); var s = o + q * new Vector3(0, 0, 1.05f); k.paint = Pale; k.Cyl(s + Vector3.up * 0.42f, s + Vector3.up * 0.47f, 0.20f, -1, 16); k.paint = Bright[(i + n) % 4]; k.Cyl(s + Vector3.up * 0.47f, s + Vector3.up * 0.51f, 0.19f, 0.17f, 16); k.paint = Iron; for (int j = 0; j < 3; j++) { var d = E(0, j * 120, 0) * Vector3.forward; k.Cyl(s + d * 0.12f + Vector3.up * 0.43f, s + d * 0.20f, 0.013f, -1, 6); } k.paint = White; var m = o + q * new Vector3(0.12f, 0.75f, 0.36f); k.Cyl(m, m + Vector3.up * 0.085f, 0.036f, 0.042f, 12); k.paint = MeshKit.C(0.10f, 0.045f, 0.02f, 0.7f); k.Cyl(m + Vector3.up * 0.075f, m + Vector3.up * 0.0865f, 0.038f, -1, 12); }
            }
            foreach (int s in new[] { -1, 1 }) { k.paint = Oak; foreach (int e in new[] { -1, 1 }) k.Box(new Vector3(-2.6f, 0.52f, -2.4f) + E(s * 14, 0, 0) * new Vector3(e * 0.33f, 0, s * 0.06f), new Vector3(0.05f, 1.15f, 0.03f), E(s * 14, 0, 0), 0, 0.01f); k.paint = MeshKit.C(0.03f, 0.04f, 0.04f, 0.1f); k.Box(new Vector3(-2.6f, 0.62f, -2.4f) + E(s * 14, 0, 0) * new Vector3(0, 0, s * 0.06f), new Vector3(0.62f, 0.82f, 0.02f), E(s * 14, 0, 0), 0, 0.008f); k.paint = White; for (int i = 0; i < 4; i++) Small(k, new Vector3(-2.6f, 0.62f, -2.4f) + E(s * 14, 0, 0) * new Vector3(0, 0.26f - i * 0.15f, s * 0.075f), new Vector3(0.42f - 0.08f * (i % 3), 0.025f, 0.006f), E(s * 14, 0, 0)); }
        }

        /// <summary>The snowmobile of the ski patrol.</summary>
        static void Mobile(MeshKit k)
        {
            k.paint = Iron; k.Sweep(MeshKit.Bend(new[] { new Vector3(0, 0.30f, -1.25f), new Vector3(0, 0.06f, -1.0f), new Vector3(0, 0.06f, 0.15f), new Vector3(0, 0.36f, 0.45f), new Vector3(0, 0.46f, -1.1f) }, 0.12f, 4), _ => new Vector2(0.20f, 0.03f), Vector3.right, 5, 10); k.hard = true; for (int i = 0; i < 12; i++) k.Box(new Vector3(0, 0.025f, -1.0f + i * 0.10f), new Vector3(0.40f, 0.03f, 0.02f)); k.hard = false;
            k.paint = Bright[0]; k.Sweep(new[] { new Vector3(0, 0.42f, -0.35f), new Vector3(0, 0.56f, 0.05f), new Vector3(0, 0.58f, 0.55f), new Vector3(0, 0.47f, 1.0f), new Vector3(0, 0.36f, 1.32f) }, f => new Vector2(Mathf.Lerp(0.22f, 0.40f, Mathf.Sin(f * Mathf.PI)), Mathf.Lerp(0.09f, 0.25f, Mathf.Sin(Mathf.Min(1, f * 1.3f) * Mathf.PI * 0.85f))), Vector3.right, 2.8f, 20); k.paint = White; foreach (int s in new[] { -1, 1 }) k.Box(new Vector3(s * 0.385f, 0.56f, 0.5f), new Vector3(0.03f, 0.10f, 0.6f), E(0, 0, s * -8), 0, 0.012f);
            k.paint = MeshKit.C(0.04f, 0.042f, 0.05f, 0.35f); k.Sweep(new[] { new Vector3(0, 0.62f, -0.05f), new Vector3(0, 0.64f, -0.35f), new Vector3(0, 0.66f, -0.85f), new Vector3(0, 0.66f, -1.2f) }, f => new Vector2(0.17f + 0.04f * f, 0.10f), Vector3.right, 3.2f, 16); k.paint = MeshKit.C(0.02f, 0.03f, 0.045f, 0.97f); k.Sweep(new[] { new Vector3(0, 0.76f, 0.62f), new Vector3(0, 0.98f, 0.42f), new Vector3(0, 1.14f, 0.32f) }, f => new Vector2(Mathf.Lerp(0.30f, 0.20f, f), 0.010f), Vector3.right, 2.4f, 10);
            k.paint = Iron; k.Pipe(MeshKit.Bend(new[] { new Vector3(-0.36f, 0.90f, 0.08f), new Vector3(-0.12f, 0.93f, 0.20f), new Vector3(0.12f, 0.93f, 0.20f), new Vector3(0.36f, 0.90f, 0.08f) }, 0.08f, 3), 0.017f, 8); k.Cyl(new Vector3(0, 0.70f, 0.30f), new Vector3(0, 0.93f, 0.20f), 0.025f, -1, 8); foreach (int s in new[] { -1, 1 }) { k.Cyl(new Vector3(s * 0.25f, 0.40f, 0.85f), new Vector3(s * 0.46f, 0.12f, 0.95f), 0.022f, -1, 8); k.Cyl(new Vector3(s * 0.25f, 0.55f, 0.75f), new Vector3(s * 0.46f, 0.14f, 0.95f), 0.030f, 0.022f, 8); k.Sweep(MeshKit.Bend(new[] { new Vector3(s * 0.47f, 0.04f, 0.35f), new Vector3(s * 0.47f, 0.04f, 1.35f), new Vector3(s * 0.47f, 0.24f, 1.62f) }, 0.25f, 4), _ => new Vector2(0.07f, 0.012f), Vector3.right, 3, 8); }
            k.paint = MeshKit.C(1.3f, 1.25f, 1.1f, 0.9f); foreach (int s in new[] { -1, 1 }) k.Blob(new Vector3(s * 0.14f, 0.56f, 1.17f), new Vector3(0.075f, 0.055f, 0.06f), 0, 10, -0.9f); k.paint = MeshKit.C(0.9f, 0.05f, 0.03f, 0.8f); Small(k, new Vector3(0, 0.66f, -1.41f), new Vector3(0.26f, 0.05f, 0.03f)); k.paint = Zinc; k.Pipe(MeshKit.Bend(new[] { new Vector3(-0.2f, 0.62f, -1.1f), new Vector3(-0.2f, 0.78f, -1.45f), new Vector3(0.2f, 0.78f, -1.45f), new Vector3(0.2f, 0.62f, -1.1f) }, 0.08f, 3), 0.016f, 8);
        }

        /// <summary>What stands on the terrace of a mountain restaurant.</summary>
        public static MeshKit Cafe() { var k = new MeshKit(); Terrace(k); var f = new MeshKit(); Flags(f); k.Add(f, Matrix4x4.Translate(new Vector3(5.2f, 0, 3.6f))); return k; }

        /// <summary>Three flags in a row.</summary>
        static void Flags(MeshKit k)
        {
            for (int n = 0; n < 2; n++) { var o = new Vector3((n - 0.5f) * 1.5f, 0, 0); k.paint = White; k.Cyl(o, o + Vector3.up * 6.4f, 0.045f, 0.028f, 10); k.Blob(o + Vector3.up * 6.42f, Vector3.one * 0.06f, 0, 8, -0.95f); k.paint = Bright[n == 0 ? 1 : 2]; Vector3 P(int i, float y) => o + new Vector3(0.05f + 0.052f * i, y - 0.004f * i * i * 0.12f, 0.09f * Mathf.Sin(i * 0.55f + n)); for (int i = 0; i < 12; i++) { k.Quad(P(i, 4.3f), P(i, 6.25f), P(i + 1, 6.25f), P(i + 1, 4.3f)); k.Quad(P(i + 1, 4.3f), P(i + 1, 6.25f), P(i, 6.25f), P(i, 4.3f)); } k.paint = Snow; k.Blob(o, new Vector3(0.4f, 0.16f, 0.4f), 0.04f, 12, 0); }
        }

        /// <summary>The big map of the resort, with every run drawn in its colour.</summary>
        static void BigMap(MeshKit k)
        {
            k.paint = Oak; foreach (int s in new[] { -1, 1 }) k.Cyl(new Vector3(s * 1.55f, -0.4f, 0), new Vector3(s * 1.55f, 3.5f, 0), 0.10f, 0.085f, 14); k.Box(new Vector3(0, 3.28f, 0), new Vector3(3.5f, 0.42f, 0.12f), null, 0, 0.05f); k.paint = White; k.Box(new Vector3(0, 2.0f, 0), new Vector3(3.0f, 2.2f, 0.07f), null, 0, 0.03f);
            k.paint = Snow; k.Blob(new Vector3(0, 3.48f, 0), new Vector3(1.75f, 0.13f, 0.12f), 0.02f, 14, 0);
        }
    }
}
