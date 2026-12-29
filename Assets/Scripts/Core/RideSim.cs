using System;
using UnityEngine;

namespace SnowVR
{
    /// <summary>One of your boots: a controller in your hand.</summary>
    public struct Foot
    {
        public float yaw;   // where the toes point, radians in the world
        public float edge;  // tilt, degrees, + = right side into the snow
        public float pitch; // toes up or down, degrees
        public float lift;  // metres above the other foot
        public float x, z;  // where it stands, metres right / ahead of the middle
    }

    /// <summary>What your body is telling the skis or the board.</summary>
    public struct RideInput
    {
        public float lean;   // -1 left .. 1 right
        public float tuck;   // 0 standing .. 1 crouched like a racer
        public float brake;  // 0 .. 1
        public float push;   // 0 .. 1 pole push
        public float plant;  // 0 .. 1 a pole has just touched the snow: the turn starts quicker
        public bool pop;     // just stood up fast
        public bool grab;    // a hand on the board or skis
        public bool feet;    // your hands are your boots: left and right below count
        public Foot left, right;
    }

    public enum Style { Real, BigAir }

    /// <summary>The physics of riding: gravity, edges, carving, wind, jumps, landings and falls. No Unity objects, so tests can ride too.</summary>
    public class RideSim
    {
        public RunPlan plan;
        public Gear gear;
        public Style style = Style.Real;
        /// <summary>Comfort: above this speed (m/s) the wind gets much stronger.</summary>
        public float speedLimit = 99;

        public Vector3 pos, vel;
        /// <summary>Where the gear points, radians, 0 = down the mountain (+z).</summary>
        public float yaw;
        /// <summary>How far the edge is tilted into the snow, degrees, + = right.</summary>
        public float edge;
        public bool inAir, down, backwards, finished;
        public float airTime, spin, grabTime, downTime, skid, topSpeed, time;
        public float carve; // 0..1, for sound and spray
        public Vector3 normal = Vector3.up;

        public event Action<float> TookOff;             // speed upwards
        public event Action<float> Landed;              // how hard
        public event Action<float, float, float> Trick; // air seconds, degrees of spin, grab seconds
        public event Action<string> Fell;
        public event Action GotUp, Finish;

        float spinSpeed, climb;
        bool settled; // false until the first step on the snow, so a start never looks like a jump

        // ---- both feet (only when your hands are your boots) ----
        public Foot L, R; bool fresh = true; float hand, bend, handAtTakeoff;
        /// <summary>How much each foot scrapes over the snow (m/s) and how much of your weight it carries.</summary>
        public float slipL, slipR, loadL = 0.5f, loadR = 0.5f;
        /// <summary>Toes together: 0 .. 1.</summary>
        public float Plough { get; private set; }
        public float FootYaw(bool left) => yaw + Turn(hand, left ? L.yaw : R.yaw);

        public float Speed => vel.magnitude;
        public float Kmh => Speed * 3.6f;
        public Vector3 Forward => new(Mathf.Sin(yaw), 0, Mathf.Cos(yaw));

        public RideSim(RunPlan plan, Gear gear) { this.plan = plan; this.gear = gear; Place(0, 1); }

        public void Place(float u, float z)
        {
            pos = Mountain.On(u, z); pos.y = plan.Height(pos.x, pos.z);
            vel = Vector3.zero; yaw = Mountain.Direction(z) * Mathf.Deg2Rad;
            edge = spin = airTime = spinSpeed = climb = 0; inAir = down = backwards = settled = grinding = false; railWait = 0;
            fresh = true; bend = Plough = slipL = slipR = 0; loadL = loadR = 0.5f;
        }

        static float Turn(float a, float b) => Mathf.DeltaAngle(a * Mathf.Rad2Deg, b * Mathf.Rad2Deg) * Mathf.Deg2Rad;

