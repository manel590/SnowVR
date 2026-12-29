using System.Collections.Generic;
using UnityEngine;

namespace SnowVR
{
    /// <summary>The orange safety nets: on the outside of every bend, and beside the last part before the village. They catch you.</summary>
    public static class Nets
    {
        public struct Part { public float from, to; public int side; }
        static readonly List<Part> list = new(); static int made = -1;
        public const float High = 1.9f;
        public static float Edge(float z) => Mountain.HalfWidth(z) + 1.8f;
        public static List<Part> All { get { if (made != Mountain.Now) Build(); return list; } }

        static int Side(float z)
        {
            if (z < 70 || z > Mountain.Finish - 80) return 0; float bend = Mountain.Direction(z + 22) - Mountain.Direction(z - 22); return Mathf.Abs(bend) < 6 ? 0 : bend > 0 ? -1 : 1;
        }

        static void Build()
        {
            made = Mountain.Now; list.Clear(); float from = 0; int now = 0;
            for (float z = 0; z <= Mountain.Finish; z += 2.5f) { int s = Side(z); if (s == now) continue; if (now != 0 && z - from >= 30) list.Add(new Part { from = from, to = z, side = now }); from = z; now = s; }
            foreach (int s in new[] { -1, 1 }) list.Add(new Part { from = Mountain.Finish - 75, to = Mountain.Finish - 5, side = s });
        }

        public static bool At(float z, int side) { foreach (var p in All) if (p.side == side && z >= p.from && z <= p.to) return true; return false; }
    }
}
