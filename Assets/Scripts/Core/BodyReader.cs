using UnityEngine;

namespace SnowVR
{
    /// <summary>
    /// Reads your body. Everything is measured from how you stood when you squeezed both grips to start,
    /// so it works for tall and small people, facing forward (skis) or sideways (board), standing or sitting.
    /// </summary>
    public class BodyReader
    {
        public Vector3 neutral = new(0, 1.65f, 0);
        /// <summary>1 = normal. Bigger: you need to lean less.</summary>
        public float sensitivity = 1;
        /// <summary>Both hands thrown up = a jump, when they are your boots.</summary>
        public bool boots;
        float lastY, rise, popWait, hop;
        Vector3 lastL, lastR;
        bool first = true;

        Vector3 l0, r0; Quaternion lq0 = Quaternion.identity, rq0 = Quaternion.identity;

        public void Calibrate(Vector3 head) { neutral = head; first = true; }
        /// <summary>How you hold the controllers now is "both boots flat, toes ahead".</summary>
        public void CalibrateFeet(Vector3 l, Quaternion lq, Vector3 r, Quaternion rq) { l0 = l; r0 = r; lq0 = Quaternion.Inverse(lq); rq0 = Quaternion.Inverse(rq); first = true; }

        /// <summary>Your hands are your boots. Twist = where the ski points, tilt = its edge, lift = one ski off the snow.
        /// Wrists turn less than legs, so the skis turn a little more than your hands. Hands that point almost the same way mean "both skis together".</summary>
        public const float Twist = 1.3f;
        public void Feet(ref RideInput i, Vector3 l, Quaternion lq, Vector3 r, Quaternion rq, float viewYaw, Vector3 head)
        {
            float body = Mathf.Clamp((head.x - neutral.x) / (0.105f * Mathf.Max(0.8f, neutral.y)), -1, 1) * 12, low = Mathf.Min(l.y - l0.y, r.y - r0.y);
            i.feet = true; i.lean = 0; i.grab = false; if (i.brake < 1) i.brake = 0;
            i.left = One(l - l0, lq * lq0, -0.14f, low); i.right = One(r - r0, rq * rq0, 0.14f, low); float apart = Mathf.DeltaAngle(i.left.yaw * Mathf.Rad2Deg, i.right.yaw * Mathf.Rad2Deg) * Mathf.Deg2Rad, same = (1 - Mountain.Smooth(0.14f, 0.42f, Mathf.Abs(apart))) * (1 - Mathf.Clamp01((i.left.lift + i.right.lift) / 0.05f));
            i.left.yaw += apart / 2 * same; i.right.yaw -= apart / 2 * same; if (i.left.edge * i.right.edge > 0) { float e = (i.left.edge + i.right.edge) / 2; i.left.edge = Mathf.Lerp(i.left.edge, e, 0.6f * same); i.right.edge = Mathf.Lerp(i.right.edge, e, 0.6f * same); }
            i.left.edge += body; i.right.edge += body; i.left.yaw = Mathf.Clamp(i.left.yaw * Twist, -1.6f, 1.6f) + viewYaw; i.right.yaw = Mathf.Clamp(i.right.yaw * Twist, -1.6f, 1.6f) + viewYaw;
            i.left.x = Mathf.Clamp(i.left.x, -0.55f, 0.10f); i.right.x = Mathf.Clamp(i.right.x, i.left.x + 0.17f, 0.60f);
            if (i.right.x - i.left.x < 0.18f) i.left.x = i.right.x - 0.18f;
        }

