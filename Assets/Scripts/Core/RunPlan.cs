using System.Collections.Generic;
using UnityEngine;

namespace SnowVR
{
    public enum Sky { Sunny, Storm, Sunset, Night, Cloudy }

    /// <summary>
    /// What is different this time: the colour of the track, weather, trees, jumps and rocks. One number (the seed) decides everything,
    /// so friends who share the number ride exactly the same mountain.
    /// </summary>
    public class RunPlan
    {
        public struct Tree { public Vector3 at; public float size, turn; public int kind; }
        public struct Kicker { public Vector2 at; public float height, length, width; /* flat on top: leads onto a rail */ public bool rail; }
        /// <summary>A rail or a box to grind on. It is straight, a little arched, and hangs above the snow.</summary>
        public struct Rail
        {
            public Vector3 from, to, dir; public float length, arch; public bool box; public int look;
            public float Half => box ? 0.24f : 0.09f;
            public Vector3 Top(float s) { float t = Mathf.Clamp01(s / length); var p = Vector3.Lerp(from, to, t); p.y += arch * 4 * t * (1 - t); return p; }
            public float Slope(float s) => (Top(Mathf.Min(length, s + 0.1f)).y - Top(Mathf.Max(0, s - 0.1f)).y) / 0.2f;
            /// <summary>How far along the rail, and how far to its right.</summary>
            public Vector2 Where(Vector3 p) { float x = p.x - from.x, z = p.z - from.z; return new Vector2(x * dir.x + z * dir.z, x * dir.z - z * dir.x); }
        }
        public struct Rock { public Vector3 at; public float size, turn; }

        public readonly int seed, track;
        public readonly Sky sky;
        /// <summary>1 = it snowed last night: the whole run is soft and fluffy. 0 = groomed and firm.</summary>
        public readonly float fresh;
        /// <summary>How deep you sink in, 0 on the firm run, 1 in deep snow.</summary>
        public float Deep(float x, float z) => Mathf.Lerp(Mountain.Powder(x, z), 1, fresh * 0.5f);
        public readonly List<Tree> trees = new();
        public readonly List<Kicker> kickers = new();
        public readonly List<Rock> rocks = new();
        public readonly List<Rail> rails = new();
        const float Cell = 8;
        readonly Dictionary<long, List<Vector3>> hard = new(); // things you can crash into: x, z, radius

