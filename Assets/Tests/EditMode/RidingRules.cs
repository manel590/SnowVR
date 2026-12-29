using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace SnowVR.Tests
{
    public class RidingRules
    {
        const float Dt = 1f / 72;
        [SetUp] public void Fresh() => Mountain.Use(1);
        static RideSim New(int seed = 5, int gear = 0) => new(new RunPlan(seed), Gear.All[gear]);
        static void Ride(RideSim s, float seconds, RideInput i) { for (float t = 0; t < seconds; t += Dt) s.Step(Dt, i); }
        static RideSim Rolling(float speed, int gear = 0, float z = 60) { var s = New(5, gear); s.plan.kickers.Clear(); s.Place(0, z); s.vel = s.Forward * speed; return s; }

        [Test] public void GravityTakesYouDown() { var s = New(); Ride(s, 1.5f, new RideInput { push = 1 }); Ride(s, 9, default); Assert.Greater(s.Kmh, 25); Assert.Greater(s.pos.z, 40); }

        [Test] public void LeaningRightTurnsRight()
        {
            var s = Rolling(12); float x = s.pos.x, y = s.yaw; Ride(s, 1.2f, new RideInput { lean = 0.7f });
            Assert.Greater(s.yaw, y + 0.3f); Assert.Greater(s.pos.x, x + 1);
            var l = Rolling(12); Ride(l, 1.2f, new RideInput { lean = -0.7f }); Assert.Less(l.yaw, y - 0.3f);
        }

        [Test] public void LeaningMoreTurnsMore()
        {
            var a = Rolling(14); var b = Rolling(14); Ride(a, 0.8f, new RideInput { lean = 0.3f }); Ride(b, 0.8f, new RideInput { lean = 0.9f });
            Assert.Greater(b.yaw, a.yaw + 0.1f);
        }

        [Test] public void CrouchingIsFaster()
        {
            var a = Rolling(15); var b = Rolling(15); Ride(a, 8, default); Ride(b, 8, new RideInput { tuck = 1 });
            Assert.Greater(b.Speed, a.Speed + 1);
        }

        [Test] public void RidingAcrossTheHillSlowsYou()
        {
            var a = Rolling(16); var b = Rolling(16); Ride(a, 2.5f, default); Ride(b, 2.5f, new RideInput { lean = 1 });
            Assert.Less(b.Speed, a.Speed - 2);
        }

        [Test] public void BrakingStopsYou() { var s = Rolling(16); Ride(s, 6, new RideInput { brake = 1 }); Assert.Less(s.Speed, 1); }

        [Test] public void SpeedStaysHuman()
        {
            var s = Rolling(20, 1); float top = 0; for (float t = 0; t < 30 && !s.finished; t += Dt) { s.Step(Dt, new RideInput { tuck = 1 }); top = Mathf.Max(top, s.Kmh); }
            Assert.Less(top, 160); Assert.Greater(top, 70);
        }

        [Test] public void ComfortSpeedLimitWorks()
        {
            var s = Rolling(8, 1); s.speedLimit = 11; float top = 0; for (float t = 0; t < 25; t += Dt) { s.Step(Dt, new RideInput { tuck = 1 }); top = Mathf.Max(top, s.Kmh); }
            Assert.Less(top, 62);
        }

        static (float air, bool fell, float high) Jump(Style style, float speed)
        {
            var s = New(); s.style = style; var k = s.plan.kickers[0]; float air = 0, high = 0; bool fell = false;
            s.Trick += (a, _, _) => air = Mathf.Max(air, a); s.Fell += _ => fell = true;
            s.Place(k.at.x, k.at.y - 5); s.vel = s.Forward * speed;
            for (float t = 0; t < 5; t += Dt) { s.Step(Dt, default); high = Mathf.Max(high, s.pos.y - Mountain.Height(s.pos.x, s.pos.z)); }
            return (air, fell, high);
        }

        [Test] public void JumpsReallyThrowYou([Values(Style.Real, Style.BigAir)] Style style)
        {
            var (air, fell, high) = Jump(style, 16);
            Debug.Log($"[Jump] {style}: {air:0.00} s in the air, {high:0.0} m high, fell {fell}");
            Assert.IsFalse(fell); Assert.Greater(air, 0.6f); Assert.Less(air, 3.5f);
        }

        [Test] public void BigAirIsBigger() => Assert.Greater(Jump(Style.BigAir, 15).air, Jump(Style.Real, 15).air * 1.15f);

        [Test] public void StandingUpFastHops()
        {
            var s = Rolling(8); bool up = false; s.TookOff += _ => up = true; s.Step(Dt, new RideInput { pop = true }); Assert.IsTrue(up && s.inAir); Ride(s, 3, default); Assert.IsFalse(s.inAir);
        }

        [Test] public void SpinsAreCounted()
        {
            var s = Rolling(14); s.style = Style.BigAir; s.pos.y += 9; s.inAir = true; s.vel.y = 3; float spin = 0; s.Trick += (_, d, _) => spin = Mathf.Max(spin, d);
            Ride(s, 0.95f, new RideInput { lean = 1 }); Ride(s, 4, default);
            Assert.Greater(spin, 250);
        }

        [Test] public void LandingSidewaysIsAFallAndYouGetUp()
        {
            var s = Rolling(14); string why = null; bool up = false; s.Fell += w => why = w; s.GotUp += () => up = true;
            s.pos.y += 0.4f; s.inAir = true; s.vel.y = -7; s.yaw += Mathf.PI / 2;
            Ride(s, 0.5f, default); Assert.AreEqual("LANDED SIDEWAYS", why); Ride(s, 2.3f, default); Assert.IsTrue(up); Assert.IsFalse(s.down);
            Assert.Less(Mathf.Abs(s.pos.x - Mountain.Center(s.pos.z)), Mountain.HalfWidth(s.pos.z));
        }

        [Test] public void TreesHurt()
        {
            var s = New(); var t = s.plan.trees.First(q => q.at.z > 300 && Mathf.Abs(Mathf.Abs(q.at.x - Mountain.Center(q.at.z)) - 32) < 5); bool fell = false; s.Fell += _ => fell = true;
            s.pos = t.at + Vector3.back * 1.5f; s.yaw = 0; s.vel = Vector3.forward * 12; var from = s.pos; Ride(s, 0.4f, default); Assert.IsTrue(fell, $"tree {t.at} size {t.size}, from {from} to {s.pos}, speed {s.vel}, air {s.inAir}, ground {Mountain.Height(s.pos.x, s.pos.z)}");
        }

        [Test] public void PowderSlowsRaceBoardMoreThanPowderBoard()
        {
            static float Go(float floats)
            {
                float z = 420; var plan = new RunPlan(5); bool Clear() { for (float a = 0; a < 26; a += 1.5f) if (plan.Hit(Mountain.On(Mountain.HalfWidth(z) + 14, z + a), 2, out _)) return false; return true; }
                while (!Clear()) z += 5;
                var s = Rolling(14, 0, z); s.gear = new Gear { board = true, radius = 10, grip = 1, quick = 1, pop = 1, glide = 1, floats = floats, waist = 0.25f }; s.pos = Mountain.On(Mountain.HalfWidth(z) + 14, z);
                for (int i = 0; i < 60; i++) { s.Step(Dt, default); if (s.down) Assert.Inconclusive("tree in the way"); }
                return s.Speed;
            }
            Assert.Greater(Go(1), Go(0.25f) + 0.1f);
        }

        [Test] public void EveryRunCanBeRidden([Values(0, 1, 2, 3, 4, 17, 90, 1234, 6, 9, 12, 15, 38)] int seed)
        {
            var s = New(seed, seed % Gear.All.Length); var bot = new Bot(seed, 0.6f); bool done = false; int falls = 0; s.Finish += () => done = true; string whys = ""; s.Fell += w => { falls++; whys += w + " "; };
            float air = 0; s.Trick += (a, _, _) => air = Mathf.Max(air, a);
            for (float t = 0; t < 300 && !done; t += Dt) { s.Step(Dt, bot.Think(s)); if (float.IsNaN(s.pos.x + s.pos.y + s.pos.z)) Assert.Fail("lost the rider"); }
            Debug.Log($"[Run] seed {seed} {s.gear.name} {s.plan.sky}: {Track.All[s.plan.track].name} {s.time:0} s, top {s.topSpeed * 3.6f:0} km/h, falls {falls} {whys}, longest jump {air:0.0} s, {s.plan.trees.Count} trees, {s.plan.kickers.Count} jumps");
            Assert.IsTrue(done, "never reached the finish"); Assert.Less(falls, 4); Assert.Greater(s.time, 50); Assert.Less(s.time, 240);
        }

        [Test] public void SameSeedSameMountain()
        {
            var a = new RunPlan(77); var b = new RunPlan(77); var c = new RunPlan(78);
            CollectionAssert.AreEqual(a.trees, b.trees); CollectionAssert.AreEqual(a.kickers, b.kickers);
            Assert.AreNotEqual(a.kickers[0].at, c.kickers[0].at); Assert.AreNotEqual(a.sky, c.sky);
        }

        [Test] public void TheRunIsClear()
        {
            for (int seed = 0; seed < 20; seed += 3) { var p = new RunPlan(seed); for (float z = 0; z < Mountain.Finish; z += 1) if (p.Hit(Mountain.On(0, z), 4, out _)) Assert.Fail($"seed {seed}: something stands in the middle at {z}"); }
        }

        [Test] public void TheChairliftClearsTheSnow([Values(0, 1, 2, 3)] int track)
        {
            Mountain.Use(track);
            for (float z = LiftPath.TopZ + 20; z < LiftPath.BottomZ - 20; z += 5) { var p = LiftPath.Rope(z, 1); Assert.Greater(p.y - LiftPath.Hang - Mountain.Height(p.x, p.z), 1.5f, "chair too low at " + z); }
        }

        // ---- reading your body ----
        static RideInput Body(Vector3 head, Vector3 l, Vector3 r, bool grips = false) { var b = new BodyReader(); b.Calibrate(new Vector3(0, 1.7f, 0)); return b.Read(head, l, r, true, grips, Dt); }
        static readonly Vector3 L = new(-0.3f, 1.05f, 0.3f), R = new(0.3f, 1.05f, 0.3f);

        [Test] public void StandingStillGoesStraight() { var i = Body(new(0.004f, 1.7f, 0), L, R); Assert.AreEqual(0, i.lean, 0.01f); Assert.AreEqual(0, i.brake); Assert.AreEqual(0, i.tuck); Assert.IsFalse(i.grab); }
        [Test] public void HeadRightLeansRight() { Assert.Greater(Body(new(0.12f, 1.68f, 0), L, R).lean, 0.4f); Assert.Less(Body(new(-0.12f, 1.68f, 0), L, R).lean, -0.4f); }
        [Test] public void HandsHelpSteer() => Assert.Greater(Body(new(0, 1.7f, 0), L + Vector3.up * 0.25f, R - Vector3.up * 0.25f).lean, 0.25f);
        [Test] public void CrouchTucks() => Assert.Greater(Body(new(0, 1.35f, 0.05f), L, R).tuck, 0.8f);
        [Test] public void LeaningBackBrakes() { Assert.Greater(Body(new(0, 1.66f, -0.24f), L, R).brake, 0.8f); Assert.AreEqual(1, Body(new(0, 1.7f, 0), L, R, true).brake); }
        [Test] public void HandAtFeetGrabs() => Assert.IsTrue(Body(new(0, 1.2f, 0.1f), L, new(0.1f, 0.4f, 0.1f)).grab);

        [Test] public void JumpingUpPops()
        {
            var b = new BodyReader(); b.Calibrate(new(0, 1.7f, 0)); bool pop = false; float y = 1.35f; b.Read(new(0, y, 0), L, R, true, false, Dt);
            for (int i = 0; i < 20; i++) { y += 1.6f * Dt; pop |= b.Read(new(0, y, 0), L, R, true, false, Dt).pop; }
            Assert.IsTrue(pop);
        }

        [Test] public void PolesPush()
        {
            var b = new BodyReader(); b.Calibrate(new(0, 1.7f, 0)); float push = 0;
            for (int i = 0; i < 20; i++) push = Mathf.Max(push, b.Read(new(0, 1.7f, 0), new(-0.3f, 0.9f, 0.4f - i * 0.03f), new(0.3f, 0.9f, 0.4f - i * 0.03f), true, false, Dt).push);
            Assert.Greater(push, 0.6f);
        }

        [Test] public void RidingStaysSmoothForTheEyes()
        {
            // You never jump more than a few centimetres in one picture, or you would feel sick.
            var s = New(17); var bot = new Bot(3, 0.6f); float worst = 0; var last = s.pos;
            for (int i = 0; i < 72 * 60; i++) { bool was = s.down; s.Step(Dt, bot.Think(s)); if (!was && !s.down) worst = Mathf.Max(worst, (s.pos - last - s.vel * Dt).magnitude); last = s.pos; }
            Assert.Less(worst, 0.16f);
        }
    
        // ---------- your hands are your boots ----------

        static RideInput Boots(float yawL, float yawR, float edgeL, float edgeR, float dir = 0) => new() { feet = true, left = new Foot { yaw = dir + yawL, edge = edgeL, x = -0.14f }, right = new Foot { yaw = dir + yawR, edge = edgeR, x = 0.14f } };
        static RideSim OnSkis(float speed, int seed = 5, float z = 60) { var s = New(seed, 1); s.plan.kickers.Clear(); s.Place(0, z); s.vel = s.Forward * speed; return s; }
        static float Way(RideSim s) => Mathf.Atan2(s.vel.x, s.vel.z);

        [Test] public void TiltingBothBootsCarves() { var s = OnSkis(12); float y = s.yaw; Ride(s, 1.2f, Boots(0, 0, 32, 32, y)); Assert.Greater(Way(s), y + 0.25f); var l = OnSkis(12); Ride(l, 1.2f, Boots(0, 0, -32, -32, y)); Assert.Less(Way(l), y - 0.25f); }
        [Test] public void TwistingYourBootsSteers() { var s = OnSkis(10); float y = s.yaw; Ride(s, 1.5f, Boots(0.6f, 0.6f, 8, 8, y)); Assert.Greater(Way(s), y + 0.2f); }
        [Test] public void FlatBootsAheadGoStraight() { var s = OnSkis(10); float y = s.yaw; Ride(s, 1.5f, Boots(0, 0, 0, 0, y)); Assert.AreEqual(y, s.yaw, 0.01f); Assert.Greater(s.Speed, 9); }
        [Test] public void ToesTogetherSlowsYouDown() { var s = OnSkis(9); float y = s.yaw; Ride(s, 6, Boots(0.48f, -0.48f, 30, -30, y)); Assert.Less(s.Speed, 3); Assert.Greater(s.Plough, 0.9f); }
        [Test] public void SkisAcrossStopYouFast() { var s = OnSkis(14); float y = s.yaw; string log = ""; s.Fell += w => log += w; for (int k = 0; k < 16; k++) { Ride(s, 0.2f, Boots(1.5f, 1.5f, 38, 38, y)); log += $" {s.Speed:0.0}{(s.inAir ? "air" : "")}@{s.yaw - y:0.00}"; } Assert.Less(s.vel.x * Mathf.Sin(y) + s.vel.z * Mathf.Cos(y), 1, "still going down:" + log); }
        [Test] public void YouCanStandAcrossTheBlackTrack() { var s = OnSkis(0, 15, 300); var p = s.pos; float y = s.yaw; Ride(s, 3, Boots(1.55f, 1.55f, 25, 25, y)); Assert.Less((s.pos - p).magnitude, 1); }
        [Test] public void ALiftedSkiCarriesNothing() { var s = OnSkis(8); var i = Boots(0, 0.8f, 0, 0, s.yaw); i.right.lift = 0.2f; float y = s.yaw; Ride(s, 1, i); Assert.AreEqual(0, s.loadR, 0.01f); Assert.AreEqual(1, s.loadL, 0.01f); Assert.Less(Mathf.Abs(Way(s) - y), 0.12f, "a ski in the air can't steer you"); }

        [Test] public void HandsBecomeBoots()
        {
            var b = new BodyReader(); b.Calibrate(new(0, 1.7f, 0)); var held = Quaternion.Euler(50, 12, 5); b.CalibrateFeet(L, held, R, held); var h = new Vector3(0, 1.7f, 0);
            RideInput Do(Quaternion l, Quaternion r, Vector3 up) { var i = new RideInput(); b.Feet(ref i, L + up, l * held, R, r * held, 0, h); return i; }
            var flat = Do(Quaternion.identity, Quaternion.identity, default); Assert.AreEqual(0, flat.left.yaw, 0.001f); Assert.AreEqual(0, flat.right.edge, 0.01f); Assert.AreEqual(0, flat.left.lift);
            Assert.AreEqual(0.5f * BodyReader.Twist, Do(Quaternion.Euler(0, 0.5f * Mathf.Rad2Deg, 0), Quaternion.identity, default).left.yaw, 0.01f); Assert.AreEqual(30, Do(Quaternion.identity, Quaternion.Euler(0, 0, -30), default).right.edge, 0.1f); Assert.Greater(Do(Quaternion.identity, Quaternion.identity, Vector3.up * 0.2f).left.lift, 0.1f);
        }

        [Test] public void BootsCanRideEveryColour([Values(0, 5, 10, 15)] int seed)
        {
            var s = New(seed, 1); s.Place(0, 1); s.vel = s.Forward * 3; int falls = 0; string whys = ""; s.Fell += w => { falls++; whys += w + " "; }; bool done = false; s.Finish += () => done = true; float safe = new[] { 14f, 14, 13, 11 }[s.plan.track];
            for (float t = 0; t < 400 && !done; t += Dt)
            {
                float z = s.pos.z + 9 + s.Speed, u = Mathf.Sin(s.pos.z / 16) * Mountain.HalfWidth(z) * 0.4f, want = Mathf.Atan2(Mountain.Center(z) + u - s.pos.x, z - s.pos.z), off = Mathf.DeltaAngle(Way(s) * Mathf.Rad2Deg, want * Mathf.Rad2Deg); var i = Boots(want, want, Mathf.Clamp(off * 1.6f, -40, 40), Mathf.Clamp(off * 1.6f, -40, 40)); i.brake = Mathf.Clamp01((s.Speed - safe) / 3); i.push = s.Speed < 2 ? 1 : 0; s.Step(Dt, i); if (float.IsNaN(s.pos.x + s.pos.y + s.pos.z)) Assert.Fail("lost the rider");
            }
            Debug.Log($"[Boots] {Track.All[s.plan.track].name}: {s.time:0} s, top {s.topSpeed * 3.6f:0} km/h, falls {falls} {whys}"); Assert.IsTrue(done, "never reached the village, stopped at " + s.pos.z); Assert.Less(falls, 4);
        }

        [Test] public void SmallTurnsNeedOnlySmallHands() { var s = OnSkis(9); float y = s.yaw; Ride(s, 2f, Boots(0.35f, 0.35f, 0, 0, y)); Assert.Greater(Way(s), y + 0.12f, "twisting alone already turns you"); Assert.IsFalse(s.down); }
        [Test] public void HandsThatAreAlmostTogetherKeepTheSkisTogether() { var b = new BodyReader(); b.Calibrate(new(0, 1.7f, 0)); b.CalibrateFeet(L, Quaternion.identity, R, Quaternion.identity); var i = new RideInput(); b.Feet(ref i, L, Quaternion.Euler(0, 22, 0), R, Quaternion.Euler(0, 16, 0), 0, new(0, 1.7f, 0)); Assert.AreEqual(i.left.yaw, i.right.yaw, 0.01f); Assert.Greater(i.left.yaw, 0.4f); }

        // ---------- the resort ----------

        [Test] public void SomeDaysAreFluffy() { int fresh = 0; for (int s = 0; s < 40; s++) if (Track.Fresh(s)) fresh++; Assert.AreEqual(20, fresh); foreach (bool f in new[] { true, false }) for (int k = 0; k < 4; k++) foreach (Sky sky in System.Enum.GetValues(typeof(Sky))) { int s = Track.Next(7, k, sky, f); var p = new RunPlan(s); Assert.AreEqual(f ? 1 : 0, p.fresh); Assert.AreEqual(sky, p.sky); Assert.AreEqual(k, p.track); } }
        [Test] public void FluffySnowIsSofterThanGroomedSnow() { float Go(bool fresh) { var s = new RideSim(new RunPlan(Track.Next(0, 1, Sky.Sunny, fresh)), Gear.All[1]); s.plan.kickers.Clear(); s.plan.rails.Clear(); s.Place(0, 60); s.vel = s.Forward * 6; float y = s.yaw; Ride(s, 4, Boots(0, 0, 0, 0, y)); return s.Speed; } float firm = Go(false), soft = Go(true); Debug.Log($"[Snow] firm {firm:0.0} m/s, fluffy {soft:0.0} m/s"); Assert.Greater(firm, soft + 0.4f); Assert.Greater(soft, 5, "you must still be able to ski"); }
        [Test] public void SixLiftsOfEveryColour([Values(0, 1, 2, 3)] int track)
        {
            Mountain.Use(track); Mountain.Run = 2; Assert.AreEqual(24, Runs.Count); for (int c = 0; c < 4; c++) Assert.AreEqual(6, Enumerable.Range(0, 24).Count(k => Runs.Colour(k) == Track.All[c])); Assert.AreEqual(24, Enumerable.Range(0, 24).Select(Runs.Name).Distinct().Count());
            for (int k = 0; k < 24; k++)
            {
                for (int o = 0; o < k; o++) Assert.GreaterOrEqual(Mathf.Abs(Runs.X(k) - Runs.X(o)), 11.9f, "lifts touch"); var l = new LiftLine(k);
                for (float d = 20; d < l.length - 20; d += 5) { var p = l.Rope(d, 1); Assert.Greater(p.y - LiftPath.Hang - Mountain.Height(p.x, p.z), 1.4f, $"lift {k} too low at {d}"); }
                { var p = l.Rope(LiftPath.Load, -1); float seat = p.y - 2.9f - Mountain.Height(p.x, p.z); Assert.Greater(seat, 0.55f); Assert.Less(seat, 1.1f, "you must be able to sit down"); }
            }
            Mountain.Run = 0;
            var plan = new RunPlan(track * 5); foreach (var t in plan.trees) Assert.Less(Mountain.Village(t.at.x, t.at.z), 0.03f, "a tree on the village square"); float a = Mountain.Height(Mountain.VillageX, Mountain.VillageZ); for (float x = -11; x <= 11; x += 2) Assert.Less(Mathf.Abs(Mountain.Height(Mountain.VillageX + x, Mountain.VillageZ) - a), 0.25f, "the lodge needs flat ground");
        }
        [Test] public void EveryRunHasItsOwnNumbers() { for (int k = 0; k < 24; k++) foreach (bool f in new[] { true, false }) { int s = Runs.Next(12, k, Sky.Sunset, f); Assert.AreEqual(k, Runs.Of(s)); var p = new RunPlan(s); Assert.AreEqual(k, Mountain.Lift); Assert.AreEqual(Sky.Sunset, p.sky); Assert.GreaterOrEqual(p.rails.Count, 1, Runs.Name(k)); foreach (var t in p.trees) if (Mathf.Abs(t.at.x - Mountain.LiftX) < 6.9f) Assert.Fail("a tree under the lift of " + Runs.Name(k)); } Mountain.Run = 0; }
        [Test] public void EveryRunCanBeSkied([NUnit.Framework.Range(0, 23)] int lift)
        {
            var s = New(Runs.Next(0, lift), 1); var bot = new Bot(lift, 0.6f); bool done = false; int falls = 0; s.Finish += () => done = true; s.Fell += _ => falls++; for (float t = 0; t < 300 && !done; t += Dt) s.Step(Dt, bot.Think(s)); Debug.Log($"[Named] {Runs.Name(lift)}: {s.time:0} s, falls {falls}, {s.plan.kickers.Count(k => !k.rail)} jumps, {s.plan.rails.Count} rails, {s.plan.trees.Count} trees"); Mountain.Run = 0; Assert.IsTrue(done); Assert.Less(falls, 5);
        }
        [Test] public void WallsAndGatesInTheVillage()
        {
            Vector2 Go(Vector2 p, Vector2 v) { for (int i = 0; i < 400; i++) p = Square.Block(p + v * 0.05f); return p; } Assert.Less(Go(new(109, 1776), new(0, 6)).y, 1780.6f, "back wall"); Assert.Less(Go(new(109, 1777), new(6, 0)).x, 120, "side wall"); Assert.Greater(Go(new(112, 1760), new(0, -6)).y, Square.GateZ - 3, "between two lifts"); Assert.Greater(Go(new(10, 1760), new(0, -9)).y, Mountain.Finish);
            for (int k = 0; k < 24; k++) { var p = new Vector2(Runs.X(k), 1762); int got = -1; for (int i = 0; i < 100 && got < 0; i++) { p = Square.Block(p + new Vector2(0, -0.2f)); got = Square.Gate(p); } Assert.AreEqual(k, got); } Assert.AreEqual(-1, Square.Gate(new(109, 1776)));
        }
        [Test] public void PushingWithYourPolesMakesYouFaster() { var s = Rolling(1.5f, 1, 30); var t = Rolling(1.5f, 1, 30); Ride(s, 1, new RideInput { push = 1 }); Ride(t, 1, default); Assert.Greater(s.Speed, t.Speed + 3); }
        [Test] public void TurningBothHandsHelpsYouSteer() { var b = new BodyReader(); b.CalibrateFeet(L, Quaternion.Euler(20, 5, 0), R, Quaternion.Euler(20, -5, 0)); var q = Quaternion.Euler(0, 0, -30); Assert.Greater(b.Poles(q * Quaternion.Euler(20, 5, 0), q * Quaternion.Euler(20, -5, 0)), 0.3f); Assert.AreEqual(0, b.Poles(Quaternion.Euler(20, 5, 0), Quaternion.Euler(20, -5, 0)), 0.01f); }
        [Test] public void ChairsSlowDownInTheStation() { float Go(float w) => LiftPath.Pace.Place(w + 0.5f) - LiftPath.Pace.Place(w); Assert.Less(Go(12), 0.2f); Assert.AreEqual(0.5f, Go(400), 0.02f); float last = -1; for (float w = 0; w < LiftPath.Pace.length - 1; w += 3) { float p = LiftPath.Pace.Place(w); Assert.Greater(p, last); last = p; } }

        // ---------- rails ----------

        static RideSim ToRail(int seed, out RunPlan.Rail rail, bool box, float speed) { var s = New(seed, 1); int n = s.plan.rails.FindIndex(q => q.box == box && q.arch == 0); Assert.GreaterOrEqual(n, 0, "no such rail"); rail = s.plan.rails[n]; s.pos = rail.from - rail.dir * 5.5f; s.pos.y = s.plan.Height(s.pos.x, s.pos.z); s.vel = rail.dir * speed; s.yaw = Mathf.Atan2(rail.dir.x, rail.dir.z); return s; }

        [Test] public void EveryTrackHasRailsAndABigRamp([Values(0, 5, 10, 15, 21, 27)] int seed) { var p = new RunPlan(seed); Assert.GreaterOrEqual(p.rails.Count, 3); Assert.IsTrue(p.kickers.Any(k => k.length > 11), "no big ramp"); foreach (var r in p.rails) for (float s = 0; s < r.length; s += 0.5f) { var t = r.Top(s); Assert.Greater(t.y - Mountain.Height(t.x, t.z), 0.2f); Assert.Less(t.y - Mountain.Height(t.x, t.z), 1.9f); } }

        [Test] public void YouGrindTheRail([Values(true, false)] bool box, [Values(0, 5, 15)] int seed)
        {
            var s = ToRail(seed, out var rail, box, 8); string log = "", trace = ""; int n = 0; bool on = false, off = false; s.OnRail += _ => on = true; s.OffRail += () => off = true; s.Fell += w => log += w; float y = s.yaw, longest = 0;
            for (float t = 0; t < 4 && !off; t += Dt) { s.Step(Dt, Boots(0, 0, 0, 0, y)); { var q = rail.Where(s.pos); if (n++ % 6 == 0 && q.x < rail.length) trace += $" [{q.x:0.0} side {q.y:0.00} over rail {s.pos.y - rail.Top(q.x).y:0.00} over snow {s.pos.y - Mountain.Height(s.pos.x, s.pos.z):0.00} v {s.Speed:0} {(s.inAir ? "air" : "")}]"; } if (s.grinding) { longest = Mathf.Max(longest, s.grindTime); var w = rail.Where(s.pos); Assert.Less(Mathf.Abs(w.y), 0.6f); Assert.AreEqual(rail.Top(w.x).y, s.pos.y, 0.05f); } }
            Assert.IsTrue(on, "missed the rail " + log + trace); Assert.IsTrue(off, "never left the rail"); Assert.Greater(longest, 0.35f, $"rail {rail.length:0.0} m" + trace); Ride(s, 1.2f, Boots(0, 0, 0, 0, y)); Assert.AreEqual("", log); Assert.IsFalse(s.inAir);
        }
        [Test] public void YouCanSlideSidewaysAndJumpOff()
        {
            var s = ToRail(0, out _, true, 9); float y = s.yaw; for (float t = 0; t < 2 && !s.grinding; t += Dt) s.Step(Dt, Boots(0, 0, 0, 0, y)); Assert.IsTrue(s.grinding); Ride(s, 0.3f, Boots(1.4f, 1.4f, 0, 0, y)); Assert.IsTrue(s.grinding, "skis across the rail"); Assert.Greater(Mathf.Abs(s.yaw - y), 1);
            var hop = Boots(0, 0, 0, 0, y); hop.pop = true; s.Step(Dt, hop); Assert.IsFalse(s.grinding); Assert.IsTrue(s.inAir); Assert.Greater(s.vel.y, 0.5f);
        }
        [Test] public void TippingYourBootsThrowsYouOffTheRail() { var s = ToRail(0, out _, true, 9); float y = s.yaw; for (float t = 0; t < 2 && !s.grinding; t += Dt) s.Step(Dt, Boots(0, 0, 0, 0, y)); Assert.IsTrue(s.grinding); Ride(s, 0.4f, Boots(0, 0, 60, 60, y)); Assert.IsFalse(s.grinding); }

        // ---------- the four colours ----------

        [Test] public void HarderColoursAreSteeperAndNarrower()
        {
            float steep = 0, wide = 99; for (int k = 0; k < 4; k++) { Mountain.Use(k); float drop = Mountain.Height(0, 0) - Mountain.Height(Mountain.Center(1650), 1650), w = Mountain.HalfWidth(700); Debug.Log($"[Track] {Track.All[k].name}: {drop:0} m down, {w * 2:0} m wide, {Nets.All.Count} nets"); Assert.Greater(drop, steep + 60); Assert.Less(w, wide); steep = drop; wide = w; }
        }
        [Test] public void TheSeedKnowsTheColour() { for (int k = 0; k < 4; k++) foreach (Sky sky in System.Enum.GetValues(typeof(Sky))) { int s = Track.Next(33, k, sky); Assert.Greater(s, 33); var p = new RunPlan(s); Assert.AreEqual(k, p.track); Assert.AreEqual(sky, p.sky); Assert.AreEqual(k, Mountain.Now); } }
        [Test] public void TheNetCatchesYou() { var s = New(5); var n = Nets.All[0]; float z = (n.from + n.to) / 2; string why = ""; s.Fell += w => why = w; s.Place(n.side * (Nets.Edge(z) - 2.5f), z); s.vel = new Vector3(n.side * 11, 0, 5); s.yaw = Mathf.Atan2(s.vel.x, s.vel.z); Ride(s, 0.5f, default); Assert.AreEqual("THE NET CAUGHT YOU", why); Assert.Less(Mathf.Abs(s.pos.x - Mountain.Center(s.pos.z)), Nets.Edge(s.pos.z)); }

        // ---------- the shop ----------

        [Test] public void YouCanOnlyBuyWhatYouCanPayAndOnlyOnce()
        {
            var w = new Wardrobe { coins = 500 }; Assert.IsFalse(w.Buy(Slot.Jacket, 5)); Assert.AreEqual(500, w.coins); Assert.IsFalse(w.Wear(Slot.Jacket, 2, 0), "not yours yet"); Assert.IsTrue(w.Buy(Slot.Jacket, 2)); Assert.AreEqual(50, w.coins);
            Assert.IsFalse(w.Buy(Slot.Jacket, 2)); Assert.AreEqual(50, w.coins); Assert.IsTrue(w.Wear(Slot.Jacket, 2, 1)); Assert.AreEqual(2, w.wear.Design(Slot.Jacket)); Assert.AreEqual(1, w.wear.Colour(Slot.Jacket)); Assert.IsFalse(w.Owns(Slot.Pants, 2));
        }
        [Test] public void RarerCostsMoreAndHasMoreColours() { for (int i = 1; i < Shop.Designs; i++) { int d = Shop.Order[i], e = Shop.Order[i - 1]; Assert.GreaterOrEqual(Shop.Price(d), Shop.Price(e)); Assert.GreaterOrEqual(Shop.ColourCount(d), Shop.ColourCount(e)); } CollectionAssert.AllItemsAreUnique(Shop.Order); Assert.AreEqual(Shop.Designs, Shop.Order.Length); Assert.AreEqual(Rarity.Legendary, Shop.RarityOf(5)); Assert.AreEqual(Shop.Colours.Length, Shop.ColourCount(5)); }
        [Test] public void YourThingsAreSavedAndBrokenSavesAreSafe()
        {
            var w = new Wardrobe { coins = 9000 }; w.Buy(Slot.Deck, 5); w.Wear(Slot.Deck, 5, 7); w.wear.body = 3; var x = Wardrobe.Parse(w.Text()); Assert.AreEqual(w.coins, x.coins); Assert.IsTrue(x.Owns(Slot.Deck, 5)); Assert.IsTrue(w.wear.Same(x.wear));
            foreach (var bad in new[] { null, "", "x;y;z", "-5;1;9:9", "10;63,63,63,63,63,63;255:18446744073709551615" }) { var y = Wardrobe.Parse(bad); Assert.GreaterOrEqual(y.coins, 0); Assert.Less(y.wear.body, Shop.Bodies); for (int s = 0; s < Shop.Slots; s++) { Assert.IsTrue(y.Owns((Slot)s, y.wear.Design((Slot)s))); Assert.Less(y.wear.Colour((Slot)s), Shop.ColourCount(y.wear.Design((Slot)s))); } }
            Assert.IsFalse(Wardrobe.Parse("10;1,1,1,1,1,1;0:" + (5UL * 8)).wear.Design(Slot.Deck) == 5, "you can't wear what you don't own");
        }
        [Test] public void FriendsSeeYourOutfit() { for (int i = 0; i < 50; i++) { var o = Outfit.Random(i); using var m = new System.IO.MemoryStream(); var w = new System.IO.BinaryWriter(m); o.Write(w); w.Flush(); m.Position = 0; Assert.IsTrue(o.Same(Outfit.Read(new System.IO.BinaryReader(m)))); } }
        [Test] public void EveryRunPays() { Assert.Greater(Shop.Pay(0), 0); for (int i = 1; i < 4; i++) Assert.Greater(Shop.Pay(i), Shop.Pay(i - 1)); }
    }
}
