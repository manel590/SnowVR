using System.Collections.Generic;
using UnityEngine;

namespace SnowVR
{
    /// <summary>Modern chairlifts slow down inside the stations, so you can sit down calmly. This turns even time into distance on the rope.</summary>
    public class SlowStations
    {
        const float Step = 0.1f, Slow = 0.28f; readonly float path, bend; readonly float[] when; public readonly float length;
        public SlowStations(float run)
        {
            bend = Mathf.PI * LiftPath.Half; path = 2 * (run + bend); int n = Mathf.CeilToInt(path / Step) + 1; when = new float[n]; float mid1 = -bend / 2, mid2 = run + bend / 2;
            float Pace(float s) { float a = Mathf.Abs(Mathf.Repeat(s - mid1 + path / 2, path) - path / 2), b = Mathf.Abs(Mathf.Repeat(s - mid2 + path / 2, path) - path / 2); return Mathf.Lerp(Slow, 1, Mountain.Smooth(13, 42, Mathf.Min(a, b))); }
            for (int i = 1; i < n; i++) when[i] = when[i - 1] + Step / Pace((i - 0.5f) * Step); length = when[n - 1];
        }
        /// <summary>w: even time, in metres at full speed. Gives the place on the rope.</summary>
        public float Place(float w)
        {
            w = Mathf.Repeat(w, length); int a = 0, b = when.Length - 1; while (b - a > 1) { int m = (a + b) / 2; if (when[m] <= w) a = m; else b = m; }
            return Mathf.Min((a + (w - when[a]) / (when[b] - when[a])) * Step, path - 0.001f);
        }
    }

    /// <summary>One chairlift: where its rope, towers and chairs are. It starts in the village and goes straight up.</summary>
    public class LiftLine
    {
        public const float RopeHigh = 3.75f, Flat = 9, Half = LiftPath.Half;
        public readonly int lift; public readonly float x, length; public readonly SlowStations pace;
        /// <summary>Distance from the bottom and rope height at each support. The first two and last two are inside the stations.</summary>
        public readonly List<Vector2> supports = new(); readonly float[] ground; const float Step = 4;
        static readonly Dictionary<int, SlowStations> paces = new();
        public static SlowStations PaceOf(float length) { int k = Mathf.RoundToInt(length); if (!paces.TryGetValue(k, out var p)) paces[k] = p = new SlowStations(length); return p; }
        /// <summary>The other lifts are shorter: they end at their own slopes.</summary>
        public static float LengthOf(int lift) => lift == Mountain.Lift ? LiftPath.BottomZ - LiftPath.TopZ : 260 + lift * 7 % 5 * 34;

        public LiftLine(int lift)
        {
            this.lift = lift; x = Runs.X(lift); length = LengthOf(lift); pace = PaceOf(length); float L = length; ground = new float[Mathf.CeilToInt(L / Step) + 2];
            for (int i = 0; i < ground.Length; i++) { float z = LiftPath.BottomZ - Mathf.Min(i * Step, L + 3); ground[i] = Mathf.Max(Mountain.Height(x - Half, z), Mathf.Max(Mountain.Height(x, z), Mountain.Height(x + Half, z))); }
            float low = Mountain.Height(x - Half, LiftPath.BottomZ - LiftPath.Load) + RopeHigh, top = Ground(L) + RopeHigh; supports.Add(new(0, low)); supports.Add(new(Flat, low)); int n = Mathf.Max(1, Mathf.RoundToInt((L - 80) / 86)); for (int i = 0; i <= n; i++) { float d = Mathf.Lerp(40, L - 40, i / (float)n); supports.Add(new(d, Ground(d) + 11)); } supports.Add(new(L - Flat, top)); supports.Add(new(L, top));
            // Raise towers until every chair is well above the snow.
            for (int round = 0; round < 60; round++)
            {
                bool ok = true;
                for (int i = 1; i + 2 < supports.Count; i++)
                    for (float a = 0.05f; a < 1; a += 0.05f)
                    {
                        float d = Mathf.Lerp(supports[i].x, supports[i + 1].x, a); if (d < 18 || d > L - 18 || Between(i, a) - LiftPath.Hang - Ground(d) > 2.6f) continue;
                        ok = false; foreach (int j in new[] { i, i + 1 }) if (j > 1 && j < supports.Count - 2) supports[j] += new Vector2(0, 0.4f); break;
                    }
                if (ok) break;
            }
        }

