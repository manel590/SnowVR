using System.Collections.Generic;
using UnityEngine;

namespace SnowVR
{
    /// <summary>The shape of every man-made thing: boards, skis, boots, poles, the chairlift, huts, gates.</summary>
    public static class Props
    {
        static readonly Color Steel = MeshKit.C(0.42f, 0.44f, 0.47f, 0.55f), Dark = MeshKit.C(0.05f, 0.055f, 0.065f, 0.35f), Rubber = MeshKit.C(0.03f, 0.03f, 0.032f, 0.15f), Snowy = MeshKit.C(0.9f, 0.93f, 0.97f, 0.1f);
        static Quaternion E(float x, float y, float z) => Quaternion.Euler(x, y, z);

        /// <summary>One snowboard or one ski, with its real curves: narrow waist, a wide round shovel that bends up softly. Nose at +z, base at y = 0.</summary>
        public static MeshKit Plank(Gear g)
        {
            var k = new MeshKit(); const int N = 44, W = 6; float L = g.length, thick = g.board ? 0.011f : 0.019f, wideTip = g.tip * 0.5f; bool twin = g.twin;
            float At(int i) => Mathf.Sin((i * 2f / N - 1) * Mathf.PI / 2); // many rows where the ends are round
            float Half(float s) // s = -1 tail .. 1 nose
            {
                float a = Mathf.Abs(s), wide = s > 0 || twin ? g.tip : Mathf.Lerp(g.waist, g.tip, 0.72f), end = wide * (s > 0 || twin ? 1.02f : 0.62f) / L, contact = 1 - end; // the end is a half circle, not a point
                if (a < contact) return Mathf.Lerp(g.waist, wide, Mathf.SmoothStep(0, 1, Mathf.Pow(a / contact, 1.35f))) * 0.5f;
                float e = (a - contact) / end; return wide * 0.5f * Mathf.Pow(Mathf.Max(0, 1 - Mathf.Pow(e, 2.1f)), 0.5f);
            }
            float Rise(float s) { float a = Mathf.Abs(s), from = s > 0 || twin ? 0.70f : 0.90f, high = g.board ? (s > 0 || twin ? 0.075f : 0.03f) : s > 0 ? 0.105f : twin ? 0.06f : 0.007f, e = Mathf.Max(0, (a - from) / (1 - from)); return high * Mathf.Pow(e, 1.8f); }
            float Thick(float s) => thick * (1 - 0.55f * Mathf.Pow(Mathf.Abs(s), 1.6f));
            void Row(bool top, Color paint)
            {
                k.paint = paint; int first = k.v.Count;
                for (int i = 0; i <= N; i++) { float s = At(i), h = Half(s), slope = (Rise(Mathf.Min(1, s + 0.01f)) - Rise(Mathf.Max(-1, s - 0.01f))) / (0.01f * L); for (int j = 0; j <= W; j++) { float a = Mathf.Sin((j * 2f / W - 1) * Mathf.PI / 2), edge = top ? Mathf.Pow(Mathf.Abs(a), 6) : 0; k.v.Add(new Vector3(a * h, Rise(s) + (top ? Thick(s) * (1 - 0.45f * edge) : 0), s * L * 0.5f)); k.n.Add(top ? new Vector3(Mathf.Sign(a) * edge * 0.9f, 1, -slope).normalized : new Vector3(0, -1, slope).normalized); k.c.Add(paint); k.uv.Add(top ? new Vector2(a * h / g.tip + 0.5f, 0.03f + 0.97f * (s * 0.5f + 0.5f)) : k.plain); } }
                for (int i = 0; i < N; i++) for (int j = 0; j < W; j++) { int a = first + i * (W + 1) + j, b = a + W + 1; k.t.AddRange(top ? new[] { a, b, a + 1, a + 1, b, b + 1 } : new[] { a, a + 1, b, a + 1, b + 1, b }); }
            }
            Row(true, MeshKit.C(1, 1, 1, 0.8f)); Row(false, MeshKit.C(0.03f, 0.03f, 0.035f, 0.5f));
            foreach (int side in new[] { -1, 1 })
                foreach (var (from, to, c) in new[] { (0f, 0.22f, MeshKit.C(0.75f, 0.76f, 0.78f, 0.9f)), (0.22f, 0.55f, MeshKit.Shiny(g.c, 0.4f)) })
                {
                    int f = k.v.Count; for (int i = 0; i <= N; i++) { float s = At(i), h = Half(s), e = 0.004f, turn = (Half(Mathf.Min(1, s + e)) - Half(Mathf.Max(-1, s - e))) / (e * L); var n = i == 0 ? Vector3.back : i == N ? Vector3.forward : new Vector3(side, 0, -turn).normalized; foreach (float y in new[] { from, to }) { k.v.Add(new Vector3(side * h, Rise(s) + Thick(s) * y, s * L / 2)); k.n.Add(n); k.c.Add(c); k.uv.Add(k.plain); } }
                    for (int i = 0; i < N; i++) { int a = f + i * 2; k.t.AddRange(side > 0 ? new[] { a, a + 1, a + 3, a, a + 3, a + 2 } : new[] { a, a + 3, a + 1, a, a + 2, a + 3 }); }
                }
            return k;
        }

        /// <summary>A boot, toe at +z, sole at y = 0. The ankle is about 13 cm up.</summary>
        public static MeshKit Boot(bool board, Color main, Color accent, MeshKit bind)
        {
            var k = new MeshKit();
            Vector3 X(float w) => Vector3.right * w; Vector3 Z(float l) => Vector3.back * l;
            if (board)
            {
                k.paint = Rubber; k.Loft(new[] { (new Vector3(0, 0, 0.015f), X(0.052f), Z(0.145f)), (new Vector3(0, 0.03f, 0.015f), X(0.054f), Z(0.15f)) }, 18);
                k.paint = MeshKit.Shiny(main, 0.18f);
                k.Loft(new[] { (new Vector3(0, 0.03f, 0.015f), X(0.052f), Z(0.147f)), (new Vector3(0, 0.07f, 0.01f), X(0.055f), Z(0.14f)), (new Vector3(0, 0.11f, -0.02f), X(0.054f), Z(0.105f)), (new Vector3(0, 0.16f, -0.04f), X(0.054f), Z(0.078f)), (new Vector3(0, 0.24f, -0.035f), X(0.058f), Z(0.075f)), (new Vector3(0, 0.31f, -0.028f), X(0.062f), Z(0.078f)) }, 18);
                k.paint = MeshKit.Shiny(accent, 0.3f);
                for (int i = 0; i < 6; i++) k.Box(new Vector3(0, 0.115f + i * 0.03f, 0.068f - i * 0.0075f), new Vector3(0.05f, 0.007f, 0.012f), E(20, 0, i % 2 * 24 - 12));
                k.Box(new Vector3(0, 0.29f, 0.052f), new Vector3(0.045f, 0.035f, 0.008f), E(-6, 0, 0));
                // binding: base, straps, high back
                bind.paint = Dark; bind.Box(new Vector3(0, 0.004f, 0), new Vector3(0.125f, 0.022f, 0.24f));
                bind.Loft(new[] { (new Vector3(0, 0.02f, -0.115f), X(0.062f), Z(0.02f)), (new Vector3(0, 0.12f, -0.13f), X(0.06f), Z(0.013f)), (new Vector3(0, 0.25f, -0.122f), X(0.045f), Z(0.009f)) }, 12);
                bind.paint = MeshKit.Shiny(accent, 0.45f);
                foreach (var (y, z, tilt) in new[] { (0.118f, 0.035f, -52f), (0.066f, 0.125f, -28f) }) bind.Loft(new[] { (new Vector3(-0.066f, y - 0.05f, z), Vector3.up * 0.02f, Vector3.forward * 0.006f), (new Vector3(-0.05f, y - 0.006f, z), E(tilt, 0, 0) * Vector3.up * 0.02f, Vector3.forward * 0.006f), (new Vector3(0, y + 0.008f, z), E(tilt, 0, 0) * Vector3.up * 0.024f, Vector3.forward * 0.007f), (new Vector3(0.05f, y - 0.006f, z), E(tilt, 0, 0) * Vector3.up * 0.02f, Vector3.forward * 0.006f), (new Vector3(0.066f, y - 0.05f, z), Vector3.up * 0.02f, Vector3.forward * 0.006f) }, 8);
            }
            else
            {
                k.paint = Dark; k.Box(new Vector3(0, 0.012f, 0.0f), new Vector3(0.068f, 0.024f, 0.31f));
                k.paint = MeshKit.Shiny(main, 0.72f);
                k.Loft(new[] { (new Vector3(0, 0.02f, 0.01f), X(0.046f), Z(0.148f)), (new Vector3(0, 0.05f, 0.008f), X(0.05f), Z(0.146f)), (new Vector3(0, 0.095f, -0.01f), X(0.05f), Z(0.12f)), (new Vector3(0, 0.135f, -0.03f), X(0.05f), Z(0.09f)), (new Vector3(0, 0.2f, -0.018f), X(0.053f), Z(0.078f)), (new Vector3(0, 0.30f, 0.008f), X(0.057f), Z(0.08f)) }, 18);
                k.paint = MeshKit.Shiny(main * 0.35f, 0.5f); k.Loft(new[] { (new Vector3(0, 0.30f, 0.008f), X(0.052f), Z(0.074f)), (new Vector3(0, 0.335f, 0.016f), X(0.055f), Z(0.077f)) }, 16);
                k.paint = MeshKit.Shiny(accent, 0.8f);
                foreach (var (y, z, tilt) in new[] { (0.075f, 0.095f, -58f), (0.115f, 0.052f, -48f), (0.19f, 0.063f, -12f), (0.265f, 0.08f, -10f) }) { k.Box(new Vector3(0.018f, y, z), new Vector3(0.075f, 0.018f, 0.008f), E(tilt, 0, 4)); k.Box(new Vector3(0.05f, y - 0.006f, z - 0.014f), new Vector3(0.012f, 0.02f, 0.03f), E(tilt, 0, 0)); }
                // binding: toe piece and heel piece
                bind.paint = Dark; bind.Box(new Vector3(0, -0.012f, 0.19f), new Vector3(0.062f, 0.034f, 0.075f)); bind.Box(new Vector3(0, -0.012f, -0.19f), new Vector3(0.058f, 0.045f, 0.08f)); bind.Box(new Vector3(0, -0.024f, 0), new Vector3(0.05f, 0.012f, 0.42f));
                bind.paint = MeshKit.Shiny(accent, 0.6f); bind.Box(new Vector3(0, 0.012f, 0.183f), new Vector3(0.05f, 0.02f, 0.04f), E(18, 0, 0)); bind.Box(new Vector3(0, 0.03f, -0.196f), new Vector3(0.036f, 0.018f, 0.075f), E(32, 0, 0));
            }
            return k;
        }

        /// <summary>A ski pole: the hand is at 0, the tip is 1.12 m below.</summary>
        public static MeshKit Pole(Color main)
        {
            var k = new MeshKit { paint = Rubber };
            k.Loft(new[] { (new Vector3(0, 0.075f, 0), Vector3.right * 0.012f, Vector3.back * 0.014f), (new Vector3(0, 0.068f, 0), Vector3.right * 0.021f, Vector3.back * 0.023f), (new Vector3(0, 0.04f, 0), Vector3.right * 0.015f, Vector3.back * 0.017f), (new Vector3(0, -0.03f, 0), Vector3.right * 0.016f, Vector3.back * 0.018f), (new Vector3(0, -0.08f, 0), Vector3.right * 0.013f, Vector3.back * 0.014f) }, 12);
            k.paint = MeshKit.Shiny(main, 0.8f); k.Cyl(new Vector3(0, -0.08f, 0), new Vector3(0, -1.06f, 0), 0.0088f, 0.0055f, 10);
            k.paint = MeshKit.C(0.9f, 0.9f, 0.92f, 0.6f); k.Cyl(new Vector3(0, -0.36f, 0), new Vector3(0, -0.42f, 0), 0.0087f, 0.0085f, 10);
            k.paint = Dark; k.Loft(new[] { (new Vector3(0, -1.045f, 0), Vector3.right * 0.009f, Vector3.back * 0.009f), (new Vector3(0, -1.052f, 0), Vector3.right * 0.033f, Vector3.back * 0.033f), (new Vector3(0, -1.058f, 0), Vector3.right * 0.033f, Vector3.back * 0.033f), (new Vector3(0, -1.062f, 0), Vector3.right * 0.008f, Vector3.back * 0.008f) }, 14);
            k.paint = Steel; k.Cyl(new Vector3(0, -1.06f, 0), new Vector3(0, -1.12f, 0), 0.005f, 0.0015f, 8);
            k.paint = Dark; var strap = new List<Vector3>(); for (int i = 0; i <= 10; i++) { float a = i * Mathf.PI * 2 / 10; strap.Add(new Vector3(0, 0.05f - 0.045f * (1 - Mathf.Cos(a)), -0.02f - 0.035f * Mathf.Sin(a * 0.5f))); }
            return k.Tube(strap, 0.004f, 5);
        }

        static readonly Color Shell = MeshKit.C(0.80f, 0.81f, 0.83f, 0.6f), Frame = MeshKit.C(0.13f, 0.14f, 0.155f, 0.6f), Leather = MeshKit.C(0.05f, 0.053f, 0.06f, 0.32f);
        static Color Accent(int colour) { var c = Track.All[colour].paint; return MeshKit.C(Mathf.Max(c.r, 0.03f), Mathf.Max(c.g, 0.03f), Mathf.Max(c.b, 0.035f), 0.5f); }