        public void Step(float dt, RideInput i)
        {
            // Small steps keep fast riding exact, whatever the frame rate.
            int n = Mathf.Clamp(Mathf.CeilToInt(dt / 0.0085f), 1, 12);
            for (int k = 0; k < n; k++) { One(dt / n, i); i.pop = false; }
        }

        void One(float dt, RideInput i)
        {
            float before = pos.z; if (i.feet) Follow(dt, i);
            if (!finished) time += dt;
            if (down) { Down(dt); return; }
            if (grinding) Grind(dt, i); else if (inAir) Air(dt, i); else if (i.feet) Skis(dt, i); else Snow(dt, i);
            topSpeed = Mathf.Max(topSpeed, Speed);
            Crash();
            Borders(dt);
            if (!finished && before < Mountain.Finish && pos.z >= Mountain.Finish) { finished = true; Finish?.Invoke(); }
        }

        void Snow(float dt, RideInput i)
        {
            const float g = 9.81f;
            normal = plan.Normal(pos.x, pos.z);
            var fwd = Vector3.ProjectOnPlane(Forward, normal).normalized;
            var right = Vector3.Cross(normal, fwd);
            float along = Vector3.Dot(vel, fwd), across, speed = vel.magnitude;

            // The edge follows your lean; stiff race gear is slower to tip over than a short freestyle one.
            float wantEdge = Mathf.Clamp(i.lean, -1, 1) * 56;
            edge = Mathf.Lerp(edge, wantEdge, 1 - Mathf.Exp(-7f * gear.quick * (1 + 0.7f * i.plant) * dt));
            float tilt = Mathf.Abs(edge), deep = plan.Deep(pos.x, pos.z), hard = 1 - deep * (1 - gear.floats) * 0.5f;

            // Carving: the curved side of the gear draws a circle, but never tighter than your lean can hold at this speed.
            float circle = Mathf.Abs(along) / (gear.radius * Mathf.Cos(edge * Mathf.Deg2Rad)) * Mathf.Min(1, tilt / 14f);
            float hold = g * Mathf.Tan(tilt * Mathf.Deg2Rad) * 1.15f * Mathf.Min(1.1f, gear.grip) / Mathf.Max(speed, 1.5f);
            float slow = Mathf.Clamp01(1 - speed / 6) * 1.5f * Mathf.Min(1, tilt / 25f) * gear.quick; // at walking speed you just twist your feet
            float turn = Mathf.Sign(edge) * (Mathf.Min(circle, Mathf.Min(hold, 1.9f)) * hard + slow);
            yaw += turn * dt;
            // Without an edge, skis run where you are going and slowly look for the way down.
            float flat = 1 - Mathf.Clamp01(tilt / 9);
            if (speed > 2) yaw += Turn(yaw, Mathf.Atan2(vel.x, vel.z)) * Mathf.Min(1, 2.5f * dt) * flat;
            float help = style == Style.BigAir ? 0.55f : 0.22f;
            if (pos.z < Mountain.Finish)
            {
                float way = (Mountain.Direction(pos.z + 12) - (pos.x - Mountain.Center(pos.z)) * 0.9f) * Mathf.Deg2Rad;
                yaw += Mathf.Clamp(Turn(yaw, way), -1, 1) * help * flat * dt * Mathf.Clamp01(speed / 3 + 0.2f);
            }

            // Gravity pulls you down the slope, snow and air hold you back.
            vel += (Vector3.down * g + normal * (g * normal.y)) * dt;
            along = Vector3.Dot(vel, fwd); across = Vector3.Dot(vel, right);
            float bite = g * (0.55f + 1.25f * Mathf.Clamp01(tilt / 40)) * gear.grip * Mathf.Lerp(1, 0.7f, deep) * (1 - 0.3f * i.brake);
            skid = Mathf.Lerp(skid, Mathf.Abs(across), 1 - Mathf.Exp(-12 * dt));
            across = Mathf.MoveTowards(across, 0, bite * dt);
            float rub = g * normal.y * (0.032f / gear.glide + deep * 0.10f * (1.1f - gear.floats) * (1 - 0.5f * Mathf.Clamp01(vel.magnitude / 14))) + 0.35f * Mathf.Clamp01(tilt / 50) + i.brake * (2.2f + 4.2f * Mathf.Clamp01(speed / 6));
            float air = Mathf.Lerp(0.0056f, 0.0021f, i.tuck) / gear.glide;
            if (speed > speedLimit) air += 0.14f * (speed - speedLimit);
            rub += air * speed * speed;
            if (finished) rub += 4.5f + speed * 0.1f; // the long flat stop after the finish
            along = Mathf.MoveTowards(along, 0, rub * dt);
            if (i.push > 0 && along < 8 && !finished) along += i.push * 6 * dt;
            vel = fwd * along + right * across;
            carve = Mathf.Clamp01(tilt / 45) * Mathf.Clamp01(speed / 12);

            Move(dt, i);
        }

