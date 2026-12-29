using UnityEngine;

namespace SnowVR
{
    /// <summary>
    /// The shape of the mountain, as pure maths: the picture, the riding and the tests all use the same numbers.
    /// The run goes from z = 0 (top) to z = Finish. "u" is how far you are from the middle of the run.
    /// </summary>
    public static class Mountain
    {
        public const float Finish = 1700, LiftTopZ = -14, LiftBottomZ = 1742, VillageX = 106.5f, VillageZ = 1776;
        /// <summary>Which of the six runs of this colour. It has its own lift.</summary>
        public static int Run;
        public static int Lift => Now * Runs.Each + Run;
        public static float LiftX => Runs.X(Lift);
        /// <summary>1 on the flat square with the lodge and all the lifts.</summary>
        public static float Village(float x, float z) => z < Finish - 5 ? 0 : Smooth(Finish - 5, Finish + 25, z) * (1 - Smooth(1810, 1850, z)) * Smooth(38, 52, Mathf.Abs(x)) * (1 - Smooth(195, 235, Mathf.Abs(x)));
        const float From = -400, Step = 2;
        static readonly float[][] drops = new float[Track.All.Length][], slopes = new float[Track.All.Length][]; static float[] drop, slope;
        /// <summary>Which of the four tracks the mountain is shaped as now.</summary>
        public static int Now { get; private set; }
        public static Track Piste => Track.All[Now];
        public static void Use(int track) { Now = track; drop = drops[track]; slope = slopes[track]; }

        static Mountain()
        {
            const int n = 1400;
            for (int k = 0; k < Track.All.Length; k++) { var t = Track.All[k]; drop = drops[k] = new float[n]; slope = slopes[k] = new float[n]; Shape(t, n); }
            Use(0);
        }

        static void Shape(Track t, int n)
        {
            for (int i = 0; i < n; i++)
            {
                float z = From + i * Step;
                float s = t.steep + t.wave * (0.07f * Mathf.Sin(z / 95f) + 0.045f * Mathf.Sin(z / 41f + 2));
                s = Mathf.Lerp(s, Mathf.Min(s, 0.20f), Smooth(Finish - 260, Finish - 110, z)); // a gentle end, even on black
                s *= Smooth(-1, 22, z);
                s = Mathf.Lerp(s, 0.012f, Smooth(Finish - 25, Finish + 45, z));
                slope[i] = s;
                if (i > 0) drop[i] = drop[i - 1] - (slope[i - 1] + s) * 0.5f * Step;
            }
        }

        public static float Smooth(float a, float b, float x) { x = Mathf.Clamp01((x - a) / (b - a)); return x * x * (3 - 2 * x); }

        static float Hash(int x, int y) { unchecked { int h = x * 374761393 + y * 668265263; h = (h ^ (h >> 13)) * 1274126177; return ((h ^ (h >> 16)) & 0xffff) / 65535f; } }

        /// <summary>Smooth random hills between -1 and 1, the same on every headset.</summary>
        public static float Noise(float x, float y)
        {
            int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y);
            float fx = x - ix, fy = y - iy;
            fx = fx * fx * fx * (fx * (fx * 6 - 15) + 10); fy = fy * fy * fy * (fy * (fy * 6 - 15) + 10);
            return Mathf.Lerp(Mathf.Lerp(Hash(ix, iy), Hash(ix + 1, iy), fx), Mathf.Lerp(Hash(ix, iy + 1), Hash(ix + 1, iy + 1), fx), fy) * 2 - 1;
        }

        /// <summary>Height of the middle of the valley on another track.</summary>
        public static float LevelOf(int track, float z) { int was = Now; Use(track); float y = Fall(z); Use(was); return y; }

        static float Fall(float z)
        {
            float f = Mathf.Clamp((z - From) / Step, 0, drop.Length - 1.001f);
            int i = (int)f; f -= i;
            return drop[i] - (slope[i] * f + (slope[i + 1] - slope[i]) * f * f * 0.5f) * Step;
        }