        /// <summary>Chair for four, like the modern ones: a bent hanger, one round frame, soft seats with head rolls in the colour of the lift. The rope grip is at 0, everything hangs below. You look towards +z.</summary>
        public static MeshKit Chair(int colour)
        {
            var k = new MeshKit();
            // the grip that holds the rope: a cast body, two rollers and a spring
            k.paint = Shell; k.Box(new Vector3(0, 0.07f, 0), new Vector3(0.15f, 0.15f, 0.46f), null, 0, 0.055f); k.paint = Rubber; k.Box(new Vector3(0, -0.035f, 0), new Vector3(0.085f, 0.07f, 0.30f), null, 0, 0.02f);
            k.paint = Steel; foreach (float z in new[] { -0.17f, 0.17f }) { k.Cyl(new Vector3(-0.115f, 0.12f, z), new Vector3(0.115f, 0.12f, z), 0.052f, -1, 16); } for (int i = 0; i < 7; i++) k.Cyl(new Vector3(0.10f, 0.045f, -0.105f + i * 0.032f), new Vector3(0.10f, 0.045f, -0.088f + i * 0.032f), 0.032f, -1, 12);
            // the hanger: one forged arm, thick at the top and slim at the bottom
            k.paint = Shell; k.Sweep(MeshKit.Bend(new[] { new Vector3(0, 0.02f, 0), new Vector3(0, -0.40f, -0.03f), new Vector3(0, -0.92f, -0.46f), new Vector3(0, -1.66f, -0.56f), new Vector3(0, -1.99f, -0.42f) }, 0.34f, 7), f => new Vector2(Mathf.Lerp(0.055f, 0.040f, f), Mathf.Lerp(0.085f, 0.052f, f)), Vector3.right, 4, 16);
            k.paint = Frame; k.Box(new Vector3(0, -2.0f, -0.42f), new Vector3(0.30f, 0.17f, 0.19f), null, 0, 0.06f); k.paint = Steel; k.Cyl(new Vector3(-0.19f, -1.95f, -0.45f), new Vector3(0.19f, -1.95f, -0.45f), 0.028f, -1, 12);
            // the frame: one long bent tube around everybody
            k.paint = Frame; k.Pipe(MeshKit.Bend(new[] { new Vector3(-1.16f, -3.02f, 0.27f), new Vector3(-1.16f, -3.02f, -0.27f), new Vector3(-1.16f, -2.02f, -0.45f), new Vector3(1.16f, -2.02f, -0.45f), new Vector3(1.16f, -3.02f, -0.27f), new Vector3(1.16f, -3.02f, 0.27f) }, 0.20f, 7), 0.031f, 12);
            k.Cyl(new Vector3(-1.15f, -3.03f, 0.17f), new Vector3(1.15f, -3.03f, 0.17f), 0.022f, -1, 10); k.Cyl(new Vector3(-1.15f, -3.03f, -0.2f), new Vector3(1.15f, -3.03f, -0.2f), 0.022f, -1, 10); k.Cyl(new Vector3(-1.15f, -2.60f, -0.405f), new Vector3(1.15f, -2.60f, -0.405f), 0.02f, -1, 10);
            foreach (int s in new[] { -1, 1 }) { k.paint = Frame; k.Pipe(MeshKit.Bend(new[] { new Vector3(s * 1.16f, -2.57f, -0.35f), new Vector3(s * 1.16f, -2.60f, 0.20f), new Vector3(s * 1.16f, -3.01f, 0.25f) }, 0.12f, 6), 0.019f, 10); k.paint = Rubber; k.Box(new Vector3(s * 1.16f, -2.58f, -0.08f), new Vector3(0.062f, 0.05f, 0.36f), E(3, 0, 0), 0, 0.022f); }
            for (int i = 0; i < 4; i++)
            {
                float x = -0.825f + i * 0.55f; var seat = E(-3, 0, 0); var back = E(-13, 0, 0);
                k.paint = Shell; k.Box(new Vector3(x, -2.992f, -0.01f), new Vector3(0.525f, 0.05f, 0.52f), seat, 0, 0.024f); k.Box(new Vector3(x, -2.62f, -0.365f), new Vector3(0.52f, 0.62f, 0.045f), back, 0, 0.022f);
                k.paint = Leather; k.Box(new Vector3(x, -2.945f, -0.055f), new Vector3(0.505f, 0.09f, 0.36f), seat, 0, 0.042f); k.Box(new Vector3(x, -2.932f, 0.185f), new Vector3(0.505f, 0.105f, 0.15f), seat, 0, 0.05f);
                k.Box(new Vector3(x, -2.79f, -0.283f), new Vector3(0.50f, 0.19f, 0.085f), back, 0, 0.040f); k.Box(new Vector3(x, -2.60f, -0.327f), new Vector3(0.50f, 0.19f, 0.085f), back, 0, 0.040f);
                k.paint = Accent(colour); k.Box(new Vector3(x, -2.43f, -0.362f), new Vector3(0.48f, 0.13f, 0.11f), back, 0, 0.052f);
                // piping along the seat, and the shell seen from behind: ribs and two bolts
                k.Cyl(new Vector3(x - 0.235f, -2.885f, 0.13f), new Vector3(x + 0.235f, -2.885f, 0.13f), 0.007f, -1, 6); k.hard = true; k.paint = Frame; foreach (float o in new[] { -0.16f, 0, 0.16f }) k.Box(new Vector3(x + o, -2.62f, -0.394f), new Vector3(0.018f, 0.50f, 0.014f), back); k.hard = false; k.paint = Steel; foreach (float o in new[] { -0.2f, 0.2f }) k.Cyl(new Vector3(x + o, -2.44f, -0.445f), new Vector3(x + o, -2.44f, -0.460f), 0.014f, -1, 6);
            }
            // the tinted hood against wind and snow, folded back behind you
            Hood(k, colour, 8);
            // number plates, reflectors, the hinge of the safety bar, and a spring leg at the hanger
            k.paint = MeshKit.C(0.93f, 0.94f, 0.955f, 0.45f); k.Box(new Vector3(0, -1.80f, -0.60f), new Vector3(0.20f, 0.15f, 0.02f), E(6, 0, 0), 0, 0.008f); k.paint = Accent(colour); k.Box(new Vector3(0, -1.755f, -0.612f), new Vector3(0.20f, 0.035f, 0.012f), E(6, 0, 0), 0, 0.004f);
            foreach (int s in new[] { -1, 1 }) { k.paint = Steel; k.Cyl(new Vector3(s * 1.115f, -2.32f, -0.36f), new Vector3(s * 1.205f, -2.32f, -0.36f), 0.048f, -1, 14); k.paint = MeshKit.C(0.85f, 0.30f, 0.02f, 0.8f); k.hard = true; k.Box(new Vector3(s * 1.195f, -2.80f, -0.315f), new Vector3(0.012f, 0.12f, 0.035f), E(-10, 0, 0)); k.hard = false; k.paint = Frame; k.Cyl(new Vector3(s * 0.16f, -1.98f, -0.45f), new Vector3(s * 0.62f, -2.04f, -0.46f), 0.017f, -1, 8); }
            k.paint = Rubber; k.Cyl(new Vector3(0, -1.28f, -0.60f), new Vector3(0, -1.72f, -0.63f), 0.032f, -1, 10); k.paint = Steel; k.Cyl(new Vector3(0, -1.12f, -0.585f), new Vector3(0, -1.30f, -0.60f), 0.016f, -1, 8);
            return k;
        }

        static void Hood(MeshKit k, int colour, int steps)
        {
            var arc = MeshKit.Bend(new[] { new Vector3(0, -2.50f, -0.56f), new Vector3(0, -1.98f, -0.80f), new Vector3(0, -1.42f, -0.80f), new Vector3(0, -1.20f, -0.70f) }, 0.4f, steps); var a = Accent(colour);
            k.paint = MeshKit.C(0.012f + a.r * 0.10f, 0.016f + a.g * 0.10f, 0.022f + a.b * 0.10f, 0.97f); k.Sweep(arc, _ => new Vector2(1.13f, 0.010f), Vector3.right, 2, steps > 4 ? 8 : 4); if (steps < 5) return;
            k.paint = Frame; foreach (int s in new[] { -1, 1 }) { var side = new List<Vector3>(); foreach (var p in arc) side.Add(p + new Vector3(s * 1.13f, 0, 0)); side.Insert(0, new Vector3(s * 1.15f, -2.40f, -0.40f)); k.Pipe(side, 0.015f, 7); } k.Cyl(new Vector3(-1.13f, -1.20f, -0.70f), new Vector3(1.13f, -1.20f, -0.70f), 0.017f, -1, 8);
        }

        /// <summary>Somebody who sits in a chair and enjoys the view. The rope is at 0, like for the chair.</summary>
        public static MeshKit Guest(int look, bool near)
        {
            var k = new MeshKit { hard = !near }; int seg = near ? 9 : 5; var coat = new[] { MeshKit.C(0.70f, 0.10f, 0.05f, 0.25f), MeshKit.C(0.03f, 0.22f, 0.50f, 0.25f), MeshKit.C(0.80f, 0.42f, 0.03f, 0.25f), MeshKit.C(0.10f, 0.42f, 0.33f, 0.25f) }[look % 4]; var legs = new[] { MeshKit.C(0.03f, 0.035f, 0.05f, 0.2f), MeshKit.C(0.30f, 0.31f, 0.33f, 0.2f), MeshKit.C(0.02f, 0.05f, 0.12f, 0.2f), MeshKit.C(0.05f, 0.05f, 0.05f, 0.2f) }[look % 4]; var hat = new[] { MeshKit.C(0.85f, 0.86f, 0.88f, 0.7f), MeshKit.C(0.03f, 0.03f, 0.04f, 0.7f), MeshKit.C(0.04f, 0.20f, 0.35f, 0.7f), MeshKit.C(0.75f, 0.12f, 0.06f, 0.7f) }[look % 4];
            foreach (int s in new[] { -1, 1 })
            {
                k.paint = legs; k.Cyl(new Vector3(s * 0.09f, -2.80f, -0.05f), new Vector3(s * 0.105f, -2.80f, 0.42f), 0.092f, 0.074f, seg); k.Cyl(new Vector3(s * 0.105f, -2.78f, 0.42f), new Vector3(s * 0.11f, -3.24f, 0.50f), 0.076f, 0.078f, seg);
                k.paint = Dark; k.Cyl(new Vector3(s * 0.11f, -3.18f, 0.50f), new Vector3(s * 0.11f, -3.40f, 0.53f), 0.070f, 0.080f, seg); bool h = k.hard; k.hard = true; k.Box(new Vector3(s * 0.11f, -3.42f, 0.60f), new Vector3(0.09f, 0.05f, 0.30f)); k.paint = hat; k.Box(new Vector3(s * 0.11f, -3.455f, 0.55f), new Vector3(0.085f, 0.018f, 1.35f)); k.Box(new Vector3(s * 0.11f, -3.415f, 1.29f), new Vector3(0.080f, 0.016f, 0.20f), E(-24, 0, 0)); k.hard = h;
                k.paint = coat; k.Cyl(new Vector3(s * 0.215f, -2.36f, -0.17f), new Vector3(s * 0.255f, -2.62f, -0.02f), 0.066f, 0.058f, seg); k.Cyl(new Vector3(s * 0.255f, -2.62f, -0.03f), new Vector3(s * 0.13f, -2.66f, 0.24f), 0.058f, 0.046f, seg); k.paint = Dark; if (near) k.Blob(new Vector3(s * 0.12f, -2.66f, 0.27f), new Vector3(0.052f, 0.05f, 0.065f), 0, 8, -0.95f);
            }
            k.paint = coat; k.Loft(new[] { (new Vector3(0, -2.88f, -0.09f), Vector3.right * 0.185f, Vector3.back * 0.145f), (new Vector3(0, -2.62f, -0.13f), Vector3.right * 0.185f, Vector3.back * 0.135f), (new Vector3(0, -2.38f, -0.18f), Vector3.right * 0.215f, Vector3.back * 0.125f), (new Vector3(0, -2.28f, -0.19f), Vector3.right * 0.13f, Vector3.back * 0.10f), (new Vector3(0, -2.22f, -0.18f), Vector3.right * 0.085f, Vector3.back * 0.085f) }, near ? 12 : 6);
            k.paint = hat; k.Blob(new Vector3(0, -2.10f, -0.155f), new Vector3(0.118f, 0.135f, 0.138f), 0, near ? 12 : 6, -0.8f); k.paint = MeshKit.C(0.55f, 0.36f, 0.27f, 0.2f); k.hard = true; k.Box(new Vector3(0, -2.165f, -0.055f), new Vector3(0.12f, 0.08f, 0.07f)); k.paint = MeshKit.C(0.02f, 0.03f, 0.05f, 0.97f); k.Box(new Vector3(0, -2.105f, -0.040f), new Vector3(0.175f, 0.07f, 0.06f)); return k;
        }

        /// <summary>The same chair a bit further away.</summary>
        public static MeshKit ChairMid(int colour)
        {
            var k = new MeshKit { paint = Shell }; k.Sweep(MeshKit.Bend(new[] { new Vector3(0, 0.05f, 0), new Vector3(0, -0.40f, -0.03f), new Vector3(0, -0.92f, -0.46f), new Vector3(0, -1.66f, -0.56f), new Vector3(0, -2.02f, -0.43f) }, 0.3f, 2), _ => new Vector2(0.05f, 0.07f), Vector3.right, 2, 6, false);
            k.paint = Frame; k.Pipe(MeshKit.Bend(new[] { new Vector3(-1.16f, -3.02f, 0.27f), new Vector3(-1.16f, -3.02f, -0.27f), new Vector3(-1.16f, -2.02f, -0.45f), new Vector3(1.16f, -2.02f, -0.45f), new Vector3(1.16f, -3.02f, -0.27f), new Vector3(1.16f, -3.02f, 0.27f) }, 0.2f, 2), 0.032f, 5);
            for (int i = 0; i < 4; i++) { float x = -0.825f + i * 0.55f; k.paint = Leather; k.Box(new Vector3(x, -2.68f, -0.33f), new Vector3(0.51f, 0.42f, 0.10f), E(-13, 0, 0)); k.paint = Accent(colour); k.hard = true; k.Box(new Vector3(x, -2.43f, -0.37f), new Vector3(0.48f, 0.12f, 0.10f), E(-13, 0, 0)); k.hard = false; }
            Hood(k, colour, 2); k.paint = Leather; k.Box(new Vector3(0, -2.96f, 0), new Vector3(2.2f, 0.11f, 0.52f)); return k;
        }

        /// <summary>The same chair for far away.</summary>
        public static MeshKit ChairFar(int colour)
        {
            var k = new MeshKit { hard = true, paint = Shell }; k.Box(new Vector3(0, -1, -0.32f), new Vector3(0.08f, 2, 0.10f), E(12, 0, 0)); k.paint = Frame; k.Box(new Vector3(0, -2.02f, -0.45f), new Vector3(2.3f, 0.06f, 0.06f));
            k.paint = Leather; k.Box(new Vector3(0, -2.72f, -0.32f), new Vector3(2.2f, 0.46f, 0.08f)); k.Box(new Vector3(0, -2.96f, 0), new Vector3(2.2f, 0.09f, 0.5f)); k.paint = Accent(colour); k.Box(new Vector3(0, -2.43f, -0.37f), new Vector3(2.2f, 0.13f, 0.09f)); return k;
        }