        public RunPlan(int seed)
        {
            this.seed = seed; track = Track.Of(seed); Mountain.Use(track); Mountain.Run = Runs.Of(seed) % Runs.Each; var piste = Track.All[track]; var style = Runs.Kind(Runs.Of(seed));
            var r = new System.Random(seed);
            float R(float a, float b) => a + (float)r.NextDouble() * (b - a);
            sky = (Sky)(((seed % 5) + 5) % 5); fresh = Track.Fresh(seed) ? 1 : 0; // two runs after each other never have the same weather

            for (float z = R(140, 190); z < Mountain.Finish - 110; z += R(115, 190) / style.jumps)
            {
                float h = R(1.0f, 1.9f) * piste.jumps;
                var k = new Kicker { at = new Vector2(R(-9, 9) * piste.width, z), height = h, length = 5.5f + h * 2.6f, width = R(4.5f, 7) };
                kickers.Add(k);
                if (r.NextDouble() < 0.3) { k.at = new Vector2(-k.at.x + (k.at.x > 0 ? -5 : 5), k.at.y + 22); k.height *= 0.8f; kickers.Add(k); }
            }
            // One really big ramp.
            for (int i = 0; i < 40; i++) { float z = R(450, Mountain.Finish - 420); if (NearKicker(z, 45) || NearKicker(z + 14, 45)) continue; kickers.Add(new Kicker { at = new Vector2(R(-3, 3) * piste.width, z), height = 2.5f * Mathf.Lerp(piste.jumps, 1, 0.4f), length = 12, width = 8 }); break; }
            // The snow park: rails and boxes, each with a small ramp in front.
            for (float z = R(150, 180); z < Mountain.Finish - 190; z += R(24, 46) / style.rails)
            {
                float u = (r.Next(2) == 0 ? 1 : -1) * R(0.34f, 0.6f) * Mountain.HalfWidth(z), length = R(7, 12), arch = r.NextDouble() < 0.3 ? R(0.25f, 0.5f) : 0; bool box = r.NextDouble() < 0.55; int look = r.Next(4);
                if (NearKicker(z, 20) || NearKicker(z + length, 24)) continue;
                const float ramp = 3.2f; float start = z + ramp + 0.35f, x = Mountain.Center(start) + u, turn = Mountain.Direction(start) * Mathf.Deg2Rad; var dir = new Vector3(Mathf.Sin(turn), 0, Mathf.Cos(turn)); var from = new Vector3(x, 0, start); var to = from + dir * length;
                float high = 0.42f; from.y = Mountain.Height(from.x, from.z) + high; to.y = Mountain.Height(to.x, to.z) + high; float up = 0; for (float s = 0; s <= length; s += 0.5f) { var p = Vector3.Lerp(from, to, s / length); up = Mathf.Max(up, Mountain.Height(p.x, p.z) + 0.28f - p.y - arch * 4 * s / length * (1 - s / length)); }
                if (up > 0.35f) continue; from.y += up; to.y += up; rails.Add(new Rail { from = from, to = to, dir = dir, length = length, arch = arch, box = box, look = look });
                kickers.Add(new Kicker { at = new Vector2(u, z), height = high + up + 0.10f, length = ramp, width = 1.9f, rail = true });
            }
            for (int i = 0; i < Landmarks.Cafes.Length; i++) { var c = Landmarks.Cafe(i); foreach (float o in new[] { -4.5f, 0, 4.5f }) Hard(new Vector3(c.x + o, c.y, c.z), 6); }
            kickers.Sort((a, b) => a.at.y.CompareTo(b.at.y));

            for (float z = -110; z < Mountain.Finish + 90; z += 6.2f)
                for (float u = -150; u < 150; u += 6.2f)
                {
                    float x = Mountain.Center(z) + u + R(-2.6f, 2.6f), zz = z + R(-2.6f, 2.6f), size = R(0.75f, 1.45f), turn = R(0, 360);
                    double roll = r.NextDouble(); int kind = r.Next(3);
                    float off = Mathf.Abs(x - Mountain.Center(zz)) - Mountain.HalfWidth(zz);
                    if (off < 3 || Mountain.Village(x, zz) > 0.02f || zz < 30 && off < 22 || zz > Mountain.Finish - 30 && off < 16) continue;
                    float woods = 0.015f + 0.62f * Mountain.Smooth(0.02f - 1.6f * style.trees, 0.5f - 1.2f * style.trees, Mountain.Noise(x / 40f + seed % 97, zz / 50f) + (u < 0 ? 0.08f : -0.04f)); // small groups, with open snow between them
                    woods *= Mathf.Lerp(0.40f, 1.45f, Mountain.Smooth(350, 1250, zz)); // almost bare high up, forest lower down, like in the Pyrenees
                    if (roll > woods * Mountain.Smooth(2, 14, off) || LiftLine.Under(x, zz, 7) || Landmarks.At(x, zz)) continue;
                    Add(new Vector3(x, Mountain.Height(x, zz) - 0.12f, zz), size, turn, kind);
                }
            // A few brave trees and rocks on the edge of the run itself.
            for (float z = R(230, 300); z < Mountain.Finish - 150; z += R(60, 170))
            {
                float u = (r.Next(2) == 0 ? 1 : -1) * (Mountain.HalfWidth(z) - R(1, 4) * piste.width), x = Mountain.Center(z) + u, size = R(0.6f, 1.1f), turn = R(0, 360);
                bool rock = r.NextDouble() < 0.45; int kind = r.Next(3);
                if (NearKicker(z, 14) || LiftLine.Under(x, z, 7)) continue;
                var at = new Vector3(x, Mountain.Height(x, z) - 0.1f, z);
                if (rock) { rocks.Add(new Rock { at = at, size = size * 1.3f, turn = turn }); Hard(at, size * 1.1f); } else Add(at, size, turn, kind);
            }
            for (int i = 0; i < 90; i++)
            {
                float z = R(-60, Mountain.Finish), u = (r.Next(2) == 0 ? 1 : -1) * R(24, 120), x = Mountain.Center(z) + u, size = R(0.8f, 3.2f), turn = R(0, 360);
                if (LiftLine.Under(x, z, 7) || Landmarks.At(x, z) || z < 30 && Mathf.Abs(u) < 48 || Mathf.Abs(u) < Mountain.HalfWidth(z) + 4) continue;
                var at = new Vector3(x, Mountain.Height(x, z) - 0.2f * size, z);
                rocks.Add(new Rock { at = at, size = size, turn = turn }); Hard(at, size * 0.85f);
            }
        }