        /// <summary>Middle of the run at this z: it winds left and right down the mountain.</summary>
        public static float Center(float z)
        {
            float k = Smooth(20, 260, z) * (1 - Smooth(Finish - 160, Finish - 20, z) * 0.6f);
            return k * Piste.curve * (42 * Mathf.Sin(z / 190f) + 13 * Mathf.Sin(z / 77f + 1));
        }

        /// <summary>Which way the run goes here, in degrees (0 = straight down).</summary>
        public static float Direction(float z) => Mathf.Atan2(Center(z + 4) - Center(z - 4), 8) * Mathf.Rad2Deg;
        public static float HalfWidth(float z) => Piste.width * (17 + 4.5f * Mathf.Sin(z / 130f)) + 9 * (1 - Smooth(0, 90, z)) + 10 * Smooth(Finish - 80, Finish, z);
        /// <summary>0 on the groomed run, 1 in deep snow.</summary>
        public static float Powder(float x, float z) => Smooth(0, 4, Mathf.Abs(x - Center(z)) - HalfWidth(z)) * (1 - Village(x, z));

        public static float Height(float x, float z)
        {
            float u = x - Center(z), w = HalfWidth(z), a = Mathf.Abs(u) - w, h = Fall(z);
            float where = Mathf.Sin(z / 160f) * 2.2f;
            h += Piste.rollers * 0.45f * Mathf.Sin(z / 11f) * Smooth(40, 90, z) * (1 - Smooth(Finish - 90, Finish - 30, z)) * Mathf.Exp(-where * where); // rollers, in some places
            if (Piste.moguls > 0)
            {
                // Bumps made by many skiers, in some parts of the black run, with a smooth way around them on the left.
                float part = Smooth(0.1f, 0.6f, Mathf.Sin(z / 75f)) * Smooth(60, 120, z) * (1 - Smooth(Finish - 260, Finish - 200, z)) * Smooth(-0.35f * w, 0, u) * (1 - Smooth(w - 2, w, Mathf.Abs(u)));
                if (part > 0) h += Piste.moguls * part * 0.20f * Mathf.Sin(u * 1.15f) * Mathf.Sin(z * 0.80f);
            }
            h += 0.05f * Noise(x / 6f, z / 9f) + 0.24f * Noise(x / 27f + 3, z / 34f) * Smooth(50, 110, z) * (1 - Smooth(Finish - 130, Finish - 60, z)); // wide, soft waves
            float behind = Mathf.Max(0, -z - 45); h += 0.0016f * behind * behind + 0.08f * behind;
            if (a <= 0) return h;
            float rough = Smooth(0, 26, a) * (1 - 0.985f * Village(x, z));
            h += 0.3f * Smooth(0, 1.2f, a) * Mathf.Exp(-(a - 1.4f) * (a - 1.4f) / 1.2f) * (1 - Smooth(Finish - 60, Finish - 20, z)) * Smooth(18, 50, z);
            h += rough * (2.4f * Noise(x / 37f + 7, z / 41f) + 0.75f * Noise(x / 12f, z / 13f + 5) + 0.16f * Noise(x / 3.5f, z / 3.5f));
            float side = u < 0 ? 0.075f * a + 0.0012f * a * a : 0.030f * a + 0.0005f * a * a; // a wide open bowl: higher on the left, a valley on the right
            side *= Mathf.Lerp(0.35f, 1, Smooth(-20, 120, z)) * Mathf.Lerp(1, 0.4f, Smooth(Finish - 100, Finish + 20, z));
            h += Mathf.Min(side, 40 + side * 0.4f) * rough;
            return h;
        }

        public static Vector3 Normal(float x, float z, float e = 0.35f)
            => new Vector3(Height(x - e, z) - Height(x + e, z), 2 * e, Height(x, z - e) - Height(x, z + e)).normalized;

        public static Vector3 On(float u, float z) { float x = Center(z) + u; return new Vector3(x, Height(x, z), z); }
    }
}