        /// <summary>The safety bar with foot rests, turning around the back of the chair.</summary>
        public static MeshKit Bar()
        {
            var k = new MeshKit { paint = Steel }; k.Pipe(MeshKit.Bend(new[] { new Vector3(-1.07f, 0, 0), new Vector3(-1.07f, -0.22f, 0.36f), new Vector3(-1.07f, -0.38f, 0.5f), new Vector3(1.07f, -0.38f, 0.5f), new Vector3(1.07f, -0.22f, 0.36f), new Vector3(1.07f, 0, 0) }, 0.13f, 6), 0.021f, 12);
            for (int i = 0; i < 4; i++) { float x = -0.825f + i * 0.55f; k.paint = Steel; k.Pipe(MeshKit.Bend(new[] { new Vector3(x, -0.38f, 0.5f), new Vector3(x, -0.66f, 0.68f), new Vector3(x, -0.95f, 0.72f) }, 0.14f, 5), 0.014f, 9); k.paint = Rubber; k.Box(new Vector3(x, -0.955f, 0.72f), new Vector3(0.36f, 0.05f, 0.06f), null, 0, 0.024f); k.Box(new Vector3(x, -0.38f, 0.5f), new Vector3(0.40f, 0.066f, 0.066f), null, 0, 0.032f); }
            return k;
        }

        /// <summary>Top of a lift tower: a round beam, wheels that carry the rope, a walkway for the workers. The rope runs at y = 0, 2.7 m to each side.</summary>
        public static MeshKit TowerTop()
        {
            var zinc = MeshKit.C(0.50f, 0.53f, 0.55f, 0.5f); var k = new MeshKit { paint = zinc };
            k.Sweep(new[] { new Vector3(-3.2f, 0.66f, 0), new Vector3(-2.6f, 0.66f, 0), new Vector3(-0.5f, 0.60f, 0), new Vector3(0.5f, 0.60f, 0), new Vector3(2.6f, 0.66f, 0), new Vector3(3.2f, 0.66f, 0) }, f => { float a = Mathf.Abs(f * 2 - 1); return new Vector2(Mathf.Lerp(0.23f, 0.12f, a), Mathf.Lerp(0.27f, 0.13f, a)); }, Vector3.forward, 4, 16);
            k.Cyl(new Vector3(0, -0.15f, 0), new Vector3(0, 0.55f, 0), 0.36f, 0.30f, 20); k.Cyl(new Vector3(0, 0.0f, 0), new Vector3(0, 0.07f, 0), 0.47f, -1, 24);
            foreach (int s in new[] { -1, 1 })
            {
                float x = s * 2.7f;
                // a long beam, two small rocking beams, eight wheels
                k.paint = zinc; k.Box(new Vector3(x + s * 0.17f, 0.40f, 0), new Vector3(0.12f, 0.46f, 0.26f), null, 0, 0.05f); k.Sweep(new[] { new Vector3(x + s * 0.17f, 0.10f, -1.0f), new Vector3(x + s * 0.17f, 0.20f, 0), new Vector3(x + s * 0.17f, 0.10f, 1.0f) }, f => new Vector2(0.035f, Mathf.Lerp(0.12f, 0.06f, Mathf.Abs(f * 2 - 1))), Vector3.right, 4, 12);
                foreach (float z in new[] { -1f, 1f }) { k.paint = zinc; k.Box(new Vector3(x + s * 0.12f, -0.07f, z), new Vector3(0.05f, 0.13f, 1.35f), null, 0, 0.024f); for (int i = 0; i < 4; i++) { float w = z + (i - 1.5f) * 0.44f; k.paint = Rubber; k.Cyl(new Vector3(x - 0.055f, -0.21f, w), new Vector3(x + 0.055f, -0.21f, w), 0.185f, -1, 18); k.paint = Shell; k.Cyl(new Vector3(x - 0.062f, -0.21f, w), new Vector3(x + 0.075f, -0.21f, w), 0.115f, -1, 14); } }
                // walkway with a bent railing
                k.paint = Steel; k.Box(new Vector3(s * 3.35f, -0.40f, 0), new Vector3(0.52f, 0.045f, 3.0f), null, 0, 0.02f); k.Pipe(MeshKit.Bend(new[] { new Vector3(s * 3.59f, -0.40f, -1.45f), new Vector3(s * 3.59f, 0.62f, -1.45f), new Vector3(s * 3.59f, 0.62f, 1.45f), new Vector3(s * 3.59f, -0.40f, 1.45f) }, 0.18f, 5), 0.02f, 8); k.Cyl(new Vector3(s * 3.59f, 0.12f, -1.45f), new Vector3(s * 3.59f, 0.12f, 1.45f), 0.014f, -1, 7); k.Cyl(new Vector3(s * 3.59f, -0.40f, 0), new Vector3(s * 3.59f, 0.62f, 0), 0.016f, -1, 7); k.Cyl(new Vector3(s * 3.1f, 0.6f, 0), new Vector3(s * 3.3f, -0.4f, 0), 0.03f, -1, 8);
            }
            // the lifting frame on top, the phone line, a wind meter and the number plate
            k.paint = zinc; foreach (int s in new[] { -1, 1 }) { k.Pipe(MeshKit.Bend(new[] { new Vector3(s * 1.5f, 0.75f, 0), new Vector3(s * 1.5f, 1.95f, 0), new Vector3(s * 3.0f, 1.95f, 0) }, 0.25f, 4), 0.055f, 10); k.Cyl(new Vector3(s * 1.5f, 1.15f, 0), new Vector3(s * 2.2f, 1.93f, 0), 0.032f, -1, 8); k.paint = Steel; k.Cyl(new Vector3(s * 2.75f, 1.90f, 0), new Vector3(s * 2.75f, 1.66f, 0), 0.05f, -1, 10); k.paint = zinc; }
            k.Cyl(new Vector3(-1.5f, 1.55f, 0), new Vector3(1.5f, 1.55f, 0), 0.035f, -1, 8); k.paint = Dark; k.Cyl(new Vector3(0.45f, 0.95f, -1.4f), new Vector3(0.45f, 0.95f, 1.4f), 0.013f, -1, 6); k.paint = Steel; k.Cyl(new Vector3(-0.5f, 0.8f, 0), new Vector3(-0.5f, 2.15f, 0), 0.014f, -1, 6); for (int i = 0; i < 3; i++) { var d = E(0, i * 120, 0) * Vector3.forward; k.Cyl(new Vector3(-0.5f, 2.15f, 0), new Vector3(-0.5f, 2.15f, 0) + d * 0.14f, 0.005f, -1, 5); k.Blob(new Vector3(-0.5f, 2.15f, 0) + d * 0.16f, new Vector3(0.035f, 0.035f, 0.035f), 0, 7, -0.95f); }
            foreach (int s in new[] { -1, 1 }) { k.paint = MeshKit.C(0.93f, 0.94f, 0.955f, 0.45f); k.Box(new Vector3(0, -0.62f, s * 0.42f), new Vector3(0.62f, 0.50f, 0.03f), null, 0, 0.012f); k.paint = MeshKit.C(0.85f, 0.45f, 0.02f, 0.5f); k.Box(new Vector3(0, -0.42f, s * 0.44f), new Vector3(0.62f, 0.09f, 0.02f), null, 0, 0.008f); }
            k.paint = Snowy; k.Blob(new Vector3(0, 0.80f, 0), new Vector3(2.7f, 0.14f, 0.19f), 0, 14, 0); return k;
        }

        /// <summary>The foot of a tower: concrete, a ring of bolts, and a thick soft mat so nobody gets hurt. The snow is at y = 0.</summary>
        public static MeshKit TowerBase(int colour)
        {
            var k = new MeshKit { paint = MeshKit.C(0.40f, 0.40f, 0.40f, 0.08f) }; k.Cyl(new Vector3(0, -0.9f, 0), new Vector3(0, 0.18f, 0), 0.95f, 0.88f, 20); k.paint = Steel; k.Cyl(new Vector3(0, 0.18f, 0), new Vector3(0, 0.24f, 0), 0.68f, -1, 20); for (int i = 0; i < 10; i++) { var d = E(0, i * 36, 0) * Vector3.forward * 0.60f; k.Cyl(d + Vector3.up * 0.22f, d + Vector3.up * 0.33f, 0.03f, -1, 6); }
            var a = Accent(colour); foreach (var (from, to, c) in new[] { (0.36f, 0.92f, a), (0.94f, 1.50f, MeshKit.C(0.88f, 0.89f, 0.90f, 0.3f)), (1.52f, 2.08f, a) }) { k.paint = c; k.Loft(new[] { (new Vector3(0, from, 0), Vector3.right * 0.58f, Vector3.back * 0.58f), (new Vector3(0, from + 0.05f, 0), Vector3.right * 0.66f, Vector3.back * 0.66f), (new Vector3(0, to - 0.05f, 0), Vector3.right * 0.66f, Vector3.back * 0.66f), (new Vector3(0, to, 0), Vector3.right * 0.58f, Vector3.back * 0.58f) }, 20); }
            k.paint = Dark; k.hard = true; foreach (float y in new[] { 0.64f, 1.22f, 1.80f }) for (int i = 0; i < 12; i++) k.Box(E(0, i * 30, 0) * new Vector3(0, 0, 0.655f) + Vector3.up * y, new Vector3(0.35f, 0.045f, 0.03f), E(0, i * 30, 0)); k.hard = false;
            k.paint = Snowy; k.Blob(new Vector3(0.1f, -0.05f, 0.1f), new Vector3(1.55f, 0.34f, 1.45f), 0.05f, 18, 0); return k;
        }

        /// <summary>Two metres of ladder with a safety ring, on the side of the pole.</summary>
        public static MeshKit TowerLadder()
        {
            var k = new MeshKit { hard = true, paint = Steel }; foreach (int s in new[] { -1, 1 }) k.Box(new Vector3(s * 0.21f, 1, 0.60f), new Vector3(0.04f, 2, 0.05f)); for (int i = 0; i < 6; i++) k.Box(new Vector3(0, 0.17f + i * 0.333f, 0.60f), new Vector3(0.42f, 0.028f, 0.028f)); k.Box(new Vector3(0, 1, 0.48f), new Vector3(0.06f, 0.06f, 0.26f));
            var ring = new List<Vector3>(); for (int i = 0; i <= 8; i++) { float a = Mathf.PI * i / 8; ring.Add(new Vector3(Mathf.Cos(a) * 0.36f, 1, 0.60f + Mathf.Sin(a) * 0.62f)); } k.Sweep(ring, _ => new Vector2(0.024f, 0.007f), Vector3.up, 2, 4, false); foreach (float x in new[] { -0.25f, 0.25f }) k.Box(new Vector3(x, 1, 1.05f), new Vector3(0.03f, 2, 0.01f)); return k;
        }

        public static MeshKit TowerFar()
        {
            var k = new MeshKit { hard = true, paint = MeshKit.C(0.50f, 0.53f, 0.55f, 0.5f) }; k.Box(new Vector3(0, 0.62f, 0), new Vector3(6.3f, 0.36f, 0.36f)); foreach (int s in new[] { -1, 1 }) { k.paint = MeshKit.C(0.16f, 0.17f, 0.18f, 0.3f); k.Box(new Vector3(s * 2.75f, -0.12f, 0), new Vector3(0.14f, 0.42f, 3.6f)); k.paint = Steel; k.Box(new Vector3(s * 3.45f, -0.2f, 0), new Vector3(0.3f, 0.06f, 2.9f)); }
            return k;
        }

        /// <summary>The pole of a tower, 1 metre high (stretched to fit).</summary>
        public static MeshKit TowerPole() { var k = new MeshKit { paint = MeshKit.C(0.50f, 0.53f, 0.55f, 0.5f) }; return k.Cyl(Vector3.zero, Vector3.up, 0.44f, 0.31f, 20, false); }

        static List<Vector3> Row(float x, float y, params float[] z) { var l = new List<Vector3>(); foreach (float q in z) l.Add(new Vector3(x, y, q)); return l; }
        static System.Func<float, Vector2> Sizes(float w, float h, params float[] part) => f => { float a = f * (part.Length - 1); int i = Mathf.Min((int)a, part.Length - 2); float s = Mathf.Lerp(part[i], part[i + 1], a - i); return new Vector2(w * s, h * Mathf.Lerp(s, 1, 0.15f)); };

