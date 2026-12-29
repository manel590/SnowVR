using UnityEngine;

namespace SnowVR
{
    /// <summary>The 24 runs of the resort: six of every colour, each with its own chairlift, name and character.</summary>
    public static class Runs
    {
        public const int Each = 6; public static int Count => Track.All.Length * Each;
        static readonly string[] names =
        {
            "Sunny Meadow", "Snow Garden", "Little Hopper", "Pine Walk", "Easy Breeze", "Soft Cloud",
            "Blue Lagoon", "Rail Yard", "Sky Dancer", "Fir Forest", "Long Glide", "Powder Bowl",
            "Red Fox", "Iron Park", "Rocket", "Timber Line", "Fire Ridge", "White Rush",
            "Black Bear", "Night Rail", "Free Fall", "Dark Woods", "The Wall", "Wild Snow",
        };
        /// <summary>What each of the six is good for.</summary>
        static readonly (string about, float jumps, float rails, float trees)[] kinds =
        {
            ("a bit of everything", 1, 1, 0), ("snow park", 1, 2, -0.05f), ("many jumps", 1.6f, 0.6f, 0), ("deep forest", 0.7f, 0.5f, 0.14f), ("long and calm", 0.55f, 0.4f, -0.08f), ("wide powder", 0.8f, 0.3f, -0.14f),
        };
        public static string Name(int lift) => names[lift];
        public static int Number(int lift) => lift + 1;
        public static Track Colour(int lift) => Track.All[lift / Each];
        public static (string about, float jumps, float rails, float trees) Kind(int lift) => kinds[lift % Each];

        /// <summary>Which run a mountain number belongs to.</summary>
        public static int Of(int seed) => Track.Of(seed) * Each + (seed / 40 % Each + Each) % Each;
        public static int Next(int seed, int lift, Sky? sky = null, bool? fresh = null) { int s = Mathf.Max(0, seed + 1); while (Of(s) != lift || sky.HasValue && s % 5 != (int)sky.Value || fresh.HasValue && Track.Fresh(s) != fresh.Value) s++; return s; }

        /// <summary>Green and blue lifts stand on the side of the lodge, red and black on the other side of the slope.</summary>
        public static float X(int lift) { int c = lift / Each, i = lift % Each; const float gap = 12; return c == 0 ? 118 + gap * i : c == 1 ? 106 - gap * i : c == 2 ? -46 - gap * i : -118 - gap * i; }
    }

    /// <summary>Where you can walk in the village, and which gate you walk through.</summary>
    public static class Square
    {
        public const float GateZ = Mountain.LiftBottomZ + 8.5f, Back = 1794, Side = 195;
        static readonly Vector4[] boxes = // x from, x to, z from, z to
        {
            new(39.5f, 400, 1600, GateZ - 3), new(-400, -39.5f, 1600, GateZ - 3), // the lifts
            new(97.9f, 98.5f, 1774.4f, 1781.2f), new(120.0f, 120.6f, 1774.4f, 1781.2f), new(97.9f, 120.6f, 1780.6f, 1783), // the walls of the lodge
        };

        /// <summary>Keeps a walking person out of walls and inside the village.</summary>
        public static Vector2 Block(Vector2 p, float r = 0.35f)
        {
            for (int k = 0; k < 2; k++)
            {
                foreach (var b in boxes)
                {
                    float l = p.x - (b.x - r), q = b.y + r - p.x, n = p.y - (b.z - r), f = b.w + r - p.y; if (l <= 0 || q <= 0 || n <= 0 || f <= 0) continue; float m = Mathf.Min(Mathf.Min(l, q), Mathf.Min(n, f)); if (m == l) p.x -= l; else if (m == q) p.x += q; else if (m == n) p.y -= n; else p.y += f;
                }
                for (int i = 0; i < Runs.Count; i++) foreach (int s in new[] { -1, 1 }) { var c = new Vector2(Runs.X(i) + s * 2.75f, GateZ); var d = p - c; float far = r + 0.1f; if (d.sqrMagnitude < far * far && d.sqrMagnitude > 1e-6f) p = c + d.normalized * far; }
                foreach (var s in Village.Solid) { var c = new Vector2(s.x, s.y); var d = p - c; float far = r + s.z; if (d.sqrMagnitude < far * far && d.sqrMagnitude > 1e-6f) p = c + d.normalized * far; }
                p.x = Mathf.Clamp(p.x, -Side, Side); p.y = Mathf.Clamp(p.y, Mountain.Finish + 2, Back);
            }
            return p;
        }

        /// <summary>The lift whose gate you have just walked through, or -1.</summary>
        public static int Gate(Vector2 p) { if (p.y > GateZ - 0.5f || p.y < GateZ - 6) return -1; for (int i = 0; i < Runs.Count; i++) if (Mathf.Abs(p.x - Runs.X(i)) < 2.6f) return i; return -1; }
    }
}