        // Your boots have weight: they follow your hands quickly, but never jump.
        void Follow(float dt, RideInput i)
        {
            Foot l = i.left, r = i.right;
            if (gear.board) { l.yaw = r.yaw = l.yaw + Turn(l.yaw, r.yaw) / 2; l.edge = r.edge = (l.edge + r.edge) / 2; l.lift = r.lift = 0; }
            else if (i.brake > 0) { l.yaw += 0.42f * i.brake; r.yaw -= 0.42f * i.brake; l.edge += 30 * i.brake; r.edge -= 30 * i.brake; }
            if (fresh) { L = l; R = r; fresh = false; hand = l.yaw + Turn(l.yaw, r.yaw) / 2; }
            float was = hand; Near(ref L, l, Quick(L, l, dt)); Near(ref R, r, Quick(R, r, dt)); hand = L.yaw + Turn(L.yaw, R.yaw) / 2;
            if (inAir) yaw += Turn(was, hand);
        }
        // Tiny shaking of a hand is smoothed away; a real movement is followed almost at once.
        float Quick(Foot a, Foot b, float dt) { float far = Mathf.Max(Mathf.Abs(Turn(a.yaw, b.yaw)) * Mathf.Rad2Deg, Mathf.Abs(a.edge - b.edge)); return 1 - Mathf.Exp(-(11 + 24 * Mathf.Clamp01(far / 14)) * Mathf.Sqrt(gear.quick) * dt); }
        static void Near(ref Foot a, Foot b, float k) { a.yaw += Turn(a.yaw, b.yaw) * k; a.edge = Mathf.Lerp(a.edge, Mathf.Clamp(b.edge, -65, 65), k); a.pitch = Mathf.Lerp(a.pitch, b.pitch, k); a.lift = Mathf.Lerp(a.lift, b.lift, k); a.x = Mathf.Lerp(a.x, b.x, k); a.z = Mathf.Lerp(a.z, b.z, k); }

        // ---------- rails ----------

        /// <summary>Sliding on a rail or a box. inAir is also true then: you are not on the snow.</summary>
        public bool grinding { get; private set; }
        public float grindTime;
        public event Action<RunPlan.Rail> OnRail; public event Action OffRail;
        RunPlan.Rail rail; float railAt, railWait, across; 

        // Coming down on a rail, close enough to its middle, with your speed along it.
        bool Catch(float yWas)
        {
            if (railWait > 0) return false; float easy = style == Style.BigAir ? 0.28f : 0.14f;
            foreach (var q in plan.rails)
            {
                if (pos.z < q.from.z - 1 || pos.z > q.to.z + 1) continue; var w = q.Where(pos); if (w.x < 0 || w.x > q.length - 0.4f || Mathf.Abs(w.y) > q.Half + easy) continue;
                float top = q.Top(w.x).y; if (yWas < top - 0.22f || pos.y > top + 0.04f || vel.y > 1.5f) continue; float v = vel.x * q.dir.x + vel.z * q.dir.z; if (v < 1) continue;
                rail = q; railAt = w.x; across = w.y; grinding = inAir = true; grindTime = 0; airTime = 0; spinSpeed = 0; vel = q.dir * v; pos.y = top; OnRail?.Invoke(q); return true;
            }
            return false;
        }