        /// <summary>Lift station: a white, rounded shell over the big wheel, on two slim legs, and a glass cabin for the operator. Rope height 3.75 m; the lift leaves towards +z.</summary>
        public static MeshKit Station(int colour, int level)
        {
            bool near = level < 2; var k = new MeshKit { hard = level > 0 }; int seg = level == 0 ? 40 : level == 1 ? 22 : 10; float[] z = near ? new[] { -4.55f, -4.5f, -4.3f, -3.95f, -3.3f, -2.2f, 1.6f, 5.4f, 6.5f, 7.15f, 7.5f, 7.7f, 7.75f } : new[] { -4.55f, -4.2f, -3.3f, 6.5f, 7.4f, 7.75f }, p = near ? new[] { 0.42f, 0.60f, 0.77f, 0.90f, 0.98f, 1, 1, 1, 0.98f, 0.90f, 0.77f, 0.60f, 0.42f } : new[] { 0.45f, 0.8f, 1, 1, 0.8f, 0.45f }; const float Y = 5.12f;
            var white = MeshKit.C(0.84f, 0.855f, 0.875f, 0.62f); k.paint = white; k.Sweep(Row(0, Y, z), Sizes(3.45f, 0.74f, p), Vector3.right, 3.6f, seg);
            k.paint = MeshKit.C(0.02f, 0.03f, 0.042f, 0.95f); float[] wider = System.Array.ConvertAll(z, q => 1.6f + (q - 1.6f) * 1.012f); k.Sweep(Row(0, Y + 0.10f, wider), Sizes(3.53f, 0.19f, p), Vector3.right, 14, seg); k.paint = Accent(colour); k.Sweep(Row(0, Y - 0.27f, wider), Sizes(3.53f, 0.06f, p), Vector3.right, 14, seg);
            k.paint = Snowy; k.Sweep(Row(0, Y + 0.72f, z), Sizes(2.95f, 0.17f, p), Vector3.right, 2.6f, near ? 28 : 8); k.paint = MeshKit.C(0.07f, 0.075f, 0.085f, 0.3f); k.Box(new Vector3(0, Y - 0.72f, 1.5f), new Vector3(6.2f, 0.10f, 10.4f), null, 0, 0.045f);
            foreach (float c in new[] { 0f, 5.2f }) { k.paint = white; k.Sweep(new[] { new Vector3(0, -0.6f, c), new Vector3(0, 0.25f, c), new Vector3(0, 1.2f, c), new Vector3(0, 3.6f, c), new Vector3(0, 4.5f, c) }, Sizes(0.42f, 0.42f, 1.05f, 1.0f, 0.82f, 0.82f, 1.25f), Vector3.right, 2.6f, near ? 24 : 8, false); if (near) { k.paint = MeshKit.C(0.42f, 0.42f, 0.42f, 0.1f); k.Box(new Vector3(0, 0, c), new Vector3(1.25f, 0.30f, 1.25f), null, 0, 0.09f); } }
            // operator's cabin: a round booth with a window band all around
            void Booth(Color c, float r, float from, float to, params float[] part) { var up = new List<Vector3>(); for (int i = 0; i < part.Length; i++) up.Add(new Vector3(-5.45f, Mathf.Lerp(from, to, i / (part.Length - 1f)), 1.0f)); k.paint = c; k.Sweep(up, f => { float a = f * (part.Length - 1); int i = Mathf.Min((int)a, part.Length - 2); float s = Mathf.Lerp(part[i], part[i + 1], a - i) * r; return new Vector2(s * 0.95f, s * 1.12f); }, Vector3.right, 3, near ? 32 : 10); }
            Booth(white, 1, -0.5f, 2.55f, 1, 1); Booth(MeshKit.C(0.02f, 0.03f, 0.042f, 0.95f), 1.03f, 1.15f, 2.12f, 1, 1); Booth(Accent(colour), 1.035f, 0.92f, 1.03f, 1, 1); Booth(white, 1.16f, 2.42f, 2.60f, 0.96f, 1, 0.96f); Booth(Snowy, 1.10f, 2.58f, 2.86f, 1, 0.97f, 0.86f, 0.62f, 0.2f);
            if (!near) { k.paint = Dark; k.Cyl(new Vector3(0, 3.70f, 0), new Vector3(0, 3.80f, 0), 2.62f, -1, 14); return k; }
            Machines(k, colour, level);
            // the big wheel
            var ring = new List<Vector3>(); int turns = level == 0 ? 48 : 20; for (int i = 0; i <= turns; i++) { float a = i * Mathf.PI * 2 / turns; ring.Add(new Vector3(Mathf.Cos(a) * 2.62f, 3.75f, Mathf.Sin(a) * 2.62f)); } k.paint = Accent(colour); k.Sweep(ring, _ => new Vector2(0.10f, 0.12f), Vector3.right, 4, level == 0 ? 10 : 4, false); k.paint = Steel; for (int i = 0; i < 8; i++) k.Box(new Vector3(0, 3.75f, 0) + E(0, i * 45, 0) * new Vector3(0, 0, 1.4f), new Vector3(0.13f, 0.10f, 2.4f), E(0, i * 45, 0), 0, 0.04f); k.Cyl(new Vector3(0, 3.55f, 0), new Vector3(0, 4.45f, 0), 0.42f, -1, 24);
            // small tyres that slow the chairs down and speed them up again
            foreach (int s in new[] { -1, 1 }) { if (level == 0) for (int i = 0; i < 11; i++) { float w = 0.5f + i * 0.62f; k.paint = Rubber; k.Cyl(new Vector3(s * 2.7f - 0.05f, 4.05f, w), new Vector3(s * 2.7f + 0.05f, 4.05f, w), 0.16f, -1, 14); k.paint = Shell; k.Cyl(new Vector3(s * 2.7f - 0.058f, 4.05f, w), new Vector3(s * 2.7f + 0.058f, 4.05f, w), 0.075f, -1, 10); } k.paint = Frame; k.Box(new Vector3(s * 2.86f, 4.12f, 3.6f), new Vector3(0.07f, 0.16f, 7.0f), null, 0, 0.03f); }
            k.paint = MeshKit.C(0.06f, 0.065f, 0.07f, 0.12f); k.Box(new Vector3(2.7f, 0.01f, 5.6f), new Vector3(2.5f, 0.05f, 3.6f), null, 0, 0.02f); return k;
        }

