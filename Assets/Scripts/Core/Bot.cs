using UnityEngine;

namespace SnowVR
{
    /// <summary>A computer rider: other people on the mountain, and the robot that tests the game.</summary>
    public class Bot
    {
        readonly float bravery, phase, rhythm;

        public Bot(int seed, float bravery = 0.7f)
        {
            var r = new System.Random(seed);
            this.bravery = bravery; phase = (float)r.NextDouble() * 6; rhythm = 12 + (float)r.NextDouble() * 6;
        }

        public RideInput Think(RideSim s)
        {
            var i = new RideInput();
            if (s.down) return i;
            if (s.grinding) return i;
            if (s.inAir) { i.lean = bravery > 0.8f && s.airTime < 0.8f && s.vel.y > 1 ? 1 : 0; return i; }
            float z = s.pos.z + 8 + s.Speed * 0.9f;
            // Wide, regular turns down the run, but steer for the next jump when there is one.
            float u = Mathf.Sin(s.pos.z / rhythm + phase) * Mountain.HalfWidth(z) * 0.45f;
            if (bravery > 0.5f) foreach (var k in s.plan.kickers) if (k.at.y > s.pos.z - 6 && k.at.y < s.pos.z + 55) { u = k.at.x; z = Mathf.Max(k.at.y, s.pos.z + 5); break; }
            float want = Mathf.Atan2(Mountain.Center(z) + u - s.pos.x, z - s.pos.z);
            // Keep away from trees.
            for (float a = 4; a < 6 + s.Speed * 1.1f; a += 2)
                if (s.plan.Hit(s.pos + s.Forward * a, 1.1f, out var away)) { want += Mathf.Sign(Vector3.Dot(away, new Vector3(s.Forward.z, 0, -s.Forward.x))) * 0.7f; break; }
            float off = Mathf.DeltaAngle(s.yaw * Mathf.Rad2Deg, want * Mathf.Rad2Deg);
            i.lean = Mathf.Clamp(off / 22, -1, 1);
            i.push = s.Speed < 3 ? 1 : 0;
            i.tuck = bravery > 0.75f && Mathf.Abs(off) < 8 ? 0.7f : 0;
            float top = Mathf.Lerp(9, 24, bravery);
            i.brake = Mathf.Clamp01((s.Speed - top) / 5);
            return i;
        }
    }
}