        void Grind(float dt, RideInput i)
        {
            const float g = 9.81f; grindTime += dt; float slope = rail.Slope(railAt), v = Vector3.Dot(vel, rail.dir), turned = Mathf.Atan2(rail.dir.x, rail.dir.z), sideways = Mathf.Abs(Mathf.Sin(Turn(turned, yaw)));
            v = Mathf.Max(0, v - (g * slope + g * (0.03f + 0.05f * sideways)) * dt); railAt += v * dt; across = Mathf.Lerp(across, 0, 1 - Mathf.Exp(-5 * dt));
            // Your boots choose how you slide: straight, or skis across the rail.
            if (i.feet) { bend *= Mathf.Exp(-3 * dt); yaw = hand + bend; } else yaw += Turn(yaw, turned + Mathf.Clamp(i.lean, -1, 1) * 1.5f) * Mathf.Min(1, 6 * dt);
            edge = i.feet ? (L.edge + R.edge) / 2 : 0; skid = carve = 0; normal = Vector3.up; vel = rail.dir * v; var p = rail.Top(railAt); pos = p + new Vector3(rail.dir.z, 0, -rail.dir.x) * across; vel.y = slope * v;
            bool tipped = Mathf.Abs(edge) > (style == Style.BigAir ? 58 : 40) && grindTime > 0.2f; if (railAt < rail.length && !i.pop && !tipped && v > 0.4f) return;
            // Off the end, off by a jump, or you tipped over the side.
            grinding = false; railWait = 0.6f; airTime = spin = grabTime = spinSpeed = 0; climb = vel.y; handAtTakeoff = hand; if (i.pop) vel.y = Mathf.Max(vel.y, 0) + 2.5f * gear.pop * (style == Style.BigAir ? 1.4f : 1); if (tipped || v <= 0.4f) { float s = tipped ? Mathf.Sign(edge) : 1; var off = new Vector3(rail.dir.z, 0, -rail.dir.x) * s; pos += off * (rail.Half + 0.2f); vel += off * 1.6f; }
            OffRail?.Invoke();
        }