        public float Ground(float d) { float f = Mathf.Clamp(d / Step, 0, ground.Length - 1.001f); int i = (int)f; return Mathf.Lerp(ground[i], ground[i + 1], f - i); }
        float Between(int i, float a) { float wide = supports[i + 1].x - supports[i].x; return Mathf.Lerp(supports[i].y, supports[i + 1].y, a) - 1.1f * 4 * a * (1 - a) * wide * wide / (86f * 86f); } // a long rope hangs lower than a short one
        float Line(float d) { d = Mathf.Clamp(d, 0, length); int i = 0; while (i < supports.Count - 2 && supports[i + 1].x < d) i++; return Between(i, Mathf.Clamp01((d - supports[i].x) / (supports[i + 1].x - supports[i].x))); }
        float[] high;
        /// <summary>The rope bends gently over the wheels of a tower. A sharp corner there would jerk everybody in the chair.</summary>
        public float High(float d)
        {
            if (high == null) { var h = new float[Mathf.CeilToInt(length) + 4]; for (int k = 0; k < h.Length; k++) { float at = k - 1, wide = Mathf.Lerp(5, 15, Mathf.Clamp01((Mathf.Min(at, length - at) - 6) / 24)), sum = 0, all = 0; for (int i = -15; i <= 15; i++) { float w = Mathf.Max(0, 1 - Mathf.Abs(i) / wide); sum += w * Line(k - 1 + i); all += w; } h[k] = sum / all; } high = h; }
            // a smooth curve through the points, so not even the speed up and down ever jumps
            float f = Mathf.Clamp(d, 0, length) + 1; int n = Mathf.Clamp((int)f, 1, high.Length - 3); f -= n; float a = high[n - 1], b = high[n], c = high[n + 1], e = high[n + 2]; return b + 0.5f * f * (c - a + f * (2 * a - 5 * b + 4 * c - e + f * (3 * (b - c) + e - a)));
        }
        public Vector3 Rope(float d, int side) => new(x + side * Half, High(d), LiftPath.BottomZ - d);

        /// <summary>A chair at distance s along the loop: up on the left, around the wheel, down on the right.</summary>
        public Vector3 Chair(float s, out float turn)
        {
            float bend = Mathf.PI * Half; s = Mathf.Repeat(s, 2 * (length + bend)); if (s < length) { turn = 180; return Rope(s, -1); }
            s -= length; if (s < bend) { float a = s / Half; turn = 180 + a * Mathf.Rad2Deg; return new Vector3(x - Mathf.Cos(a) * Half, High(length), LiftPath.BottomZ - length - Mathf.Sin(a) * Half); }
            s -= bend; if (s < length) { turn = 0; return Rope(length - s, 1); }
            float b = (s - length) / Half; turn = b * Mathf.Rad2Deg; return new Vector3(x + Mathf.Cos(b) * Half, High(0), LiftPath.BottomZ + Mathf.Sin(b) * Half);
        }

        /// <summary>Is this place under any rope? Nothing may grow there.</summary>
        public static bool Under(float x, float z, float room)
        {
            if (Mathf.Abs(x - Mountain.LiftX) < room) return true; if (z < LiftPath.BottomZ - 420) return false;
            for (int k = 0; k < Runs.Count; k++) if (Mathf.Abs(x - Runs.X(k)) < room && LiftPath.BottomZ - z < LengthOf(k) + 12) return true; return false;
        }
    }

    /// <summary>The chairlift you ride: the one of this run, all the way to the top.</summary>
    public static class LiftPath
    {
        public const float TopZ = Mountain.LiftTopZ, BottomZ = Mountain.LiftBottomZ, Hang = 3.6f, Half = 2.7f, Spacing = 32, Load = 6;
        public static SlowStations Pace => LiftLine.PaceOf(BottomZ - TopZ);
        static LiftLine line; static int made = -1;
        public static LiftLine Line { get { if (made != Mountain.Lift) { made = Mountain.Lift; line = new LiftLine(made); } return line; } }
        public static Vector3 Rope(float z, int side) => Line.Rope(BottomZ - z, side);
        public static float Loop => 2 * (BottomZ - TopZ + Mathf.PI * Half);
        public static Vector3 Chair(float s, out float turn) => Line.Chair(s, out turn);
    }
}