        bool NearKicker(float z, float d) { foreach (var q in rails) if (z > q.from.z - d && z < q.to.z + d) return true; foreach (var k in kickers) if (z > k.at.y - d && z < k.at.y + k.length + d) return true; return false; }

        void Add(Vector3 at, float size, float turn, int kind) { trees.Add(new Tree { at = at, size = size, turn = turn, kind = kind }); Hard(at, 0.22f * size); }

        static long Key(int x, int z) => ((long)x << 32) ^ (uint)z;
        void Hard(Vector3 at, float radius)
        {
            long k = Key(Mathf.FloorToInt(at.x / Cell), Mathf.FloorToInt(at.z / Cell));
            if (!hard.TryGetValue(k, out var l)) hard[k] = l = new List<Vector3>();
            l.Add(new Vector3(at.x, at.z, radius));
        }

        /// <summary>Did this body (a circle on the snow) hit a tree or a rock? Gives the way out.</summary>
        public bool Hit(Vector3 p, float radius, out Vector3 away)
        {
            int cx = Mathf.FloorToInt(p.x / Cell), cz = Mathf.FloorToInt(p.z / Cell);
            for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++)
                if (hard.TryGetValue(Key(cx + i, cz + j), out var l)) foreach (var h in l)
                {
                    float dx = p.x - h.x, dz = p.z - h.y, d = radius + h.z;
                    if (dx * dx + dz * dz >= d * d) continue;
                    float m = Mathf.Sqrt(dx * dx + dz * dz);
                    away = m < 0.01f ? Vector3.back * d : new Vector3(dx, 0, dz) / m * (d - m);
                    return true;
                }
            away = Vector3.zero; return false;
        }

        /// <summary>Snow height with the jumps of this run on top.</summary>
        public float Height(float x, float z) => Mountain.Height(x, z) + JumpHeight(x, z);

        public float JumpHeight(float x, float z)
        {
            float best = 0;
            foreach (var k in kickers)
            {
                if (z < k.at.y || z > k.at.y + k.length) continue;
                float t = (z - k.at.y) / k.length, side = k.width * 0.5f - Mathf.Abs(x - Mountain.Center(z) - k.at.x);
                if (side <= 0) continue;
                best = Mathf.Max(best, k.height * (k.rail ? 1 - (1 - t) * (1 - t) : 0.25f * t + 0.75f * t * t) * Mathf.Min(1, side / 0.5f));
            }
            return best;
        }

        public Vector3 Normal(float x, float z)
        {
            const float e = 0.3f;
            // Look back up the run, so the edge of a jump doesn't confuse the direction.
            return new Vector3(Height(x - e, z) - Height(x + e, z), 2 * e, Height(x, z - 2 * e) - Height(x, z)).normalized;
        }
    }
}