        /// <summary>
        /// Two real skis. Each one glides easily along its length and holds sideways with its edge, as strong as it is tilted and loaded.
        /// Everything else comes from that by itself: carving, skidding, the snow plough, the hockey stop, standing across the hill.
        /// </summary>
        void Skis(float dt, RideInput i)
        {
            const float g = 9.81f;
            normal = plan.Normal(pos.x, pos.z); float speed = vel.magnitude, deep = plan.Deep(pos.x, pos.z), press = g * normal.y;
            // Weight: a lifted ski carries nothing, and in a turn you are pressed onto the outer ski.
            float a = 1 - Mountain.Smooth(0.02f, 0.07f, L.lift), b = 1 - Mountain.Smooth(0.02f, 0.07f, R.lift); if (a + b < 0.01f) a = b = 1; { float push = Mathf.Clamp(edge / 40, -1, 1) * Mathf.Clamp01(speed / 10) * 0.45f; a *= 1 + push; b *= 1 - push; } loadL = a / (a + b); loadR = 1 - loadL;
            edge = L.edge * loadL + R.edge * loadR; float tilt = Mathf.Abs(edge), flat = 1 - Mathf.Clamp01(tilt / 9);

            // The curved side of a tilted ski draws a circle by itself, but only when both skis tilt the same way (or one is lifted).
            bool together = L.edge * R.edge > 0 || loadL < 0.1f || loadR < 0.1f;
            if (together && tilt > 3)
            {
                float ahead = Mathf.Abs(Vector3.Dot(vel, Forward)), circle = ahead / (gear.radius * Mathf.Cos(edge * Mathf.Deg2Rad)) * Mathf.Min(1, tilt / 14), hold = press * Grip(tilt, deep) / Mathf.Max(speed, 1.5f);
                bend += Mathf.Sign(edge) * Mathf.Min(circle, Mathf.Min(hold, 1.9f)) * dt;
            }
            bend = Mathf.Clamp(bend * Mathf.Exp(-(0.5f + 2.5f * flat) * dt), -0.9f, 0.9f); yaw = hand + bend;

            vel += (Vector3.down * g + normal * press) * dt;
            slipL = Ski(L, FootYaw(true), loadL, press, deep, dt); slipR = Ski(R, FootYaw(false), loadR, press, deep, dt);
            skid = Mathf.Lerp(skid, slipL * loadL + slipR * loadR, 1 - Mathf.Exp(-12 * dt)); carve = Mathf.Clamp01((Mathf.Abs(L.edge) * loadL + Mathf.Abs(R.edge) * loadR) / 45) * Mathf.Clamp01(speed / 12);
            float cross = Turn(R.yaw, L.yaw); Plough = Mathf.Clamp01(cross / 0.6f);

            // Air, comfort limit, and the long flat stop after the arch.
            speed = vel.magnitude; float air = Mathf.Lerp(0.0056f, 0.0021f, i.tuck) / gear.glide; if (speed > speedLimit) air += 0.14f * (speed - speedLimit);
            float slow = air * speed * speed + (gear.board ? i.brake * (2.2f + 4.2f * Mathf.Clamp01(speed / 6)) : 0) + (finished ? 4.5f + speed * 0.1f : 0); vel = Vector3.MoveTowards(vel, Vector3.zero, slow * dt);
            if (i.push > 0 && speed < 5) vel += Vector3.ProjectOnPlane(Forward, normal).normalized * (i.push * 4.2f * dt);
            if (style == Style.Real && speed > 7 && !gear.board) { if (cross > 1.45f) { Fall("SKIS CROSSED"); return; } if (cross < -1.6f) { Fall("LEGS TOO FAR APART"); return; } }
            Move(dt, i);
        }

        /// <summary>Sideways hold of an edge, as a part of your weight.</summary>
        float Grip(float good, float deep) => ((style == Style.BigAir ? 0.55f : 0.40f) + 0.95f * Mathf.Clamp01(good / 38)) * gear.grip * Mathf.Lerp(1, 0.7f, deep);

        float Ski(Foot f, float where, float load, float press, float deep, float dt)
        {
            if (load <= 0.001f) return 0; var fwd = Vector3.ProjectOnPlane(new Vector3(Mathf.Sin(where), 0, Mathf.Cos(where)), normal).normalized; var side = Vector3.Cross(normal, fwd);
            // The edge only bites when the ski is tilted against the way it slides. Tilted the other way it lets go.
            float slip = Vector3.Dot(vel, side), good = Mathf.Abs(slip) < 0.2f ? Mathf.Abs(f.edge) : -Mathf.Sign(slip) * f.edge; if (good > -8) good += 11 * Mathf.Clamp01((Mathf.Abs(slip) - 0.2f) / 1.5f); /* legs tip a sliding ski against the slide by themselves */ float mu = good >= 0 ? Grip(good, deep) : Mathf.Lerp(Grip(0, deep), 0.22f, Mathf.Clamp01(-good / 30)), most = mu * press * load * dt;
            vel -= side * Mathf.Clamp(slip, -most, most);
            float rub = (press * (0.032f / gear.glide + deep * 0.10f * (1.1f - gear.floats) * (1 - 0.5f * Mathf.Clamp01(vel.magnitude / 14))) + 0.35f * Mathf.Clamp01(Mathf.Abs(f.edge) / 50)) * load * dt, along = Vector3.Dot(vel, fwd); vel -= fwd * Mathf.Clamp(along, -rub, rub);
            return Mathf.Abs(slip);
        }