        /// <summary>Everything that makes a station a real machine: steel beams, the drive, lamps, mats, ladder, signs, the loading line and the queue ropes.</summary>
        static void Machines(MeshKit k, int colour, int level)
        {
            var a = Accent(colour); var white = MeshKit.C(0.90f, 0.91f, 0.93f, 0.5f); bool all = level == 0, was = k.hard; const float Y = 5.12f;
            void Small(Vector3 at, Vector3 size, Quaternion? q = null) { bool h = k.hard; k.hard = true; k.Box(at, size, q); k.hard = h; }
            // seams of the shell, and grilles where the machine breathes
            k.paint = MeshKit.C(0.30f, 0.31f, 0.33f, 0.4f); foreach (float z in new[] { -0.9f, 1.6f, 4.1f }) k.Sweep(new[] { new Vector3(0, Y, z - 0.014f), new Vector3(0, Y, z + 0.014f) }, _ => new Vector2(3.462f, 0.746f), Vector3.right, 3.6f, all ? 40 : 22, false);
            // steel under the roof: two long beams with flanges, cross beams, and lamps
            k.paint = MeshKit.C(0.20f, 0.21f, 0.225f, 0.45f); foreach (int s in new[] { -1, 1 }) { Small(new Vector3(s * 1.25f, 4.20f, 1.9f), new Vector3(0.05f, 0.24f, 9.0f)); Small(new Vector3(s * 1.25f, 4.32f, 1.9f), new Vector3(0.20f, 0.03f, 9.0f)); Small(new Vector3(s * 1.25f, 4.08f, 1.9f), new Vector3(0.20f, 0.03f, 9.0f)); } for (int i = 0; i < 6; i++) Small(new Vector3(0, 4.29f, -2.2f + i * 1.7f), new Vector3(5.9f, 0.12f, 0.12f));
            k.paint = MeshKit.C(1.5f, 1.42f, 1.25f, 0.9f); foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 4; i++) Small(new Vector3(s * 2.05f, 4.33f, -1.4f + i * 2.2f), new Vector3(0.16f, 0.05f, 1.1f));
            // the drive: gearbox, motor with cooling ribs, shaft, brake disc and its red calipers
            k.paint = a; k.Box(new Vector3(0, 4.22f, 1.75f), new Vector3(1.05f, 0.50f, 1.15f), null, 0, 0.08f); k.paint = MeshKit.C(0.10f, 0.22f, 0.36f, 0.5f); k.Cyl(new Vector3(0, 4.10f, 2.55f), new Vector3(0, 4.10f, 3.95f), 0.33f, -1, all ? 20 : 10); if (all) for (int i = 0; i < 9; i++) { k.paint = MeshKit.C(0.08f, 0.17f, 0.29f, 0.4f); k.Cyl(new Vector3(0, 4.10f, 2.68f + i * 0.14f), new Vector3(0, 4.10f, 2.72f + i * 0.14f), 0.385f, -1, 18); }
            k.paint = Steel; k.Cyl(new Vector3(0, 4.10f, 2.36f), new Vector3(0, 4.10f, 2.40f), 0.44f, -1, all ? 24 : 12); k.Cyl(new Vector3(0, 4.10f, 2.2f), new Vector3(0, 4.10f, 2.6f), 0.07f, -1, 8); k.paint = MeshKit.C(0.75f, 0.04f, 0.03f, 0.5f); foreach (int s in new[] { -1, 1 }) Small(new Vector3(s * 0.40f, 4.10f, 2.38f), new Vector3(0.16f, 0.22f, 0.16f));
            // soft mats around both legs, and bolts at their feet
            foreach (float c in new[] { 0f, 5.2f }) { foreach (var (from, to, col) in new[] { (0.22f, 0.98f, a), (1.0f, 1.76f, white) }) { k.paint = col; k.Loft(new[] { (new Vector3(0, from, c), Vector3.right * 0.50f, Vector3.back * 0.50f), (new Vector3(0, from + 0.05f, c), Vector3.right * 0.56f, Vector3.back * 0.56f), (new Vector3(0, to - 0.05f, c), Vector3.right * 0.56f, Vector3.back * 0.56f), (new Vector3(0, to, c), Vector3.right * 0.46f, Vector3.back * 0.46f) }, all ? 22 : 10); } if (!all) continue; k.paint = Steel; foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 }) k.Cyl(new Vector3(x * 0.53f, 0.14f, c + z * 0.53f), new Vector3(x * 0.53f, 0.23f, c + z * 0.53f), 0.035f, -1, 6); }
            // a ladder up the back leg, and pipes with cables on the front one
            k.paint = Steel; foreach (int s in new[] { -1, 1 }) Small(new Vector3(s * 0.2f, 2.95f, 5.72f), new Vector3(0.04f, 2.6f, 0.05f)); for (int i = 0; i < 8; i++) Small(new Vector3(0, 1.9f + i * 0.31f, 5.72f), new Vector3(0.4f, 0.03f, 0.03f)); k.paint = Dark; foreach (float x in new[] { -0.12f, 0.02f, 0.14f }) k.Cyl(new Vector3(x, 1.76f, -0.40f), new Vector3(x, 4.3f, -0.47f), 0.022f, -1, 6);
            // the loading line on the mat: a green line to wait, a red line to stop, and four pairs of skis that show your place
            float L = 5.6f; k.paint = MeshKit.C(0.02f, 0.55f, 0.18f, 0.3f); Small(new Vector3(2.7f, 0.04f, L - 1.25f), new Vector3(2.35f, 0.016f, 0.10f)); k.paint = MeshKit.C(0.80f, 0.03f, 0.03f, 0.3f); Small(new Vector3(2.7f, 0.04f, L + 1.35f), new Vector3(2.35f, 0.016f, 0.10f)); k.paint = white; for (int i = 0; i < 4; i++) foreach (int s in new[] { -1, 1 }) Small(new Vector3(2.7f - 0.825f + i * 0.55f + s * 0.075f, 0.04f, L - 0.1f), new Vector3(0.05f, 0.016f, 1.5f));
            // lights and a stop button beside it
            foreach (float x in new[] { 1.25f, 4.15f }) { k.paint = Shell; k.Box(new Vector3(x, 0.55f, L + 1.0f), new Vector3(0.14f, 1.3f, 0.14f), null, 0, 0.05f); k.paint = MeshKit.C(0.05f, 1.2f, 0.25f, 0.9f); k.Blob(new Vector3(x, 1.20f, L + 1.0f), new Vector3(0.06f, 0.07f, 0.06f), 0, 8, 0); k.paint = MeshKit.C(0.9f, 0.65f, 0.02f, 0.5f); Small(new Vector3(x, 0.90f, L + 0.92f), new Vector3(0.11f, 0.15f, 0.03f)); k.paint = MeshKit.C(0.85f, 0.03f, 0.02f, 0.8f); k.Cyl(new Vector3(x, 0.90f, L + 0.91f), new Vector3(x, 0.90f, L + 0.87f), 0.036f, -1, 10); }
            // queue ropes between the gate and the mat
            foreach (float x in new[] { -3.3f, 3.9f + 0.6f }) for (int i = 0; i < 4; i++) { float z = -5.6f + i * 1.7f; k.paint = Steel; k.Cyl(new Vector3(x, -0.3f, z), new Vector3(x, 0.98f, z), 0.024f, -1, all ? 8 : 5); k.paint = a; k.Blob(new Vector3(x, 0.98f, z), new Vector3(0.045f, 0.05f, 0.045f), 0, all ? 8 : 5, -0.9f); if (i == 3) continue; var rope = new List<Vector3>(); int n = all ? 8 : 4; for (int j = 0; j <= n; j++) { float f = j / (float)n; rope.Add(new Vector3(x, 0.90f - 0.72f * f * (1 - f), z + f * 1.7f)); } k.Pipe(rope, 0.016f, all ? 7 : 4); }
            // the operator's cabin: a door, its handle, a roof light, an aerial, a step; and the shovel and broom that always stand there
            { var b = new Vector3(-5.45f, 0, 1.0f); k.paint = white; k.Box(b + new Vector3(0, 1.10f, 1.10f), new Vector3(0.80f, 2.0f, 0.07f), null, 0, 0.03f); k.paint = MeshKit.C(0.02f, 0.03f, 0.042f, 0.95f); Small(b + new Vector3(0, 1.60f, 1.145f), new Vector3(0.58f, 0.72f, 0.012f)); k.paint = Steel; Small(b + new Vector3(0.31f, 1.05f, 1.165f), new Vector3(0.03f, 0.16f, 0.05f)); k.paint = MeshKit.C(0.40f, 0.40f, 0.40f, 0.1f); k.Box(b + new Vector3(0, 0.05f, 1.45f), new Vector3(1.1f, 0.22f, 0.6f), null, 0, 0.05f);
              k.paint = MeshKit.C(1.3f, 0.55f, 0.03f, 0.9f); k.Cyl(b + new Vector3(0.45f, 2.80f, 0.35f), b + new Vector3(0.45f, 2.98f, 0.35f), 0.07f, -1, 10); k.paint = Dark; k.Cyl(b + new Vector3(-0.4f, 2.7f, -0.3f), b + new Vector3(-0.4f, 4.1f, -0.3f), 0.012f, 0.005f, 5); k.paint = MeshKit.C(0.45f, 0.27f, 0.12f, 0.2f); k.Cyl(b + new Vector3(0.75f, 0.1f, 1.25f), b + new Vector3(0.70f, 1.45f, 0.98f), 0.017f, -1, 7); k.Cyl(b + new Vector3(-0.78f, 0.1f, 1.2f), b + new Vector3(-0.72f, 1.5f, 0.95f), 0.015f, -1, 7); k.paint = a; k.Box(b + new Vector3(0.76f, 0.20f, 1.30f), new Vector3(0.36f, 0.42f, 0.03f), E(12, 0, 0), 0, 0.012f); k.paint = MeshKit.C(0.65f, 0.45f, 0.12f, 0.1f); k.Box(b + new Vector3(-0.78f, 0.12f, 1.22f), new Vector3(0.34f, 0.18f, 0.09f), null, 0, 0.03f); }
            // on the roof: two hatches, rails, a camera; icicles hang from the edge
            k.paint = white; foreach (float z in new[] { 0.4f, 3.2f }) k.Box(new Vector3(0.9f, Y + 0.90f, z), new Vector3(0.9f, 0.16f, 0.9f), null, 0, 0.06f); k.paint = Steel; foreach (int s in new[] { -1, 1 }) { k.Cyl(new Vector3(s * 2.1f, Y + 1.15f, -1.6f), new Vector3(s * 2.1f, Y + 1.15f, 5.0f), 0.02f, -1, all ? 7 : 4); for (int i = 0; i < 4; i++) k.Cyl(new Vector3(s * 2.1f, Y + 0.6f, -1.6f + i * 2.2f), new Vector3(s * 2.1f, Y + 1.15f, -1.6f + i * 2.2f), 0.018f, -1, all ? 7 : 4); }
            if (all) { k.paint = MeshKit.C(0.70f, 0.80f, 0.90f, 0.95f); var r = new System.Random(colour * 7 + 1); for (int i = 0; i < 34; i++) { int s = i % 2 == 0 ? -1 : 1; float z = -2.6f + i / 2 * 0.52f, len = 0.10f + 0.34f * (float)r.NextDouble(); k.Cyl(new Vector3(s * 3.12f, 4.42f, z), new Vector3(s * 3.12f, 4.42f - len, z), 0.022f, 0.002f, 6, false); } }
            k.hard = was;
        }

        /// <summary>The way into a lift: a round arch with a clean white sign, and small gates. You come from -z.</summary>
        public static MeshKit Gate(int colour, bool near)
        {
            var k = new MeshKit { paint = Accent(colour), hard = !near }; if (!near) { k.Pipe(MeshKit.Bend(new[] { new Vector3(-2.75f, -0.6f, 0), new Vector3(-2.75f, 4.22f, 0), new Vector3(2.75f, 4.22f, 0), new Vector3(2.75f, -0.6f, 0) }, 1.0f, 3), 0.1f, 5); k.Cyl(new Vector3(-1.62f, 3.28f, -0.075f), new Vector3(-1.62f, 3.28f, -0.05f), 0.47f, -1, 14); k.paint = MeshKit.C(0.93f, 0.94f, 0.955f, 0.45f); k.Sweep(new[] { new Vector3(0, 3.28f, -0.055f), new Vector3(0, 3.28f, 0.055f) }, _ => new Vector2(2.30f, 0.74f), Vector3.right, 7, 20); return k; } k.Pipe(MeshKit.Bend(new[] { new Vector3(-2.75f, -0.6f, 0), new Vector3(-2.75f, 4.22f, 0), new Vector3(2.75f, 4.22f, 0), new Vector3(2.75f, -0.6f, 0) }, 1.0f, 9), 0.095f, 14);
            Vector2 S(float w, float h) => new(w, h); k.paint = MeshKit.C(0.93f, 0.94f, 0.955f, 0.45f); k.Sweep(new[] { new Vector3(0, 3.28f, -0.055f), new Vector3(0, 3.28f, -0.045f), new Vector3(0, 3.28f, 0.045f), new Vector3(0, 3.28f, 0.055f) }, f => f is < 0.1f or > 0.9f ? S(2.27f, 0.71f) : S(2.30f, 0.74f), Vector3.right, 7, 56);
            k.paint = Accent(colour); k.Cyl(new Vector3(-1.62f, 3.28f, -0.078f), new Vector3(-1.62f, 3.28f, -0.05f), 0.47f, -1, 48);
            for (int i = 0; i < 4; i++) { float x = -1.95f + i * 1.3f; k.paint = Shell; k.Box(new Vector3(x, 0.50f, 1.2f), new Vector3(0.20f, 1.25f, 0.42f), null, 0, 0.095f); k.paint = Accent(colour); k.Box(new Vector3(x, 1.02f, 1.02f), new Vector3(0.12f, 0.12f, 0.08f), null, 0, 0.035f); if (i < 3) { k.paint = Steel; k.Pipe(MeshKit.Bend(new[] { new Vector3(x + 0.1f, 0.86f, 1.2f), new Vector3(x + 0.55f, 0.86f, 1.2f), new Vector3(x + 0.55f, 0.55f, 1.2f), new Vector3(x + 0.1f, 0.55f, 1.2f) }, 0.12f, 4), 0.018f, 8); } }
            // every reader has a little screen, a green light and an arrow; beside the gate stands the board with the news of the lift
            for (int i = 0; i < 4; i++) { float x = -1.95f + i * 1.3f; k.paint = MeshKit.C(0.02f, 0.03f, 0.042f, 0.95f); k.Box(new Vector3(x, 0.86f, 0.985f), new Vector3(0.13f, 0.13f, 0.02f), null, 0, 0.008f); k.paint = MeshKit.C(0.05f, 1.2f, 0.25f, 0.9f); k.Cyl(new Vector3(x, 1.135f, 1.08f), new Vector3(x, 1.155f, 1.08f), 0.028f, -1, 10); k.paint = Steel; k.Cyl(new Vector3(x, -0.12f, 1.2f), new Vector3(x, 0.0f, 1.2f), 0.16f, -1, 14); }
            { float x = 3.75f, z = 3.3f; k.paint = Steel; foreach (int s in new[] { -1, 1 }) k.Cyl(new Vector3(x + s * 0.48f, -0.4f, z), new Vector3(x + s * 0.48f, 2.1f, z), 0.035f, -1, 10); k.paint = MeshKit.C(0.93f, 0.94f, 0.955f, 0.45f); k.Box(new Vector3(x, 1.45f, z - 0.05f), new Vector3(1.16f, 1.30f, 0.05f), null, 0, 0.022f); k.paint = Accent(colour); k.Box(new Vector3(x, 1.98f, z - 0.08f), new Vector3(1.10f, 0.18f, 0.02f), null, 0, 0.008f);
              k.hard = true; for (int i = 0; i < 5; i++) { k.paint = i < 4 ? Accent(i) : MeshKit.C(0.85f, 0.45f, 0.02f, 0.5f); k.Cyl(new Vector3(x - 0.42f, 1.74f - i * 0.19f, z - 0.095f), new Vector3(x - 0.42f, 1.74f - i * 0.19f, z - 0.07f), 0.055f, -1, 12); k.paint = MeshKit.C(0.45f, 0.48f, 0.53f, 0.3f); k.Box(new Vector3(x - 0.02f, 1.74f - i * 0.19f, z - 0.08f), new Vector3(0.52f - 0.07f * (i * 3 % 4), 0.035f, 0.012f)); k.paint = MeshKit.C(0.03f, 0.60f, 0.18f, 0.5f); k.Box(new Vector3(x + 0.43f, 1.74f - i * 0.19f, z - 0.08f), new Vector3(0.10f, 0.07f, 0.012f)); } k.hard = false; k.paint = Snowy; k.Blob(new Vector3(x, 2.09f, z - 0.05f), new Vector3(0.62f, 0.09f, 0.09f), 0, 10, 0); }
            k.paint = Snowy; k.Blob(new Vector3(0, 4.30f, 0), new Vector3(1.9f, 0.09f, 0.11f), 0, 12, 0); return k;
        }

        /// <summary>A mountain hut with log walls, stone foot, windows and thick snow on the roof. Front looks to +z.</summary>
        public static MeshKit Hut(MeshKit wood, MeshKit glow, MeshKit snow, float w, float d, float h)
        {
            var k = new MeshKit { paint = MeshKit.C(0.30f, 0.30f, 0.31f, 0.1f) }; k.Box(new Vector3(0, -0.6f, 0), new Vector3(w + 0.4f, 2, d + 0.4f));
            float r = 0.13f; int logs = Mathf.FloorToInt((h - 0.4f) / (2 * r));
            for (int i = 0; i < logs; i++) { float y = 0.4f + r + i * 2 * r; foreach (int s in new[] { -1, 1 }) { Log(wood, new Vector3(-w / 2 - 0.25f, y, s * d / 2), new Vector3(w / 2 + 0.25f, y, s * d / 2), r); Log(wood, new Vector3(s * w / 2, y + r, -d / 2 - 0.25f), new Vector3(s * w / 2, y + r, d / 2 + 0.25f), r); } }
            float roof = Mathf.Atan2(1.0f, 1.55f) * Mathf.Rad2Deg, half = w / 2 + 0.8f, len = half / Mathf.Cos(roof * Mathf.Deg2Rad), rise = half * Mathf.Tan(roof * Mathf.Deg2Rad);
            foreach (int s in new[] { -1, 1 })
            {
                var q = E(0, 0, -s * roof); var c = new Vector3(s * half / 2, h + rise / 2 - 0.35f, 0);
                c.z = 1; wood.Box(c, new Vector3(len, 0.14f, d + 3.8f), q, 0.6f); Snowbank(snow, c + q * Vector3.up * 0.05f, new Vector3(len + 0.2f, 0.58f, d + 3.98f), q);
            }
            { var b = new MeshKit { paint = new Color(1, 0, 0, 0), plain = new Vector2(40, 0) }; { float y = h + rise - 0.12f; b.Cyl(new Vector3(0, y, -d / 2 - 0.80f), new Vector3(0, y, d / 2 + 2.80f), 0.34f, -1, 14, false); foreach (float z in new[] { -d / 2 - 0.80f, d / 2 + 2.80f }) b.Blob(new Vector3(0, y, z), new Vector3(0.34f, 0.34f, 0.22f), 0, 14, -0.95f); } snow.Add(b, Matrix4x4.identity); }
            foreach (int s in new[] { -1, 1 }) for (float y = 0; y < rise - 0.3f; y += 0.2f) wood.Box(new Vector3(0, h + y, s * (d / 2)), new Vector3(Mathf.Max(0.2f, (w + 0.4f) * (1 - (y + 0.1f) / rise)), 0.21f, 0.12f), null, 0.6f);
            wood.Box(new Vector3(0, 1.35f, d / 2 + 0.13f), new Vector3(1.1f, 2.1f, 0.12f), null, 1);
            // the porch: a deck, posts, a railing, warm lights along the roof
            { float f = d / 2 + 2.2f, eave = h - 0.10f; var was = wood.paint; for (float x = -w / 2; x < w / 2 - 0.1f; x += w / 6) wood.Box(new Vector3(x + w / 12, 0.22f, d / 2 + 1.25f), new Vector3(w / 6 - 0.01f, 0.14f, 2.2f), null, 0.6f); wood.Box(new Vector3(0, 0.05f, f + 0.35f), new Vector3(2.0f, 0.12f, 0.45f), null, 0.8f);
              foreach (float x in new[] { -w / 2, -1.25f, 1.25f, w / 2 }) { float top = eave + (half - Mathf.Abs(x)) / half * rise - 0.35f; Log(wood, new Vector3(x, -0.6f, f), new Vector3(x, Mathf.Abs(x) < 2 ? eave + 0.1f : top, f), 0.12f); } Log(wood, new Vector3(-w / 2 - 0.4f, eave, f), new Vector3(w / 2 + 0.4f, eave, f), 0.14f); Log(wood, new Vector3(0, eave, f), new Vector3(0, eave + rise - 0.35f, f), 0.11f);
              foreach (int s in new[] { -1, 1 }) { foreach (float y in new[] { 0.62f, 1.12f }) Log(wood, new Vector3(s * 1.25f, y, f), new Vector3(s * w / 2, y, f), 0.045f); for (float x = 1.65f; x < w / 2 - 0.2f; x += 0.42f) wood.Box(new Vector3(s * x, 0.85f, f), new Vector3(0.06f, 0.52f, 0.04f), null, 1); wood.Box(new Vector3(s * w * 0.36f, 0.66f, d / 2 + 0.75f), new Vector3(1.5f, 0.07f, 0.42f), null, 0.8f); foreach (int e in new[] { -1, 1 }) wood.Box(new Vector3(s * w * 0.36f + e * 0.6f, 0.46f, d / 2 + 0.75f), new Vector3(0.08f, 0.36f, 0.36f), null, 1); }
              glow.paint = MeshKit.C(2.2f, 1.5f, 0.7f, 0.5f); foreach (int s in new[] { -1, 1 }) for (int i = 0; i <= 9; i++) { float a = i / 9.5f; glow.Blob(new Vector3(s * half * (1 - a), h - 0.52f + rise * a, d / 2 + 2.93f), Vector3.one * 0.055f, 0, 6, -0.9f); } glow.Cyl(new Vector3(0.85f, 1.95f, d / 2 + 0.28f), new Vector3(0.85f, 2.2f, d / 2 + 0.28f), 0.07f, 0.09f, 8);
              k.paint = MeshKit.C(0.70f, 0.82f, 0.92f, 1); var ice = new System.Random((int)(w * 10)); foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 16; i++) { float z = -d / 2 - 0.7f + (float)ice.NextDouble() * (d + 3.4f), l = 0.08f + 0.4f * (float)ice.NextDouble() * (float)ice.NextDouble(); k.Cyl(new Vector3(s * (half + 0.04f), h - 0.36f, z), new Vector3(s * (half + 0.04f), h - 0.36f - l, z), 0.018f, 0.002f, 5, false); }
              wood.paint = MeshKit.C(0.16f, 0.12f, 0.09f, 0.2f); wood.Box(new Vector3(0, eave + 0.52f, f + 0.17f), new Vector3(2.9f, 0.62f, 0.07f), null, 0.6f); wood.paint = was; }
            foreach (float x in new[] { -w * 0.31f, w * 0.31f }) { glow.paint = MeshKit.C(1.9f, 1.15f, 0.45f, 0.5f); glow.Box(new Vector3(x, 1.75f, d / 2 + 0.13f), new Vector3(1.05f, 0.95f, 0.06f)); foreach (var (o, z) in new[] { (new Vector3(0, 0.52f, 0), new Vector3(1.25f, 0.1f, 0.14f)), (new Vector3(0, -0.52f, 0), new Vector3(1.25f, 0.1f, 0.2f)), (new Vector3(-0.57f, 0, 0), new Vector3(0.1f, 1.1f, 0.14f)), (new Vector3(0.57f, 0, 0), new Vector3(0.1f, 1.1f, 0.14f)), (Vector3.zero, new Vector3(0.05f, 1, 0.1f)), (Vector3.zero, new Vector3(1.1f, 0.05f, 0.1f)) }) wood.Box(new Vector3(x, 1.75f, d / 2 + 0.15f) + o, z, null, 1); k.paint = Snowy; k.Blob(new Vector3(x, 1.28f, d / 2 + 0.22f), new Vector3(0.6f, 0.07f, 0.1f), 0, 10, 0); }
            k.paint = MeshKit.C(0.32f, 0.30f, 0.29f, 0.1f); k.Box(new Vector3(w * 0.25f, h + rise * 0.8f, -d * 0.2f), new Vector3(0.7f, 1.9f, 0.7f)); k.paint = Snowy; k.Blob(new Vector3(w * 0.25f, h + rise * 0.8f + 0.95f, -d * 0.2f), new Vector3(0.42f, 0.16f, 0.42f), 0, 10, 0);
            return k;
        }

        /// <summary>The ski jump: a long white ramp on a steel frame, with a room for the jumpers on top. The ground is measured from its own foot.</summary>
        public static MeshKit JumpTower(MeshKit glow, System.Func<float, float, float> ground, float length)
        {
            var k = new MeshKit(); const int N = 18; const float half = 2.6f; float end = ground(0, length) + 3.2f, top = Mathf.Max(ground(0, 0) + 30, end + 34); Vector3 P(int i) { float f = i / (float)N; return new Vector3(0, Mathf.Lerp(end, top, Mathf.Pow(1 - f, 1.75f)), f * length); }
            Color blue = MeshKit.C(0.02f, 0.16f, 0.55f, 0.5f), red = MeshKit.C(0.70f, 0.05f, 0.04f, 0.5f); k.hard = true;
            for (int i = 0; i < N; i++)
            {
                Vector3 a = P(i), b = P(i + 1), r = Vector3.right * half, u = Vector3.up; k.paint = Snowy; k.Quad(a - r, b - r, b + r, a + r); k.paint = Frame; k.Quad(a + r - u * 0.6f, b + r - u * 0.6f, b - r - u * 0.6f, a - r - u * 0.6f);
                k.paint = i % 4 == 0 ? Shell : blue; foreach (int s in new[] { -1, 1 }) { Vector3 q = r * s, lo = -u * 0.6f, hi = u * 0.9f; k.Quad(a + q + lo, a + q + hi, b + q + hi, b + q + lo); k.Quad(b + q + lo, b + q + hi, a + q + hi, a + q + lo); }
                k.paint = MeshKit.C(0.15f, 0.35f, 0.85f, 0.3f); foreach (int s in new[] { -1, 1 }) { Vector3 q = Vector3.right * (s * 0.35f) + u * 0.03f, e = Vector3.right * 0.09f; k.Quad(a + q - e, b + q - e, b + q + e, a + q + e); }
                if (i % 3 != 0) continue; k.paint = Steel; float g = ground(0, a.z) - 1; var foot = new Vector3(0, g, a.z); foreach (int s in new[] { -1, 1 }) { var side = Vector3.right * (s * (half - 0.2f)); k.Cyl(foot + side * 1.35f, a + side - u * 0.6f, 0.24f, 0.18f, 8, false); }
                int floors = Mathf.Max(1, Mathf.RoundToInt((a.y - g) / 6)); for (int j = 0; j < floors; j++) { Vector3 At(int s, float f) => Vector3.Lerp(foot + Vector3.right * (s * (half - 0.2f) * 1.35f), a + Vector3.right * (s * (half - 0.2f)) - u * 0.6f, f); float f0 = j / (float)floors, f1 = (j + 1f) / floors; k.Cyl(At(-1, f0), At(1, f1), 0.08f, -1, 5, false); k.Cyl(At(1, f0), At(-1, f1), 0.08f, -1, 5, false); k.Cyl(At(-1, f1), At(1, f1), 0.08f, -1, 5, false); }
            }
            k.hard = false; var t = P(0); k.paint = Shell; k.Box(t + new Vector3(0, -0.8f, -3.6f), new Vector3(8, 0.7f, 7.4f)); k.Box(t + new Vector3(0, 4.0f, -3.8f), new Vector3(8.6f, 0.6f, 8.0f)); k.paint = Frame; foreach (int s in new[] { -1, 1 }) foreach (int e in new[] { -1, 1 }) k.Cyl(t + new Vector3(s * 3.6f, -0.6f, -3.6f + e * 3.2f), t + new Vector3(s * 3.6f, 3.8f, -3.6f + e * 3.2f), 0.14f, -1, 8);
            glow.paint = MeshKit.C(0.9f, 0.75f, 0.5f, 0.8f); glow.Box(t + new Vector3(0, 1.6f, -5.0f), new Vector3(7.0f, 3.6f, 4.2f)); k.paint = red; k.Box(t + new Vector3(0, 5.0f, -0.4f), new Vector3(6.4f, 1.3f, 0.2f)); k.paint = Snowy; k.Blob(t + new Vector3(0, 4.25f, -3.8f), new Vector3(4.3f, 0.55f, 4.0f), 0.02f, 18, 0);
            k.paint = Steel; { float g = ground(0, -5) - 1; foreach (int s in new[] { -1, 1 }) k.Cyl(new Vector3(s * 3.2f, g, -6.2f), t + new Vector3(s * 3.2f, -1, -6.2f), 0.26f, -1, 8, false); k.paint = Shell; k.Box(new Vector3(0, (g + t.y) / 2, -5.6f), new Vector3(2.4f, t.y - g, 2.4f)); }
            return k;
        }

        /// <summary>The red rescue helicopter on its pad.</summary>
        public static MeshKit Helicopter()
        {
            var k = new MeshKit { paint = MeshKit.C(0.24f, 0.25f, 0.27f, 0.2f) }; k.Cyl(new Vector3(0, -1.5f, 0), new Vector3(0, 0.22f, 0), 5.6f, -1, 32); k.hard = true; k.paint = MeshKit.C(0.92f, 0.70f, 0.05f, 0.2f); for (int i = 0; i < 32; i++) k.Box(E(0, i * 11.25f, 0) * new Vector3(0, 0.23f, 5.1f), new Vector3(0.8f, 0.03f, 0.22f), E(0, i * 11.25f, 0)); k.paint = Shell; foreach (int s in new[] { -1, 1 }) k.Box(new Vector3(s * 0.9f, 0.235f, 3.4f), new Vector3(0.32f, 0.03f, 1.9f)); k.Box(new Vector3(0, 0.235f, 3.4f), new Vector3(1.6f, 0.03f, 0.32f)); k.hard = false;
            Color red = MeshKit.C(0.72f, 0.03f, 0.03f, 0.75f); k.paint = red; k.Sweep(new[] { new Vector3(0, 1.35f, 2.35f), new Vector3(0, 1.42f, 2.05f), new Vector3(0, 1.62f, 1.2f), new Vector3(0, 1.75f, 0), new Vector3(0, 1.85f, -1.2f), new Vector3(0, 2.02f, -2.1f) }, f => new Vector2(0.12f + 0.78f * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Clamp(f * 0.86f + 0.08f, 0, 1)), 0.6f), 0.10f + 0.80f * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Clamp(f * 0.86f + 0.08f, 0, 1)), 0.7f)), Vector3.right, 2.5f, 20);
            k.Sweep(new[] { new Vector3(0, 2.05f, -1.6f), new Vector3(0, 2.15f, -3.2f), new Vector3(0, 2.28f, -5.6f) }, f => new Vector2(Mathf.Lerp(0.36f, 0.12f, f), Mathf.Lerp(0.40f, 0.14f, f)), Vector3.right, 2.2f, 12); k.paint = Shell; k.Box(new Vector3(0, 2.8f, -5.6f), new Vector3(0.09f, 1.5f, 0.7f), E(-22, 0, 0)); k.Box(new Vector3(0, 2.25f, -4.9f), new Vector3(1.9f, 0.06f, 0.42f)); foreach (int s in new[] { -1, 1 }) k.Box(new Vector3(s * 0.90f, 1.45f, -0.3f), new Vector3(0.04f, 0.22f, 2.5f));
            k.paint = MeshKit.C(0.02f, 0.035f, 0.05f, 0.97f); k.Blob(new Vector3(0, 1.72f, 1.25f), new Vector3(0.80f, 0.78f, 1.02f), 0, 18, -0.1f); foreach (int s in new[] { -1, 1 }) k.Box(new Vector3(s * 0.86f, 1.95f, -0.25f), new Vector3(0.10f, 0.52f, 1.1f));
            k.paint = Frame; k.Cyl(new Vector3(0, 2.5f, -0.2f), new Vector3(0, 3.15f, -0.2f), 0.10f, -1, 10); k.Blob(new Vector3(0, 2.45f, -0.4f), new Vector3(0.45f, 0.35f, 0.9f), 0, 14, 0); k.Cyl(new Vector3(0, 3.1f, -0.2f), new Vector3(0, 3.22f, -0.2f), 0.24f, -1, 12); for (int i = 0; i < 4; i++) k.Box(new Vector3(0, 3.16f, -0.2f) + E(0, 28 + i * 90, 2) * new Vector3(0, 0, 2.6f), new Vector3(0.26f, 0.03f, 5.0f), E(1.5f, 28 + i * 90, 0)); for (int i = 0; i < 2; i++) k.Box(new Vector3(0.12f, 2.9f, -5.8f), new Vector3(0.03f, 1.3f, 0.10f), E(30 + i * 90, 0, 0));
            k.paint = Steel; foreach (int s in new[] { -1, 1 }) { k.Pipe(MeshKit.Bend(new[] { new Vector3(s * 0.95f, 0.32f, -1.4f), new Vector3(s * 0.95f, 0.32f, 1.7f), new Vector3(s * 0.95f, 0.58f, 2.05f) }, 0.2f, 3), 0.05f, 8); foreach (float z in new[] { -0.8f, 1.0f }) k.Cyl(new Vector3(s * 0.45f, 1.1f, z), new Vector3(s * 0.95f, 0.33f, z), 0.04f, -1, 7); } return k;
        }

        static void Snowbank(MeshKit s, Vector3 at, Vector3 size, Quaternion q)
        {
            // Snow lying on a roof: thick, with a round, uneven edge.
            const int A = 16, B = 14; int f = s.v.Count; var m = Matrix4x4.TRS(at, q, Vector3.one);
            Vector3 P(int i, int j) { float x = i * 2f / A - 1, z = j * 2f / B - 1, e = Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)); float edge = 1 - Mathf.Pow(e, 9), bump = 0.12f * Mathf.Sin(x * 5 + at.x * 3) * Mathf.Sin(z * 4 + at.z); return new Vector3(x * size.x * 0.5f * (1 + 0.012f * Mathf.Sin(z * 13)), e >= 0.999f ? -0.08f : size.y * (0.35f + 0.65f * edge) * (1 + bump), z * size.z * 0.5f * (1 + 0.01f * Mathf.Sin(x * 17))); }
            float X(int i) => Mathf.Sign(i - A / 2f) * Mathf.Pow(Mathf.Abs(i * 2f / A - 1), 0.55f);
            for (int i = 0; i <= A; i++) for (int j = 0; j <= B; j++) { var p = P(i, j); float px = X(i) * size.x * 0.5f, pz = Mathf.Sign(j - B / 2f) * Mathf.Pow(Mathf.Abs(j * 2f / B - 1), 0.55f) * size.z * 0.5f; float ex = Mathf.Abs(i * 2f / A - 1), ez = Mathf.Abs(j * 2f / B - 1); var n = new Vector3(Mathf.Sign(px) * Mathf.Pow(ex, 7), 0.8f, Mathf.Sign(pz) * Mathf.Pow(ez, 7)).normalized; s.v.Add(m.MultiplyPoint3x4(new Vector3(px, p.y, pz))); s.n.Add(q * n); s.c.Add(new Color(1, 0, 0, 0)); s.uv.Add(new Vector2(40, 0)); }
            for (int i = 0; i < A; i++) for (int j = 0; j < B; j++) { int a = f + i * (B + 1) + j, b = a + B + 1; s.t.AddRange(new[] { a, a + 1, b, a + 1, b + 1, b }); }
        }

        /// <summary>The ski lodge at the start: a long log hall, open in front. You step out of it straight onto the snow. x = along the hall, the slope is at +z.</summary>
        public static MeshKit Hall(MeshKit wood, MeshKit glow, MeshKit snow, float w, float back, float front)
        {
            var k = new MeshKit(); float h = 3.0f, r = 0.14f; Color dim = MeshKit.C(0.74f, 0.62f, 0.49f, 0.25f), lit = MeshKit.C(0.92f, 0.78f, 0.62f, 0.3f);
            // floor of planks, a step above the snow
            wood.paint = MeshKit.C(0.62f, 0.52f, 0.42f, 0.3f); for (float x = -w / 2; x < w / 2; x += 1.1f) wood.Box(new Vector3(x + 0.55f, -0.03f, (back - 0.35f) / 2), new Vector3(1.10f, 0.14f, -0.35f - back), null, 0.45f); wood.paint = MeshKit.C(0.12f, 0.10f, 0.08f, 0.1f); wood.Box(new Vector3(0, -0.12f, (back - 0.35f) / 2), new Vector3(w + 0.2f, 0.1f, -0.35f - back), null, 0.4f);
            k.paint = MeshKit.C(0.035f, 0.028f, 0.022f, 0.05f); k.Box(new Vector3(0, h / 2 + 0.1f, back - 0.05f), new Vector3(w, h + 0.5f, 0.05f)); foreach (int s in new[] { -1, 1 }) k.Box(new Vector3(s * (w / 2 + 0.03f), h / 2 + 0.1f, back / 2 + 0.2f), new Vector3(0.05f, h + 0.5f, 0.6f - back)); k.Box(new Vector3(0, h + 0.60f, (front + back) / 2 + 0.05f), new Vector3(w + 1.1f, 0.03f, front - back + 1.1f), E(-Mathf.Atan2(0.72f, front - back) * Mathf.Rad2Deg, 0, 0)); // nothing shines through
            wood.paint = dim; for (float y = r; y < h + 0.2f; y += 2 * r) { Log(wood, new Vector3(-w / 2 - 0.3f, y, back), new Vector3(w / 2 + 0.3f, y, back), r); foreach (int s in new[] { -1, 1 }) Log(wood, new Vector3(s * w / 2, y + r, back - 0.3f), new Vector3(s * w / 2, y + r, 0.6f), r); }
            wood.paint = lit; int posts = Mathf.RoundToInt(w / 5.5f);
            for (int i = 0; i <= posts; i++) { float x = -w / 2 + i * w / posts; Log(wood, new Vector3(x, -0.4f, front - 0.25f), new Vector3(x, h + 0.65f, front - 0.25f), 0.15f); wood.paint = dim; Log(wood, new Vector3(x, h + 0.02f, back - 0.2f), new Vector3(x, h + 0.72f, front + 0.35f), 0.12f); if (i > 0) foreach (int s in new[] { -1, 1 }) { } wood.paint = lit; foreach (int s in new[] { -1, 1 }) if (x + s * 0.9f > -w / 2 && x + s * 0.9f < w / 2) wood.Box(new Vector3(x + s * 0.45f, h + 0.12f, front - 0.25f), new Vector3(1.25f, 0.13f, 0.13f), E(0, 0, s * 45), 1); }
            Log(wood, new Vector3(-w / 2 - 0.5f, h + 0.62f, front - 0.25f), new Vector3(w / 2 + 0.5f, h + 0.62f, front - 0.25f), 0.16f);
            float deep = front + 0.7f - (back - 0.6f), tilt = -Mathf.Atan2(0.72f, front - back) * Mathf.Rad2Deg; var roof = new Vector3(0, h + 0.52f, (front + back) / 2 + 0.05f);
            wood.paint = dim; for (float x = -w / 2 - 0.6f; x < w / 2 + 0.6f; x += 1.0f) wood.Box(roof + new Vector3(x + 0.5f, 0.02f, 0), new Vector3(1.002f, 0.09f, deep), E(tilt, 0, 0), 0.5f);
            for (float x = -w / 2 - 0.6f; x < w / 2 + 0.5f; x += (w + 1.2f) / 4) Snowbank(snow, roof + new Vector3(x + (w + 1.2f) / 8, 0.05f, 0), new Vector3((w + 1.2f) / 4 + 0.12f, 0.52f, deep + 0.12f), E(tilt, 0, 0));
            wood.paint = lit; wood.Box(new Vector3(0, h + 0.62f, front - 0.06f), new Vector3(2.5f, 0.46f, 0.05f), null, 0.7f);
            // icicles
            var rnd = new System.Random(6); k.paint = MeshKit.C(0.70f, 0.82f, 0.92f, 1); for (int i = 0; i < 46; i++) { float x = -w / 2 + (float)rnd.NextDouble() * w, l = 0.08f + 0.34f * (float)rnd.NextDouble() * (float)rnd.NextDouble(); k.Cyl(new Vector3(x, h + 0.86f, front + 0.66f), new Vector3(x, h + 0.86f - l, front + 0.66f), 0.016f, 0.002f, 5, false); }
            // stone fireplace
            float fx = -2.5f, fz = back + 0.55f; var stones = new System.Random(3);
            // round field stones of every size, with dark mortar behind them
            k.paint = MeshKit.C(0.10f, 0.095f, 0.09f, 0.05f); k.Box(new Vector3(fx, 2.05f, fz - 0.05f), new Vector3(2.3f, 2.3f, 0.75f)); foreach (int s in new[] { -1, 1 }) k.Box(new Vector3(fx + s * 0.98f, 0.45f, fz - 0.05f), new Vector3(0.34f, 0.95f, 0.75f));
            for (int row = 0; row < 14; row++) { float x = fx - 1.17f, y = 0.10f + row * 0.225f; while (x < fx + 1.12f) { float sw = 0.22f + 0.20f * (float)stones.NextDouble(), mx = x + sw / 2; x += sw; if (y < 0.93f && Mathf.Abs(mx - fx) < 0.80f) continue; float g = 0.045f + 0.085f * (float)stones.NextDouble() * (0.6f + 0.8f * (float)stones.NextDouble()), warm = 0.94f + 0.12f * (float)stones.NextDouble(); var st = new MeshKit { paint = MeshKit.C(g * warm, g, g / warm, 0.12f) }; st.Blob(Vector3.zero, new Vector3(sw * 0.56f, 0.045f, 0.135f), 0.07f, 9, -0.1f); k.Add(st, Matrix4x4.TRS(new Vector3(mx, y, fz + 0.30f), E(90, 0, 0) * E(0, 6 * (float)stones.NextDouble() - 3, 0), Vector3.one)); } }
            k.paint = MeshKit.C(0.02f, 0.018f, 0.016f, 0.05f); k.Box(new Vector3(fx, 0.45f, fz - 0.25f), new Vector3(1.7f, 0.95f, 0.1f)); k.paint = MeshKit.C(0.2f, 0.19f, 0.18f, 0.1f); k.Box(new Vector3(fx, 0.03f, fz + 0.45f), new Vector3(2.3f, 0.09f, 0.75f)); wood.paint = lit; wood.Box(new Vector3(fx, 1.12f, fz + 0.42f), new Vector3(2.5f, 0.13f, 0.32f), null, 0.6f);
            wood.paint = MeshKit.C(0.25f, 0.18f, 0.14f, 0.1f); foreach (var (z, a, y) in new[] { (0.18f, 8f, 0.13f), (0.0f, -11f, 0.13f), (0.08f, 24f, 0.28f) }) { var q = E(0, a, 0); Log(wood, new Vector3(fx, y, fz + z) - q * Vector3.right * 0.42f, new Vector3(fx, y, fz + z) + q * Vector3.right * 0.42f, 0.075f); } k.paint = MeshKit.C(0.55f, 0.07f, 0.01f, 0.1f); k.Box(new Vector3(fx, 0.09f, fz + 0.08f), new Vector3(0.62f, 0.03f, 0.2f));
            // benches with cushions, helmets and jackets on pegs, lanterns
            for (int i = 0; i < 3; i++)
            {
                float x = 0.9f + i * 3.2f; wood.paint = lit; wood.Box(new Vector3(x, 0.47f, back + 0.45f), new Vector3(2.4f, 0.07f, 0.42f), null, 0.6f); foreach (int s in new[] { -1, 1 }) wood.Box(new Vector3(x + s * 1.0f, 0.22f, back + 0.45f), new Vector3(0.09f, 0.46f, 0.38f), null, 1);
                wood.Box(new Vector3(x, 1.72f, back + 0.18f), new Vector3(2.4f, 0.14f, 0.04f), null, 1);
                for (int j = 0; j < 4; j++) { float px = x - 0.9f + j * 0.6f; k.paint = Steel; k.Cyl(new Vector3(px, 1.72f, back + 0.18f), new Vector3(px, 1.75f, back + 0.33f), 0.012f, -1, 7); var paint = new[] { new Color(0.65f, 0.06f, 0.05f), new Color(0.85f, 0.86f, 0.88f), new Color(0.05f, 0.18f, 0.38f), new Color(0.72f, 0.45f, 0.04f), new Color(0.05f, 0.05f, 0.06f) }[(i * 3 + j * 2) % 5]; if ((i + j) % 3 != 2) k.Add(Helmet(paint, new Vector3(0.115f, 0.135f, 0.135f)), Matrix4x4.TRS(new Vector3(px, 1.66f, back + 0.36f), E(18, 0, 0), Vector3.one)); }
            }
            for (int i = 0; i < posts; i++) { float x = -w / 2 + (i + 0.5f) * w / posts, y = h - 0.15f, z = 0.2f; k.paint = MeshKit.C(0.05f, 0.045f, 0.04f, 0.5f); k.Cyl(new Vector3(x, y + 0.72f, z), new Vector3(x, y + 0.2f, z), 0.008f, -1, 5); k.Cyl(new Vector3(x, y + 0.2f, z), new Vector3(x, y + 0.13f, z), 0.05f, 0.12f, 8); k.Cyl(new Vector3(x, y - 0.16f, z), new Vector3(x, y - 0.12f, z), 0.1f, -1, 8); glow.paint = MeshKit.C(1, 0.74f, 0.38f, 0.4f); glow.Cyl(new Vector3(x, y - 0.12f, z), new Vector3(x, y + 0.13f, z), 0.075f, -1, 8); }
            // snow swept up against the walls
            foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 4; i++) { int f = snow.v.Count; var b = new MeshKit { paint = new Color(1, 0, 0, 0) }; b.Blob(new Vector3(s * (w / 2 + 0.45f), -0.1f, back + 0.8f + i * 1.7f), new Vector3(1.1f, 0.65f - i * 0.1f, 1.5f), 0.03f, 14, 0); snow.Add(b, Matrix4x4.identity); for (int j = f; j < snow.v.Count; j++) snow.uv[j] = new Vector2(40, 0); }
            return k;
        }

        static void Log(MeshKit k, Vector3 a, Vector3 b, float r)
        {
            int s = k.v.Count; k.Cyl(a, b, r, -1, 9); float len = Vector3.Distance(a, b);
            for (int i = s; i < k.v.Count; i++) { int j = i - s; k.uv[i] = new Vector2(j % 10 / 9f * 0.45f + a.y * 0.37f, j < 10 ? 0 : len * 0.5f); }
        }

        /// <summary>A race gate: two poles and a cloth. Stands across the run.</summary>
        /// <summary>The pole at the edge of the run, in the colour of the track. The right side has an orange top.</summary>
        public static MeshKit EdgePole(Color c) { var k = new MeshKit { paint = MeshKit.Shiny(c, 0.45f) }; k.Cyl(new Vector3(0, -0.5f, 0), new Vector3(0, 1.15f, 0), 0.030f, -1, 8); k.Cyl(new Vector3(0, 1.22f, -0.035f), new Vector3(0, 1.22f, -0.020f), 0.17f, -1, 18); k.Cyl(new Vector3(0, 1.22f, 0.035f), new Vector3(0, 1.22f, 0.020f), 0.17f, -1, 18); k.paint = MeshKit.C(0.95f, 0.33f, 0.02f, 0.4f); return k.Cyl(new Vector3(0, 1.38f, 0), new Vector3(0, 1.62f, 0), 0.031f, -1, 8); }

        /// <summary>A real snow cannon: a big fan on a post that makes snow at night.</summary>
        public static MeshKit SnowGun()
        {
            var k = new MeshKit { paint = Steel }; k.Cyl(new Vector3(0, -0.5f, 0), new Vector3(0, 2.3f, 0), 0.11f, 0.09f, 12); k.Box(new Vector3(0, 2.35f, 0), new Vector3(0.5f, 0.12f, 0.4f)); foreach (float x in new[] { -0.52f, 0.52f }) k.Box(new Vector3(x, 2.72f, 0), new Vector3(0.05f, 0.85f, 0.14f));
            var tip = Quaternion.Euler(-28, 0, 0); var at = new Vector3(0, 2.95f, 0); Vector3 P(float z) => at + tip * new Vector3(0, 0, z); (Vector3, Vector3, Vector3) R(float z, float r) => (P(z), Vector3.left * r, tip * Vector3.up * r);
            k.paint = MeshKit.C(0.86f, 0.62f, 0.02f, 0.55f); k.Loft(new[] { R(-0.62f, 0.50f), R(-0.55f, 0.53f), R(-0.2f, 0.47f), R(0.45f, 0.43f), R(0.60f, 0.45f) }, 26, false); k.paint = Dark; k.Loft(new[] { R(0.60f, 0.45f), R(0.61f, 0.40f), R(0.15f, 0.36f) }, 26, false); k.Cyl(P(0.44f), P(0.50f), 0.425f, -1, 26); k.Cyl(P(-0.60f), P(-0.5f), 0.47f, -1, 26);
            k.paint = Steel; k.Loft(new[] { R(0.60f, 0.47f), R(0.62f, 0.49f), R(0.70f, 0.49f), R(0.72f, 0.46f) }, 26, false); for (int i = 0; i < 18; i++) { float a = i * Mathf.PI / 9; k.Box(at + tip * new Vector3(Mathf.Cos(a) * 0.475f, Mathf.Sin(a) * 0.475f, 0.74f), Vector3.one * 0.04f, tip); } for (int i = 0; i < 6; i++) k.Box(P(0.53f), new Vector3(0.80f, 0.05f, 0.03f), tip * Quaternion.Euler(0, 0, i * 30));
            k.paint = MeshKit.C(0.03f, 0.10f, 0.45f, 0.3f); k.Cyl(new Vector3(0, 0, 0), new Vector3(0, 1.6f, 0), 0.30f, -1, 16); k.paint = MeshKit.C(0.92f, 0.92f, 0.94f, 0.3f); k.Cyl(new Vector3(0, 1.05f, 0), new Vector3(0, 1.25f, 0), 0.306f, -1, 16, false); k.paint = Dark; k.Box(new Vector3(0.42f, 1.2f, -0.05f), new Vector3(0.24f, 0.6f, 0.36f)); k.paint = Snowy; k.Blob(P(0) + Vector3.up * 0.46f, new Vector3(0.24f, 0.06f, 0.42f), 0.1f, 12, 0); return k;
        }

        /// <summary>The big machine that makes the run flat every night.</summary>
        public static MeshKit Groomer(MeshKit glow)
        {
            var k = new MeshKit { paint = Rubber };
            foreach (float x in new[] { -1.55f, 1.55f })
            {
                var rings = new List<(Vector3, Vector3, Vector3)>(); // the tracks: a long belt around wheels
                k.paint = Rubber; k.Box(new Vector3(x, 0.50f, 0), new Vector3(1.0f, 0.86f, 3.6f)); foreach (float z in new[] { -1.8f, 1.8f }) k.Cyl(new Vector3(x - 0.5f, 0.50f, z), new Vector3(x + 0.5f, 0.50f, z), 0.43f, -1, 18);
                k.paint = Steel; for (int i = 0; i < 15; i++) { float z = -2.0f + i * 0.285f; k.Box(new Vector3(x, 0.945f, z), new Vector3(1.06f, 0.05f, 0.05f)); } for (int i = 0; i < 5; i++) foreach (float s in new[] { -0.51f, 0.51f }) { k.paint = Dark; k.Cyl(new Vector3(x + s, 0.45f, -1.6f + i * 0.8f), new Vector3(x + s * 1.06f, 0.45f, -1.6f + i * 0.8f), 0.33f, -1, 16); k.paint = Steel; k.Cyl(new Vector3(x + s, 0.45f, -1.6f + i * 0.8f), new Vector3(x + s * 1.10f, 0.45f, -1.6f + i * 0.8f), 0.12f, -1, 10); }
            }
            (Vector3, Vector3, Vector3) R(float z, float y, float w, float h) => (new Vector3(0, y, z), Vector3.right * w, Vector3.up * h);
            k.paint = MeshKit.C(0.62f, 0.025f, 0.02f, 0.75f); k.Box(new Vector3(0, 1.10f, -0.2f), new Vector3(2.3f, 0.55f, 4.2f)); k.Box(new Vector3(0, 1.62f, -1.45f), new Vector3(2.5f, 0.62f, 1.7f)); foreach (float x in new[] { -1.55f, 1.55f }) k.Box(new Vector3(x, 1.06f, 0), new Vector3(1.12f, 0.06f, 4.3f));
            var c = new Vector3(0, 0, 0.85f); k.Box(c + new Vector3(0, 1.62f, 0), new Vector3(2.0f, 0.55f, 1.6f)); k.Box(c + new Vector3(0, 2.72f, -0.08f), new Vector3(2.0f, 0.14f, 1.5f)); k.paint = MeshKit.C(0.015f, 0.025f, 0.035f, 1); k.Box(c + new Vector3(0, 2.27f, -0.02f), new Vector3(1.92f, 0.78f, 1.44f));
            k.paint = Dark; foreach (float x in new[] { -0.97f, 0.97f }) foreach (float z in new[] { -0.74f, 0.71f }) k.Box(c + new Vector3(x, 2.27f, z), new Vector3(0.09f, 0.80f, 0.09f));
            k.paint = MeshKit.C(0.85f, 0.60f, 0.02f, 0.5f); foreach (float x in new[] { -0.8f, 0.8f }) k.Box(new Vector3(x, 0.72f, 2.75f), new Vector3(0.14f, 0.16f, 1.2f)); k.paint = Steel; k.Box(new Vector3(0, 0.62f, 3.35f), new Vector3(4.6f, 0.95f, 0.10f), Quaternion.Euler(-12, 0, 0)); foreach (float s in new[] { -1f, 1f }) k.Box(new Vector3(s * 2.55f, 0.62f, 3.58f), new Vector3(0.75f, 0.95f, 0.10f), Quaternion.Euler(-12, s * -38, 0)); k.paint = Dark; k.Cyl(new Vector3(-2.2f, 0.32f, -3.0f), new Vector3(2.2f, 0.32f, -3.0f), 0.30f, -1, 14); k.Box(new Vector3(0, 0.62f, -3.0f), new Vector3(4.5f, 0.12f, 0.8f)); k.Box(new Vector3(0, 0.75f, -2.4f), new Vector3(0.4f, 0.2f, 0.9f));
            k.paint = Steel; k.Cyl(new Vector3(0.9f, 1.9f, -1.0f), new Vector3(0.9f, 3.0f, -1.0f), 0.08f, -1, 10); k.Cyl(c + new Vector3(-1.1f, 2.35f, 0.75f), c + new Vector3(-1.4f, 2.45f, 0.85f), 0.02f); k.Box(c + new Vector3(-1.42f, 2.35f, 0.86f), new Vector3(0.06f, 0.36f, 0.2f)); k.paint = MeshKit.C(0.95f, 0.35f, 0.02f, 0.7f); k.Cyl(c + new Vector3(0.6f, 2.79f, -0.4f), c + new Vector3(0.6f, 2.97f, -0.4f), 0.08f, 0.06f, 12);
            glow.paint = MeshKit.C(1, 0.93f, 0.8f, 0.2f); for (int i = 0; i < 4; i++) glow.Box(c + new Vector3(-0.72f + i * 0.48f, 2.88f, 0.68f), new Vector3(0.24f, 0.14f, 0.05f)); k.paint = Dark; for (int i = 0; i < 4; i++) k.Box(c + new Vector3(-0.72f + i * 0.48f, 2.88f, 0.62f), new Vector3(0.28f, 0.18f, 0.08f));
            k.paint = Snowy; k.Blob(new Vector3(0, 1.93f, -1.5f), new Vector3(1.15f, 0.07f, 0.75f), 0.1f, 14, 0); k.Blob(c + new Vector3(-0.2f, 2.79f, -0.2f), new Vector3(0.7f, 0.05f, 0.5f), 0.1f, 14, 0); return k;
        }

        /// <summary>A rail or a box in the snow park, already in its place on the mountain.</summary>
        public static MeshKit Rail(RunPlan.Rail r)
        {
            var k = new MeshKit(); int N = r.arch > 0 ? 9 : 1; var side = new Vector3(r.dir.z, 0, -r.dir.x); var steel = MeshKit.C(0.52f, 0.54f, 0.57f, 0.9f); var paint = new[] { MeshKit.C(0.75f, 0.03f, 0.03f, 0.6f), MeshKit.C(0.02f, 0.22f, 0.70f, 0.6f), MeshKit.C(0.85f, 0.55f, 0.01f, 0.6f), MeshKit.C(0.02f, 0.45f, 0.30f, 0.6f) }[r.look % 4];
            List<Vector3> Line(float x, float y) { var l = new List<Vector3>(); for (int i = 0; i <= N; i++) l.Add(r.Top(r.length * i / N) + side * x + Vector3.up * y); return l; }
            if (r.box) { k.paint = MeshKit.C(0.86f, 0.88f, 0.90f, 0.7f); k.Sweep(Line(0, -0.03f), _ => new Vector2(0.22f, 0.03f), side, 6, 16); k.paint = paint; foreach (float s in new[] { -0.225f, 0.225f }) k.Sweep(Line(s, -0.13f), _ => new Vector2(0.022f, 0.10f), side, 5, 12); k.paint = steel; foreach (float s in new[] { -0.225f, 0.225f }) k.Pipe(Line(s, -0.026f), 0.026f, 12); }
            else { k.paint = steel; k.Pipe(Line(0, -0.05f), 0.05f, 16); k.paint = paint; k.Sweep(Line(0, -0.20f), _ => new Vector2(0.018f, 0.09f), side, 4, 10); }
            k.paint = MeshKit.C(0.10f, 0.10f, 0.12f, 0.4f); for (int i = 0; i <= 3; i++) { var t = r.Top(Mathf.Lerp(0.35f, r.length - 0.35f, i / 3f)); float g = Mountain.Height(t.x, t.z) - 0.3f; foreach (float s in r.box ? new[] { -0.18f, 0.18f } : new[] { 0f }) { var x = t + side * s; k.Box(new Vector3(x.x, (g + t.y - 0.15f) / 2, x.z), new Vector3(0.07f, t.y - 0.15f - g, 0.07f)); } }
            return k;
        }

        /// <summary>Two posts and a board.</summary>
        public static MeshKit Board(Color c, float w, float h, float high, MeshKit wood)
        {
            foreach (float x in new[] { -w / 2 + 0.08f, w / 2 - 0.08f }) wood.Cyl(new Vector3(x, -0.6f, 0.07f), new Vector3(x, high + h / 2 + 0.12f, 0.07f), 0.07f, 0.06f, 10); var k = new MeshKit { paint = MeshKit.C(0.88f, 0.89f, 0.91f, 0.45f) }; void Plate(float a, float b, float z) => k.Sweep(new[] { new Vector3(0, high, z - 0.02f), new Vector3(0, high, z + 0.02f) }, _ => new Vector2(a / 2, b / 2), Vector3.right, 7, 48); Plate(w, h, 0); k.paint = MeshKit.Shiny(c, 0.5f); Plate(w - 0.09f, h - 0.09f, -0.012f); k.paint = Snowy; k.Blob(new Vector3(0, high + h / 2, 0.02f), new Vector3(w / 2, 0.06f, 0.08f), 0.1f, 12, 0); return k;
        }

        public static MeshKit Lamp(MeshKit glow)
        {
            var k = new MeshKit { paint = MeshKit.C(0.14f, 0.15f, 0.17f, 0.4f) }; k.Cyl(new Vector3(0, -0.5f, 0), new Vector3(0, 6.4f, 0), 0.09f, 0.06f, 10); k.paint = MeshKit.C(0.90f, 0.24f, 0.015f, 0.25f); k.Cyl(new Vector3(0, -0.2f, 0), new Vector3(0, 1.75f, 0), 0.24f, -1, 14); k.paint = MeshKit.C(0.9f, 0.9f, 0.92f, 0.25f); k.Cyl(new Vector3(0, 1.1f, 0), new Vector3(0, 1.32f, 0), 0.246f, -1, 14, false); k.paint = MeshKit.C(0.14f, 0.15f, 0.17f, 0.4f); k.Tube(new[] { new Vector3(0, 6.3f, 0), new Vector3(0.5f, 6.75f, 0), new Vector3(1.25f, 6.8f, 0) }, 0.045f, 8); k.Box(new Vector3(1.45f, 6.76f, 0), new Vector3(0.7f, 0.12f, 0.3f));
            glow.paint = MeshKit.C(1, 0.86f, 0.62f, 0.2f); glow.Box(new Vector3(1.45f, 6.69f, 0), new Vector3(0.6f, 0.03f, 0.24f)); k.paint = Snowy; k.Blob(new Vector3(1.45f, 6.82f, 0), new Vector3(0.36f, 0.08f, 0.16f), 0, 10, 0); return k;
        }

        /// <summary>The finish: a big soft arch, like at real races.</summary>
        public static MeshKit Arch(float half, bool blue = false)
        {
            var k = new MeshKit(); var rings = new List<(Vector3, Vector3, Vector3)>(); const int N = 28;
            for (int i = 0; i <= N; i++) { float a = Mathf.PI * i / N, c = Mathf.Cos(a), s = Mathf.Max(0, Mathf.Sin(a)); float p = 0.55f; var at = new Vector3(-half * Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), p), 6.2f * Mathf.Pow(s, p) - 0.5f, 0); float a2 = Mathf.PI * Mathf.Min(1, (i + 0.5f) / N), a0 = Mathf.PI * Mathf.Max(0, (i - 0.5f) / N); Vector3 Q(float b) { float cc = Mathf.Cos(b), ss = Mathf.Sin(b); return new Vector3(-half * Mathf.Sign(cc) * Mathf.Pow(Mathf.Abs(cc), p), 6.2f * Mathf.Pow(Mathf.Max(0, ss), p), 0); } var d = (Q(a2) - Q(a0)).normalized; var side = Vector3.Cross(Vector3.forward, d); rings.Add((at, side * 0.75f, Vector3.forward * 0.75f)); }
            for (int i = 0; i < N; i++) { k.paint = i / 4 % 2 == 0 ? blue ? MeshKit.C(0.02f, 0.20f, 0.68f, 0.5f) : MeshKit.C(0.78f, 0.05f, 0.06f, 0.5f) : MeshKit.C(0.93f, 0.94f, 0.96f, 0.5f); k.Loft(new[] { rings[i], rings[i + 1] }, 16, i == 0 || i == N - 1); }
            return k;
        }

        /// <summary>A wooden rack for boards and skis: the back wall and two bars.</summary>
        public static MeshKit Rack(MeshKit wood, float w)
        {
            var k = new MeshKit { paint = Dark }; foreach (float x in new[] { -w / 2, w / 2 }) { wood.Box(new Vector3(x, 0.85f, 0.1f), new Vector3(0.1f, 2.1f, 0.1f), null, 1); wood.Box(new Vector3(x, 0.05f, -0.2f), new Vector3(0.1f, 0.1f, 0.8f), null, 1); }
            for (int i = 0; i < 3; i++) wood.Box(new Vector3(0, 0.45f + i * 0.55f, 0.13f), new Vector3(w, 0.16f, 0.04f), null, 1); wood.Box(new Vector3(0, 0.1f, -0.1f), new Vector3(w, 0.05f, 0.45f), null, 1); k.paint = Snowy; k.Blob(new Vector3(0, 1.9f, 0.1f), new Vector3(w / 2, 0.06f, 0.07f), 0, 10, 0); return k;
        }

        /// <summary>A grey boulder with snow on top. Vertex colours fit the snow shader (green = rock).</summary>
        public static MeshKit Rock(int seed)
        {
            var k = new MeshKit(); const int R = 9, S = 14; var p = new Vector3[(R + 1) * (S + 1)];
            for (int i = 0; i <= R; i++) for (int j = 0; j <= S; j++) { float a = i * Mathf.PI / R, b = j % S * 2 * Mathf.PI / S; var d = new Vector3(Mathf.Sin(a) * Mathf.Cos(b), Mathf.Cos(a), Mathf.Sin(a) * Mathf.Sin(b)); float r = 1 + 0.38f * Mountain.Noise(d.x * 1.6f + seed * 9.3f, d.z * 1.6f + d.y * 2.1f) + 0.16f * Mountain.Noise(d.x * 4 + seed, d.y * 4 + d.z * 4); p[i * (S + 1) + j] = Vector3.Scale(d * r, new Vector3(1, 0.72f, 0.85f)); }
            for (int i = 0; i < R; i++) for (int j = 0; j < S; j++) { int a = i * (S + 1) + j; Tri(k, p[a], p[a + 1], p[a + S + 1]); Tri(k, p[a + 1], p[a + S + 2], p[a + S + 1]); }
            return k;
        }
        static void Tri(MeshKit k, Vector3 a, Vector3 b, Vector3 c) { var n = Vector3.Cross(b - a, c - a); if (n.sqrMagnitude < 1e-9f) return; n.Normalize(); foreach (var p in new[] { a, b, c }) { k.t.Add(k.v.Count); k.v.Add(p); k.n.Add((n + p.normalized * 0.7f).normalized); k.c.Add(new Color(1, n.y > 0.62f && p.y > 0 ? 0 : 1, 0, 0)); k.uv.Add(Vector2.zero); } }

        public static MeshKit Helmet(Color paint, Vector3 half)
        {
            var k = new MeshKit { paint = MeshKit.Shiny(paint, 0.62f) }; const int R = 10, S = 20;
            // A shell that covers the top, the back and the ears, but not the face.
            Vector3 D(int i, int j) { float b = j * 2 * Mathf.PI / S, front = Mathf.Clamp01(Mathf.Sin(b)), a = i / (float)R * Mathf.Lerp(2.05f, 1.18f, Mathf.SmoothStep(0, 1, front * 1.5f)); return new Vector3(Mathf.Sin(a) * Mathf.Cos(b), Mathf.Cos(a), Mathf.Sin(a) * Mathf.Sin(b)); }
            foreach (float s in new[] { 1f, 0.93f }) { int f = k.v.Count; if (s < 1) k.paint = Dark; for (int i = 0; i <= R; i++) for (int j = 0; j <= S; j++) { var d = D(i, j); k.v.Add(Vector3.Scale(d, half) * s); k.n.Add(s == 1 ? d : -d); k.c.Add(i == R ? Dark : k.paint); k.uv.Add(k.plain); } for (int i = 0; i < R; i++) for (int j = 0; j < S; j++) { int a = f + i * (S + 1) + j, b = a + S + 1; k.t.AddRange(s == 1 ? new[] { a, a + 1, b, a + 1, b + 1, b } : new[] { a, b, a + 1, a + 1, b, b + 1 }); } }
            return k;
        }

        public static MeshKit Goggles(Color lens, Vector3 half)
        {
            var k = new MeshKit(); const int S = 16;
            void Band(float from, float to, float y0, float y1, float r, Color c) { int f = k.v.Count; for (int i = 0; i <= S; i++) { float a = Mathf.Lerp(from, to, i / (float)S); var d = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)); for (int j = 0; j < 4; j++) { float y = Mathf.Lerp(y0, y1, j / 3f), bulge = j is 1 or 2 ? 0.012f : 0; k.v.Add(new Vector3(d.x * (half.x * r + bulge), y, d.z * (half.z * r + bulge))); k.n.Add((d + Vector3.up * (j - 1.5f) * 0.3f).normalized); k.c.Add(c); k.uv.Add(k.plain); } } for (int i = 0; i < S; i++) for (int j = 0; j < 3; j++) { int a = f + i * 4 + j; k.t.AddRange(new[] { a, a + 4, a + 1, a + 1, a + 4, a + 5 }); } }
            Band(-1.05f, 1.05f, -0.052f, 0.052f, 1.03f, Dark); Band(-0.95f, 0.95f, -0.04f, 0.041f, 1.08f, MeshKit.Shiny(lens, 1)); Band(1.0f, 2 * Mathf.PI - 1.0f, -0.018f, 0.018f, 1.09f, MeshKit.C(0.08f, 0.08f, 0.09f, 0.2f)); return k;
        }
    }
}
