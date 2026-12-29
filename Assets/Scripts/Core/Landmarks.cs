using System.Collections.Generic;
using UnityEngine;

namespace SnowVR
{
    /// <summary>Everything that is built on the mountain, besides the lifts: the ski jump, the helicopter pad, mountain restaurants, the stone village and the gondola.</summary>
    public static class Landmarks
    {
        public const float TowerZ = 1120, TowerLong = 105, PadZ = 64, GondolaX = 206, GondolaLow = 1746, GondolaHigh = 330;
        /// <summary>The side of the slope without chairlifts: -1 left, 1 right.</summary>
        public static int Free => Mountain.Now < 2 ? -1 : 1;
        public static float TowerX => Mountain.Center(TowerZ + TowerLong / 2) + Free * (Mountain.HalfWidth(TowerZ) + 34);
        public static Vector3 Pad => Mountain.On(Mountain.HalfWidth(PadZ) + 9, PadZ);

        /// <summary>Restaurants next to the run, each on a stone terrace.</summary>
        public static readonly (float z, string name)[] Cafes = { (430, "SUN TERRACE"), (870, "MOUNTAIN CAFE"), (1350, "FIRE HUT") };
        public static Vector3 Cafe(int i) { float z = Cafes[i].z, u = Free * (Mountain.HalfWidth(z) + 15), top = -1e9f; var p = Mountain.On(u, z); foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) top = Mathf.Max(top, Mountain.Height(p.x + a * 9, z + b * 6.5f)); p.y = top + 0.15f; return p; }

        /// <summary>Stone houses: place, turn, kind (0 and 1 houses, 2 hotel, 3 church). First the village, then small groups of houses on the hillsides.</summary>
        public static readonly List<(float x, float z, float turn, int kind)> Village = new(), Hamlets = new();
        static Landmarks()
        {
            var r = new System.Random(5); float R(float a, float b) => a + (float)r.NextDouble() * (b - a);
            Village.Add((0, 1888, 180, 3));
            for (int row = 0; row < 4; row++) for (float x = -222 + row % 2 * 13; x <= 224; x += 26) { float z = 1824 + row * 25; if (Mathf.Abs(x) < 14 || row == 2 && Mathf.Abs(x) < 24) continue; bool hotel = r.Next(7) == 0; Village.Add((x + R(-3, 3), z + R(-3, 3), 180 + R(-22, 22) + (r.Next(3) == 0 && !hotel ? 90 : 0), hotel ? 2 : r.Next(2))); }
            Hamlets.Add((GondolaX, GondolaLow + 7, 180, 2)); Hamlets.Add((GondolaX, GondolaHigh - 7, 0, 2));
            foreach (var (x, z) in new[] { (246f, 1690f), (272, 1702), (298, 1688), (240, 1660), (266, 1668), (292, 1656), (252, 1632), (280, 1628), (-222, 1690), (-248, 1700), (-274, 1690), (-226, 1660), (-252, 1668), (-280, 1660), (-238, 1634), (-266, 1632), (250, 1190), (274, 1204), (262, 1168), (-232, 1010), (-256, 1024), (-246, 990) }) Hamlets.Add((x + R(-3, 3), z + R(-3, 3), (x > 0 ? -90 : 90) + R(-25, 25), r.Next(2)));
        }

        static bool Near(List<(float x, float z, float turn, int kind)> all, float x, float z) { foreach (var h in all) { float d = h.kind >= 2 ? 15 : 10.5f; if (Mathf.Abs(x - h.x) < d && Mathf.Abs(z - h.z) < d) return true; } return false; }
        /// <summary>No trees or rocks here.</summary>
        public static bool At(float x, float z)
        {
            if (z > TowerZ - 14 && z < TowerZ + TowerLong + 45 && Mathf.Abs(x - TowerX) < 13) return true;
            if (Mathf.Abs(z - PadZ) < 14 && Mathf.Abs(x - Pad.x) < 13) return true;
            if (Mathf.Abs(x - GondolaX) < 9 && z > GondolaHigh - 10 && z < GondolaLow + 10) return true;
            for (int i = 0; i < Cafes.Length; i++) if (Mathf.Abs(z - Cafes[i].z) < 14 && Mathf.Abs(x - Mountain.Center(z) - Free * (Mountain.HalfWidth(z) + 15)) < 15) return true;
            return z > 1800 && Near(Village, x, z) || Mathf.Abs(x) > 200 && Near(Hamlets, x, z);
        }
    }
}