        /// <summary>Poles in your hands: tilting or turning both hands to a side helps your body to steer. -1 .. 1.</summary>
        public float Poles(Quaternion lq, Quaternion rq)
        {
            static float Dead(float x, float d) => Mathf.Sign(x) * Mathf.Max(0, Mathf.Abs(x) - d);
            Foot a = One(Vector3.zero, lq * lq0, 0, 0), b = One(Vector3.zero, rq * rq0, 0, 0); float tilt = a.edge * b.edge > 0 ? (a.edge + b.edge) / 2 : 0, twist = a.yaw * b.yaw > 0 ? (a.yaw + b.yaw) / 2 * Mathf.Rad2Deg : 0;
            return Mathf.Clamp(Dead(tilt, 7) / 32 * 0.6f + Dead(twist, 10) / 45 * 0.4f, -1, 1);
        }

        Foot One(Vector3 moved, Quaternion turned, float side, float low)
        {
            Vector3 f = turned * Vector3.forward, r = turned * Vector3.right;
            return new Foot { yaw = Mathf.Atan2(f.x, f.z), pitch = -Mathf.Asin(Mathf.Clamp(f.y, -1, 1)) * Mathf.Rad2Deg, edge = Mathf.Clamp(-Mathf.Asin(Mathf.Clamp(r.y, -1, 1)) * Mathf.Rad2Deg * sensitivity, -65, 65), lift = Mathf.Clamp(moved.y - low - 0.07f, 0, 0.45f), x = side + moved.x, z = Mathf.Clamp(moved.z, -0.4f, 0.4f) };
        }

        /// <summary>All points in "travel space": x = right of where you ride, z = ahead, y = up from the floor.</summary>
        public RideInput Read(Vector3 head, Vector3 left, Vector3 right, bool skis, bool bothGrips, float dt)
        {
            var i = new RideInput();
            var d = head - neutral;
            float tall = Mathf.Max(0.8f, neutral.y);
            // Lean: your head moves over the edge. Hands help, like holding a big steering bar.
            float lean = d.x / (0.105f * tall), bar = Mathf.Clamp((left.y - right.y) / 0.5f, -1, 1);
            bar *= Mathf.Clamp01(Mathf.Abs(right.x - left.x) / 0.25f); // standing sideways on a board, the hands say less
            lean += bar * 0.45f;
            lean = Mathf.Sign(lean) * Mathf.Max(0, Mathf.Abs(lean) - 0.06f);
            i.lean = Mathf.Clamp(lean * sensitivity, -1, 1);
            i.tuck = Mathf.Clamp01(-d.y / (0.17f * tall) - 0.15f);
            // Lean back, or squeeze both grips: dig the edges in.
            float back = Mathf.Clamp01((-d.z - 0.06f * tall) / 0.12f);
            i.brake = bothGrips ? 1 : i.tuck > 0.6f ? 0 : back;
            // A hand down at your feet holds the board or a ski.
            i.grab = Mathf.Min(left.y, right.y) < 0.34f * tall;

            if (first || dt <= 0) { lastY = head.y; lastL = left; lastR = right; rise = 0; first = false; return i; }
            hop = Mathf.Lerp(hop, Mathf.Min(left.y - lastL.y, right.y - lastR.y) / dt, 1 - Mathf.Exp(-25 * dt)); if (boots && hop > 1.15f && popWait <= 0) { i.pop = true; popWait = 0.7f; } // both boots up at once
            rise = Mathf.Lerp(rise, (head.y - lastY) / dt, 1 - Mathf.Exp(-25 * dt)); popWait -= dt;
            if (rise > 0.95f && popWait <= 0) { i.pop = true; popWait = 0.7f; }
            i.push = Mathf.Clamp01((Push(left, lastL, head.y, tall, dt) + Push(right, lastR, head.y, tall, dt)) * (skis ? 0.75f : 0.5f));
            lastY = head.y; lastL = left; lastR = right;
            return i;
        }

        // Push yourself forward: hands low and moving back.
        static float Push(Vector3 now, Vector3 was, float headY, float tall, float dt)
        {
            float speed = -(now.z - was.z) / dt;
            return now.y < headY - 0.32f * tall && speed > 0.35f ? Mathf.Clamp01(speed / 2.2f) : 0;
        }
    }
}