        // Over the snow, or off it.
        void Move(float dt, RideInput i)
        {
            const float g = 9.81f; float y0 = pos.y;
            var to = pos + vel * dt;
            float ground = plan.Height(to.x, to.z), wanted = (ground - y0) / dt;
            if (!settled) { y0 = plan.Height(pos.x, pos.z); climb = wanted = (ground - y0) / dt; settled = true; }
            bool edgeOfJump = climb - wanted > (g + 9) * dt + 0.9f; // the snow drops away faster than legs can follow
            if (i.pop || edgeOfJump)
            {
                inAir = true; airTime = spin = grabTime = spinSpeed = 0; handAtTakeoff = hand;
                vel.y = Mathf.Max(climb, vel.y);
                if (style == Style.BigAir && edgeOfJump) vel.y += 1.3f;
                // The small ramp before a rail sends you along the rail, not over it.
                foreach (var q in plan.rails) { if (Mathf.Abs(pos.z - q.from.z) > 3) continue; var w = q.Where(pos); if (w.x > -1.4f && w.x < 0.6f && Mathf.Abs(w.y) < 1) { float s = q.Slope(0.2f) * new Vector2(vel.x, vel.z).magnitude; vel.y = s; } }
                if (i.pop) vel.y += 2.3f * gear.pop * (style == Style.BigAir ? 1.45f : 1);
                pos += vel * dt; pos.y = Mathf.Max(pos.y, ground);
                TookOff?.Invoke(vel.y);
                return;
            }
            climb = Mathf.Lerp(climb, wanted, 0.5f);
            to.y = ground; pos = to;
        }

        void Air(float dt, RideInput i)
        {
            bool easy = style == Style.BigAir;
            float g = easy ? 7.2f : 9.81f, most = (easy ? 7.0f : 5.2f) * Mathf.Lerp(0.8f, 1.15f, gear.quick - 0.3f);
            airTime += dt; if (i.feet) i.lean = Mathf.Clamp(Turn(handAtTakeoff, hand) / 0.7f, -1, 1); // twist your boots in the air to spin
            if (i.grab) grabTime += dt;
            vel.y -= g * dt;
            vel -= vel * (Mathf.Lerp(0.0045f, 0.002f, i.tuck) * vel.magnitude * dt);
            float want = Mathf.Abs(i.lean) > 0.22f ? i.lean * most : 0;
            spinSpeed = Mathf.Lerp(spinSpeed, want, 1 - Mathf.Exp(-(want == 0 ? 3.5f : 5) * dt));
            // Looking for the landing: standing straight lines the gear up with the way you fly.
            if (want == 0 && vel.y < 1.5f)
            {
                float off = Turn(yaw, Mathf.Atan2(vel.x, vel.z)); if (Mathf.Abs(off) > Mathf.PI / 2) off -= Mathf.Sign(off) * Mathf.PI;
                float k = off * Mathf.Min(1, (easy ? 5 : 2.2f) * dt); yaw += k; spin += k;
            }
            yaw += spinSpeed * dt; spin += spinSpeed * dt;
            edge = Mathf.Lerp(edge, 0, 4 * dt); skid = 0; carve = 0;
            float yWas = pos.y; pos += vel * dt; railWait -= dt; if (Catch(yWas)) return;
            float ground = plan.Height(pos.x, pos.z);
            if (pos.y > ground) return;

            pos.y = ground; inAir = false;
            normal = Mountain.Normal(pos.x, pos.z);
            float impact = Mathf.Max(0, -Vector3.Dot(vel, normal));
            float wrong = Mathf.Abs(Turn(yaw, Mathf.Atan2(vel.x, vel.z))) * Mathf.Rad2Deg;
            if (wrong > 90) { wrong = 180 - wrong; yaw += Mathf.PI; backwards = !backwards; } // landed backwards: fine if it is straight
            yaw = Mathf.Repeat(yaw + Mathf.PI, 2 * Mathf.PI) - Mathf.PI;
            if (i.feet) { bend = Mathf.Clamp(Turn(hand, yaw), -0.9f, 0.9f); yaw = hand + bend; }
            float flatSpeed = new Vector2(vel.x, vel.z).magnitude;
            vel = Vector3.ProjectOnPlane(vel, normal); climb = vel.y;
            Landed?.Invoke(impact);
            if (flatSpeed > 4 && (airTime > 0.35f || impact > 3) && wrong > (easy ? 62 : 42)) { Fall("LANDED SIDEWAYS"); return; }
            if (impact > (easy ? 17 : 10.5f)) { Fall("LANDED TOO HARD"); return; }
            if (airTime > 0.35f) Trick?.Invoke(airTime, Mathf.Abs(spin) * Mathf.Rad2Deg, grabTime);
        }

        void Crash()
        {
            if (inAir && pos.y - Mountain.Height(pos.x, pos.z) > 5) return;
            if (grinding) return;
            if (!plan.Hit(pos, 0.28f, out var away)) return;
            pos += away; if (!inAir) pos.y = plan.Height(pos.x, pos.z);
            if (Speed > 3.5f) Fall("CRASH!"); else vel = Vector3.ProjectOnPlane(vel, away.normalized) * 0.5f;
        }

        // Far away from the run, deep snow and the hill gently bring you back.
        void Borders(float dt)
        {
            if (grinding) return;
            float where = pos.x - Mountain.Center(pos.z), edge = Nets.Edge(pos.z); int s = where < 0 ? -1 : 1; float over = Mathf.Abs(where) - edge + 0.3f;
            if (over > 0 && over < 1.6f && vel.x * s > 0 && pos.y - Mountain.Height(pos.x, pos.z) < Nets.High && Nets.At(pos.z, s))
            {
                // The net gives a little, and holds you.
                float hit = vel.x * s; pos.x -= s * over; vel.x = -s * hit * 0.1f; vel.z *= 1 - Mathf.Clamp01(hit / 12) * 0.5f; if (hit > 5) Fall("THE NET CAUGHT YOU");
            }
            float u = pos.x - Mountain.Center(pos.z), far = Mathf.Abs(u) - Mountain.HalfWidth(pos.z) - 45;
            if (far > 0) { vel.x -= Mathf.Sign(u) * Mathf.Min(far, 12) * 1.4f * dt; if (far > 30) { pos.x -= Mathf.Sign(u) * (far - 30); vel.x *= 0.5f; } }
            if (pos.z < -6) { pos.z = -6; vel.z = Mathf.Max(0, vel.z); }
            if (pos.z > Mountain.Finish + 75) { pos.z = Mountain.Finish + 75; vel = Vector3.zero; }
            if (!inAir) pos.y = plan.Height(pos.x, pos.z);
        }

        public void Fall(string why)
        {
            if (down) return;
            down = true; downTime = 0; inAir = grinding = false; vel *= 0.55f; edge = 0;
            Fell?.Invoke(why);
        }

        void Down(float dt)
        {
            downTime += dt; carve = skid = 0;
            vel *= Mathf.Exp(-2.6f * dt); vel.y = 0;
            pos += vel * dt; pos.y = plan.Height(pos.x, pos.z);
            plan.Hit(pos, 0.3f, out var away); pos += away;
            if (downTime < 2.4f) return;
            // Back on your feet, on the run, looking down the hill.
            float z = Mathf.Min(pos.z, Mountain.Finish + 40), w = Mountain.HalfWidth(z) * 0.6f;
            Place(Mathf.Clamp(pos.x - Mountain.Center(z), -w, w), z);
            for (int k = 0; k < 8 && plan.Hit(pos, 1.2f, out _); k++) pos.x += pos.x > Mountain.Center(z) ? -1.5f : 1.5f;
            pos.y = plan.Height(pos.x, pos.z);
            GotUp?.Invoke();
        }
    }
}
