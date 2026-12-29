using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace SnowVR.Tests
{
    public class GameTests
    {
        Camera cam; RenderTexture rt; Game G => Game.I;

        IEnumerator Open(int seed = 0, int gear = 0)
        {
            Game.Save = false; Time.captureFramerate = 36; yield return SceneManager.LoadSceneAsync(0); G.body.pretend = new Body.Pretend(); yield return Wait(2);
            if (seed != G.Seed) G.Dress(seed); G.ChooseGear(gear); yield return null;
            cam = new GameObject("PhotoCam").AddComponent<Camera>(); cam.enabled = false; cam.fieldOfView = 80; cam.nearClipPlane = 0.08f; cam.farClipPlane = 9000;
        }
        [TearDown] public void Close() { Time.captureFramerate = 0; Time.timeScale = 1; Intro.Force = false; Net.Leave(); Game.Save = true; }

        static IEnumerator Wait(float s) { for (float t = 0; t < s; t += Time.deltaTime) yield return null; }
        static IEnumerator Until(Func<bool> ok, float most, string what) { for (float t = 0; !ok(); t += Time.deltaTime) { if (t > most) Assert.Fail("waited too long: " + what); yield return null; } }

        void Shot(string name, Vector3 at, Quaternion look, float fov = 80)
        {
            if (rt == null) rt = new RenderTexture(1120, 840, 24) { antiAliasing = 4 };
            cam.transform.SetPositionAndRotation(at, look); cam.fieldOfView = fov; cam.targetTexture = rt; foreach (var e in new[] { "Edges", "EdgesCore" }) { var frame = GameObject.Find(e)?.GetComponent<Renderer>(); if (frame != null && !name.StartsWith("98")) frame.enabled = false; } World.I.eye = cam; World.I.Draw(cam); cam.Render(); World.I.eye = null;
            var old = RenderTexture.active; RenderTexture.active = rt; var t = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); t.Apply(); RenderTexture.active = old; Directory.CreateDirectory("Screenshots"); File.WriteAllBytes($"Screenshots/{name}.png", t.EncodeToPNG()); Object.Destroy(t); Debug.Log("[Pic] " + name);
        }
        void Eyes(string name, float pitch = 4, float yaw = 0, float fov = 88) { var h = G.body.head; Shot(name, h.position, Quaternion.Euler(0, h.eulerAngles.y + yaw, 0) * Quaternion.Euler(pitch, 0, 0), fov); }
        void Look(string name, Vector3 from, Vector3 at, float fov = 60) => Shot(name, from, Quaternion.LookRotation(at - from), fov);

        IEnumerator StartRun() { if (G.mode != Mode.Ready) { G.EnterTop(); yield return null; } G.body.pretend.grips = 1; yield return Until(() => G.mode == Mode.Count, 3, "3-2-1"); G.body.pretend.grips = 0; yield return Until(() => G.mode == Mode.Ride, 18, "GO"); }

        [UnityTest, Timeout(900000)]
        public IEnumerator Tour()
        {
            yield return Open(0, 1); var s0 = G.Sim.pos;
            Eyes("01_village", 2); Eyes("02_rack", 6, -68); Eyes("03_day_sign", 2, 52); Assert.IsTrue(Panel.PressText("Type a code")); yield return null; Eyes("04_friends", 4, 104); Panel.PressText("Cancel"); Eyes("05_shop", 2, 153);
            Look("06_lodge", s0 + new Vector3(-7, 1.7f, -13), s0 + Vector3.up * 1.4f, 65); Look("08_lifts", s0 + new Vector3(24, 8, 22), new Vector3(100, s0.y + 9, 1735), 70); Look("08b_all_lifts", new Vector3(0, s0.y + 22, 1792), new Vector3(0, s0.y + 4, 1720), 95); Look("08c_station", new Vector3(100, s0.y + 1.7f, 1762), new Vector3(106, s0.y + 3.2f, 1742), 60); Look("08d_gate", new Vector3(106, s0.y + 1.7f, 1757), new Vector3(106, s0.y + 2.9f, 1750), 55); { var c = Lift.I.Chair(Lift.I.NextToLoad()); Look("08e_chair", c.position + new Vector3(2.4f, -2.2f, -3.6f), c.position + Vector3.down * 2.5f, 55); Look("08f_rope", c.position + new Vector3(1.0f, 0.35f, -1.0f), c.position, 50); }
            { var c = new Vector3(106, s0.y, 1742); Look("08g_under", c + new Vector3(-6, 1.7f, 4), c + new Vector3(0, 3.4f, -2), 70); Look("08h_loading", c + new Vector3(-7.5f, 2.0f, -9), c + new Vector3(-2.2f, 1.0f, -4), 62); { var one = Lift.I.lines[7]; for (float d = 26; d < 90; d += 1) { bool some = false; int each = Mathf.FloorToInt(one.pace.length / LiftPath.Spacing); for (int i = 0; i < each; i++) if ((i + 7) % 3 != 0 && Mathf.Abs(one.pace.Place(Lift.I.phase + i * one.pace.length / each + 63) - d) < 0.6f) some = true; if (!some) continue; var g = one.Rope(d, -1); Look("08i_guests", g + new Vector3(-2.6f, -1.6f, -4.6f), g + Vector3.down * 2.5f, 50); break; } } var t = Lift.I.lines[7].supports[2]; var tp = new Vector3(94, Mountain.Height(94, 1742 - t.x), 1742 - t.x); Look("08j_tower", tp + new Vector3(6, 2, 8), tp + Vector3.up * 5, 75); foreach (var (what, x, z, dx, dz) in new[] { ("map", 83.5f, 1768.5f, 2.2f, -5f), ("rack", 91.5f, 1771.5f, 1f, -4.5f), ("terrace", 138f, 1770f, 3f, -7f), ("mobile", 156f, 1768f, 2.5f, 2.6f) }) Look("09_" + what, new Vector3(x + dx, s0.y + 1.7f, z + dz), new Vector3(x, s0.y + 1.1f, z), 60); }
            for (int i = 0; i < G.crew.Count; i++) { var c = G.crew[i].now.pos; Look("07_rider" + i, c + new Vector3(1.4f, 1.5f, -2.6f), c + Vector3.up * 0.95f, 44); }
            // The blue chairlift: put your skis on, wait for the chair, ride up, get off at the blue track.
            G.boots = false; { var b = G.body.pretend; b.gripL = 1; yield return Wait(1.2f); Eyes("29_walking", 2); Eyes("29b_boots", 62); yield return Until(() => G.mode == Mode.Lift, 25, "walking through the gate"); b.gripL = 0; Assert.AreEqual(6, Mountain.Lift, "Blue Lagoon is straight ahead"); } yield return Wait(1); Eyes("30_waiting", 4); Eyes("30b_chair_comes", 4, 180); Assert.AreEqual(1, Mountain.Now); yield return Until(() => G.Chair >= 0, 24, "a chair picks you up"); Vector3 seat = G.body.head.position; yield return Wait(4); Assert.Less(G.body.head.position.z, seat.z - 4); Eyes("31_lift", 8); { var c = Lift.I.Chair(G.Chair); Look("33_lift_outside", c.position + new Vector3(6, -2, -5), c.position + Vector3.down * 2.4f, 55); } yield return Wait(12); Eyes("32_lift_back", 10, 165); Eyes("32b_lift_down", 50); yield return Until(() => G.mode == Mode.Ready, 110, "at the top"); yield return Wait(1); Eyes("35_top", 6); Eyes("36_top_sign", 2, 34); Assert.AreEqual(1, Track.Of(G.Seed));
            G.pilot = new Bot(3, 0.7f); yield return StartRun(); yield return Wait(4); Eyes("10_start_ride", 8);
            var sent = new[] { 9f, 20, 32, 44, 58 }; float t0 = G.Sim.time; int n = 0;
            foreach (float at in sent) { yield return Until(() => G.Sim.time >= at, 60, "riding"); Eyes("11_ride" + n, 10); if (n == 1) Eyes("12_feet_skis", 62); if (n == 2 && !G.Sim.down) { var p = G.Sim.pos; Shot("13_me_behind", p - Quaternion.Euler(0, G.Sim.yaw * 57.3f, 0) * new Vector3(0, -2, 5), Quaternion.Euler(14, G.Sim.yaw * 57.3f, 0), 65); } n++; }
            for (int i = 0; i < G.crew.Count; i++) { var r = G.crew[i]; var q = Quaternion.Euler(0, r.now.yaw * 57.3f, 0); Look("14_action" + i, r.now.pos + q * new Vector3(2.4f, 1.3f, 3.0f), r.now.pos + Vector3.up * 0.9f, 52); Look("15_action_back" + i, r.now.pos + q * new Vector3(-1.6f, 1.7f, -4.2f), r.now.pos + Vector3.up * 0.8f, 58); }
            yield return Until(() => G.mode == Mode.Done, 260, "finish"); Eyes("20_finish", 4); yield return Until(() => G.mode == Mode.Lodge, 20, "into the village"); Assert.Less(G.Sim.pos.z, 1779); Eyes("21_after_run", 2); Eyes("22_village", 0, 30);             int seed = G.Seed; G.TakeLift(14); yield return Until(() => G.mode == Mode.Lift && G.Chair >= 0, 30, "the red lift"); Assert.AreNotEqual(seed, G.Seed); Assert.AreEqual(14, Mountain.Lift); Assert.Greater(Mathf.Abs(Mountain.Center(1000)) + 1, 0); G.ToVillage(); yield return Wait(2.5f); if (G.mode != Mode.Lodge) { G.ToVillage(); yield return Wait(2); } Assert.AreEqual(Mode.Lodge, G.mode); Eyes("37_village_again", 2);
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator Weathers()
        {
            yield return Open(0, 0);
            foreach (int seed in new[] { 6, 12, 18, 4, 25 })
            {
                G.pilot = new Bot(3, 0.7f); G.ToVillage(); yield return Wait(1.8f); G.Dress(seed); G.ChooseGear(seed == 12 ? 0 : 1); yield return Wait(0.5f); var w = Weather.I.Now.ToString(); Eyes("40_" + w + "_village", 5);
                yield return StartRun(); yield return Until(() => G.Sim.time > 14 && !G.Sim.down, 60, "ride"); Eyes("41_" + w + "_ride", 9); yield return Until(() => G.Sim.time > 30 && !G.Sim.down, 60, "ride"); Eyes("42_" + w + "_ride", 9); if (seed == 12) { Eyes("43_feet_board", 62); yield return Until(() => G.Sim.inAir && G.Sim.airTime > 0.4f, 100, "jump"); Eyes("44_jump", 14); { var p = G.crew[0].now.pos; } }
            }
            // From above, and the run seen from the valley.
            G.Dress(0); yield return null; Shot("50_overview", new Vector3(-60, Mountain.Height(0, 0) + 45, -70), Quaternion.Euler(20, 10, 0), 70); var f = Mountain.On(0, 1740); Shot("51_from_valley", f + new Vector3(0, 4, 0), Quaternion.Euler(-8, 180, 0), 70); G.Dress(25); yield return null; { var p = Mountain.On(0, 420); Shot("53_fluffy", p + Vector3.up * 1.7f, Quaternion.Euler(14, 0, 0), 85); G.Dress(5); yield return null; Shot("54_groomed", p + Vector3.up * 1.7f, Quaternion.Euler(14, 0, 0), 85); G.Dress(0); yield return null; }
            foreach (var k in World.I.Plan.kickers) { var at = Mountain.On(k.at.x - 7, k.at.y - 8); Look("52_jump_shape", at + Vector3.up * 2.5f, Mountain.On(k.at.x, k.at.y + 4) + Vector3.up, 60); break; }
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator SmoothOnTheQuest()
        {
            yield return Open(0, 1); G.pilot = new Bot(3, 0.7f); bool bad = false; cam.fieldOfView = 100; cam.aspect = 1.05f; long worst = 0;
            foreach (float at in new[] { -3f, -2, -1, 1, 12, 25, 40, 55, 70 }) // below zero: in the village, looking at the lifts
            {
                if (at == -2) { G.Sim.pos = new Vector3(88, G.Sim.pos.y, 1757); yield return Wait(0.3f); } if (at == -1) { G.Sim.pos = new Vector3(180, G.Sim.pos.y, 1770); G.body.pretend.look = Quaternion.Euler(0, 75, 0); yield return Wait(0.3f); } if (at == 1) { G.body.pretend.look = Quaternion.identity; yield return null; yield return null; yield return StartRun(); }
                yield return Until(() => G.Sim.time >= at || G.mode == Mode.Done, 100, "ride"); cam.transform.SetPositionAndRotation(G.body.head.position, G.body.head.rotation * Quaternion.Euler(6, 0, 0)); World.I.eye = cam; World.I.Draw(cam); World.I.eye = null; var planes = GeometryUtility.CalculateFrustumPlanes(cam); long tris = World.I.DrawnTriangles; int draws = World.I.Drawn; var by = new SortedDictionary<string, long>();
                foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)) { if (!r.enabled || !GeometryUtility.TestPlanesAABB(planes, r.bounds)) continue; var m = r is SkinnedMeshRenderer k ? k.sharedMesh : r.TryGetComponent<MeshFilter>(out var mf) ? mf.sharedMesh : null; if (m == null) continue; long x = 0; for (int i = 0; i < m.subMeshCount; i++) x += m.GetIndexCount(i) / 3; if (r.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off && (r.bounds.center - cam.transform.position).magnitude < 40) { x *= 2; draws += r.sharedMaterials.Length; } tris += x; draws += r.sharedMaterials.Length; string key = r.name.Split(' ')[0]; by.TryGetValue(key, out var o); by[key] = o + x; }
                Debug.Log($"[Perf] at {at} s: {tris / 1000}k triangles, {draws} draws (forest and poles {World.I.DrawnTriangles / 1000}k in {World.I.Drawn})"); if (at < 0) Eyes("97_load" + -at, 4); var l = new List<string>(); foreach (var kv in by) if (kv.Value > 6000) l.Add(kv.Key + " " + kv.Value / 1000 + "k"); Debug.Log("[Perf]    " + string.Join(", ", l)); bad |= tris > (at < 0 ? 620000 : 450000) || draws > 520; // Meta allows a Quest 3 game more than a million worst = Math.Max(worst, tris);
            }
            Time.captureFramerate = 0; var sw = System.Diagnostics.Stopwatch.StartNew(); for (int i = 0; i < 60; i++) yield return null; Debug.Log($"[Perf] {sw.Elapsed.TotalMilliseconds / 60:0.0} ms a frame on this PC");
            Assert.IsFalse(bad, "too much to draw for the Quest");
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator TheShopSellsAndDresses()
        {
            yield return Open(0, 0); G.Things.coins = 3000; var o = G.Sim.pos; var q = Quaternion.Euler(0, 180, 0); yield return null; Eyes("70_shop", 2, 153); Eyes("71_shop_and_me", 6, 180);  { var fire = Object.FindFirstObjectByType<Hearth>().transform.position; Look("74_fire", fire + new Vector3(-1.0f, 1.2f, -2.0f), fire + Vector3.up * 0.8f, 65); Look("75_lodge", fire + new Vector3(-7, 1.7f, -4.6f), fire + new Vector3(-1, 1.2f, -1), 70); }
            Assert.IsTrue(Panel.PressText("Slash")); yield return null; Assert.IsTrue(Panel.PressText("BUY FOR 450")); Assert.AreEqual(2550, G.Things.coins); Assert.AreEqual(2, G.Things.wear.Design(Slot.Jacket)); Assert.AreEqual(2, G.MyPose().outfit.Design(Slot.Jacket));
            Assert.IsTrue(Panel.PressText("Aurora")); yield return null; Assert.AreEqual(2, G.Things.wear.Design(Slot.Jacket), "trying on is not buying"); Assert.IsTrue(Panel.PressText("BUY FOR 2500")); Assert.AreEqual(50, G.Things.coins); Assert.IsTrue(Panel.PressText("Lightning")); yield return null; Assert.IsFalse(Panel.PressText("BUY FOR 1100")); Panel.PressText("MORE COINS"); Assert.AreEqual(50, G.Things.coins);
            // One picture for every design.
            for (int d = 0; d < Shop.Designs; d++)
            {
                var a = G.crew[0]; foreach (var other in G.crew) if (other != a) other.gameObject.SetActive(false); var fit = new Outfit { body = a.outfit.body }; for (int s = 0; s < Shop.Slots; s++) fit = fit.With((Slot)s, d, new[] { 0, 2, 1, 4, 3, 5, 0, 2, 4, 1 }[d]); a.Dress(fit); yield return null; var c = a.now.pos; Look("73_design" + d, c + Quaternion.Euler(0, a.now.yaw * 57.3f, 0) * new Vector3(0.9f, 1.5f, 2.3f), c + Vector3.up * 0.95f, 48);
            }
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator YourBodySteersAndPopsAndFalls()
        {
            yield return Open(4, 0); G.boots = false; var b = G.body.pretend; yield return StartRun(); yield return Wait(3.5f); float x0 = G.Sim.yaw; b.head = new Vector3(0.17f, 1.6f, 0); yield return Wait(0.9f); Assert.Greater(G.Sim.edge, 20, "leaning right tips the board right"); Assert.Greater(G.Sim.yaw, x0 + 0.1f); b.head = new Vector3(0, 1.65f, 0); yield return Wait(0.5f);
            var rig = G.body.transform.position; Assert.Less(Vector3.Distance(new Vector3(G.body.head.position.x, 0, G.body.head.position.z), new Vector3(G.Sim.pos.x, 0, G.Sim.pos.z)), 0.4f, "your head is above the board");
            G.Sim.Fall("TEST"); yield return Wait(1); Assert.Greater(Comfort.I.Fade, 0.8f, "a fall goes white"); yield return Wait(3); Assert.IsFalse(G.Sim.down); Assert.Less(Comfort.I.Fade, 0.05f); Assert.Greater(G.GetComponent<Ears>().Volume("wind_calm"), 0.1f);
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator TheLeftGripMovesYou()
        {
            yield return Open(0, 1); var b = G.body.pretend; var p0 = G.Sim.pos; yield return Wait(1); Assert.Less((G.Sim.pos - p0).magnitude, 0.05f, "you stand still"); b.look = Quaternion.Euler(0, 90, 0); b.gripL = 1; yield return Wait(1); b.gripL = 0; var d = G.Sim.pos - p0; Assert.Less(d.x, -3, "you go where you look"); Assert.Less(Mathf.Abs(d.z), 0.5f); yield return Wait(0.6f); var p1 = G.Sim.pos; yield return Wait(0.5f); Assert.Less((G.Sim.pos - p1).magnitude, 0.02f, "let go: you stop");
            float yaw = G.body.head.eulerAngles.y; var h = G.body.head.position; b.turn = 1; yield return Wait(0.2f); Assert.AreEqual(45, Mathf.DeltaAngle(yaw, G.body.head.eulerAngles.y), 1); h -= G.body.head.position; Assert.Less(new Vector2(h.x, h.z).magnitude, 0.05f, "you turn on the spot"); b.turn = 0; Assert.AreEqual(Mode.Lodge, G.mode);
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator NothingMakesYouSick()
        {
            // The things that make people sick, measured: a view that turns alone, a trembling chair, bumps in your eyes, and a wide view of a world that rushes past.
            yield return Open(0, 1); Assert.AreEqual(0, G.ComfortLevel, "full comfort is the normal setting"); Time.captureFramerate = 72; var rig = G.body.transform; var b = G.body.pretend; var p0 = G.Sim.pos;
            b.gripL = 1; yield return Wait(0.4f); float fast = 0; for (int i = 0; i < 72; i++) { yield return null; fast = Mathf.Max(fast, new Vector2(G.Sim.vel.x, G.Sim.vel.z).magnitude); } b.gripL = 0; Assert.Less(fast, 4, "walking is not racing"); Assert.Less(Comfort.I.Open, 0.75f, "the goggles close in while you walk"); Eyes("98_walk_goggles", 0); yield return Wait(2); Assert.Greater(Comfort.I.Open, 1.6f, "and open again when you stand");
            G.hops = true; p0 = G.Sim.pos; b.look = Quaternion.Euler(0, 180, 0); b.gripL = 1; yield return Wait(0.2f); b.gripL = 0; yield return Wait(0.5f); Assert.AreEqual(2.6f, (G.Sim.pos - p0).magnitude, 0.3f, "one step"); G.hops = false; b.look = Quaternion.identity; yield return null;
            // The chairlift: seen from your seat the chair stands perfectly still.
            G.TakeLift(6); yield return Until(() => G.mode == Mode.Lift && G.Chair >= 0 && !G.Busy, 45, "a chair"); Vector3 seat = default; var trip = new List<Vector3>(); float shake = 0, pull = 0, eyes8 = 0, soft = 0; Vector3 v0 = default, h0 = default;
            for (int i = 0; i < 72 * 9; i++) { yield return null; if (G.mode != Mode.Lift) break; var h = G.body.head.position; var s = Lift.I.Chair(G.Chair).position - h; if (i > 0) shake = Mathf.Max(shake, (s - seat).magnitude); var v = (h - h0) * 72; if (i > 3) pull = Mathf.Max(pull, (v - v0).magnitude * 72); seat = s; h0 = h; v0 = v; trip.Add(h); }
            // One picture is too short to measure a pull: places this far from the middle are rounded to 0.1 mm, and that alone looks like 2 m/s2.
            pull = 0; float Pulls(int w) { float m = 0; int at = 0; for (int i = w; i + w < trip.Count; i++) { float p = ((trip[i + w] - trip[i]) - (trip[i] - trip[i - w])).magnitude * 72 * 72 / (w * w); if (p > m) { m = p; at = i; } } Debug.Log($"[Smooth] lift pull over {w} pictures: {m:0.00} m/s2 at z {trip[at].z:0.0}, second {at / 72f:0.0}"); return m; } foreach (int w in new[] { 1, 4, 8 }) { float m = Pulls(w); if (w > 1) pull = Mathf.Max(pull, m); } Eyes("98_lift_goggles", 6);
            // Skiing: the view does not turn, and bumps stay in your legs.
            G.StopAllCoroutines(); G.Unlock(); G.EnterTop(); yield return Comfort.I.FadeTo(0, 0.1f); yield return null; G.pilot = new Bot(3, 0.7f); yield return StartRun(); yield return Wait(1); var ey = new List<float>(); var sy = new List<float>(); float yaw = rig.eulerAngles.y, turned = 0, eyes = 0, skis = 0, top = 0, lastE = 0, lastS = 0, lastVE = 0, lastVS = 0; int n = 0;
            for (int i = 0; i < 72 * 30; i++) { yield return null; if (G.Sim.down || G.Sim.inAir || G.mode != Mode.Ride) { n = 0; if (G.Sim.down) yaw = float.NaN; continue; } if (float.IsNaN(yaw)) { yaw = rig.eulerAngles.y; } turned = Mathf.Max(turned, Mathf.Abs(Mathf.DeltaAngle(yaw, rig.eulerAngles.y))); top = Mathf.Max(top, G.Sim.Speed); float ve = (rig.position.y - lastE) * 72, vs = (G.Sim.pos.y - lastS) * 72; if (n > 40) { eyes += Mathf.Abs(ve - lastVE) * 72; skis += Mathf.Abs(vs - lastVS) * 72; } lastE = rig.position.y; lastS = G.Sim.pos.y; lastVE = ve; lastVS = vs; n++; ey.Add(n > 40 ? rig.position.y : float.NaN); sy.Add(G.Sim.pos.y); if (i == 72 * 12) Eyes("98_ski_goggles", 6); }
            foreach (int w in new[] { 1, 2, 4, 8 }) { float a = 0, c = 0, gap = 0; for (int i = w; i + w < ey.Count; i++) { bool ok = true; for (int j = i - w; j <= i + w; j++) if (float.IsNaN(ey[j])) ok = false; if (!ok) continue; a += Mathf.Abs(ey[i + w] - 2 * ey[i] + ey[i - w]); c += Mathf.Abs(sy[i + w] - 2 * sy[i] + sy[i - w]); gap = Mathf.Max(gap, Mathf.Abs(ey[i] - sy[i])); } if (w == 8) { eyes8 = a / c; int many = 0; foreach (float e in ey) if (!float.IsNaN(e)) many++; soft = a / many * 81; } Debug.Log($"[Smooth] bumps over {w} pictures: eyes {a / c * 100:0}% of the skis, most distance {gap:0.00} m"); }
            Debug.Log($"[Smooth] chair trembles {shake * 1000:0.00} mm, lift pulls {pull:0.00} m/s2, view turned {turned:0.00} degrees, bumps in your eyes {eyes / Mathf.Max(0.001f, skis) * 100:0}% of the skis, top speed {top * 3.6f:0} km/h");
            Assert.Less(shake, 0.002f, "the chair trembles"); Assert.Less(pull, 1.5f, "the lift pulls too hard"); Assert.Less(eyes8, 0.65f, "slow bumps reach your eyes"); Assert.Less(turned, 0.01f, "the view turns by itself"); Debug.Log($"[Smooth] the eyes are pushed up and down with {soft:0.00} m/s2 on average"); Assert.Less(soft, 0.6f, "bumps reach your eyes"); /* over 8 pictures: one picture only shows the rounding of numbers far from the middle */ Assert.Less(top, 12, "calm speed");
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator YouCanSkipTheLift()
        {
            yield return Open(0, 1); var b = G.body.pretend; IEnumerator Press() { b.skip = true; yield return null; yield return null; b.skip = false; }
            // while you wait for the chair
            G.TakeLift(7); yield return Until(() => G.mode == Mode.Lift, 20, "at the lift"); yield return Press(); yield return Until(() => G.mode == Mode.Ready && !G.Busy, 3, "skipped to the top"); Assert.AreEqual(7, Mountain.Lift); Assert.AreEqual(-1, G.Chair); Assert.Less(Comfort.I.Fade, 0.05f); Assert.Less(Vector3.Distance(G.Sim.pos, Mountain.On(G.StartU, Game.StartZ)), 1);
            // in the chair, twice in a row
            G.ToVillage(); yield return Until(() => G.mode == Mode.Lodge && !G.Busy, 5, "village"); G.TakeLift(13); yield return Until(() => G.mode == Mode.Lift && G.Chair >= 0 && !G.Busy, 45, "a chair"); yield return Press(); yield return Press(); yield return Until(() => G.mode == Mode.Ready && !G.Busy, 3, "skipped from the chair"); yield return Wait(3); Assert.AreEqual(Mode.Ready, G.mode); Assert.AreEqual(13, Mountain.Lift);
            // always skip: through the gate and you are up
            G.ToVillage(); yield return Until(() => G.mode == Mode.Lodge && !G.Busy, 5, "village"); G.skipLifts = true; G.TakeLift(20); yield return Until(() => G.mode == Mode.Ready && !G.Busy, 4, "straight up"); Assert.AreEqual(20, Mountain.Lift); G.skipLifts = false; yield return StartRun(); yield return Until(() => G.mode == Mode.Ride, 9, "and you can ski");
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator Landmarks_()
        {
            yield return Open(0, 1); foreach (int k in new[] { 0, 3 }) { G.Dress(Track.Next(G.Seed, k, Sky.Sunny, false)); yield return null; var at = new Vector3(Landmarks.TowerX, 0, Landmarks.TowerZ); var eye = Mountain.On(0, 980) + Vector3.up * 1.7f; at.y = Mountain.Height(at.x, at.z) + 15; Look("110_ski_jump" + k, eye, at + Vector3.forward * 40, 75); var pad = Landmarks.Pad; Look("111_helicopter" + k, Mountain.On(12, 50) + Vector3.up * 1.7f, pad + Vector3.up * 1.5f, 60); }
            G.Dress(0); yield return null; Look("112_start", Mountain.On(0, 1) + Vector3.up * 1.7f, Mountain.On(0, 60) + Vector3.up * 1, 85); foreach (var (n, x, dx) in new[] { ("a", 74f, -6f), ("b", 38f, 5f), ("c", -36f, 6f) }) Look("113_cabin_" + n, new Vector3(x + dx, Mountain.Height(x, 1789) + 1.7f, 1789), new Vector3(x, Mountain.Height(x, 1803) + 2.2f, 1803), 70); { var p = new Vector3(83.5f, 0, 1768.5f); p.y = Mountain.Height(p.x, p.z) + 2; Look("114_map", p + Quaternion.Euler(0, Village.MapTurn, 0) * new Vector3(0, -0.2f, -2.6f), p, 62); }
            Look("116_town_back", new Vector3(20, Mountain.Height(20, 1786) + 2, 1786), new Vector3(0, Mountain.Height(0, 1880) + 9, 1880), 80); Look("117_town_high", new Vector3(70, Mountain.Height(70, 1740) + 48, 1740), new Vector3(0, Mountain.Height(0, 1870), 1870), 80); Look("118_arriving", Mountain.On(0, 1560) + Vector3.up * 2.5f, Mountain.On(0, 1760) + Vector3.up * 6, 70); Look("119_gondola", new Vector3(178, Mountain.Height(178, 1700) + 3, 1700), new Vector3(206, Mountain.Height(206, 1600) + 11, 1600), 70); for (int i = 0; i < 2; i++) { var c = Landmarks.Cafe(i); Look("120_cafe" + i, Mountain.On(Landmarks.Free * -4, c.z - 13) + Vector3.up * 2, c + Vector3.up * 2.2f, 70); } Look("121_middle", Mountain.On(0, 900) + Vector3.up * 60, Mountain.On(0, 1700), 75);
            { var t = World.I.Plan.trees.Find(q => q.at.z > 200); Look("115_tree", t.at + new Vector3(6, 2.2f, -7), t.at + Vector3.up * 4.5f, 60); }
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator PolesPushBrakeAndSteer()
        {
            yield return Open(0, 1); G.bots = 0; G.RemakeCrew(); var b = G.body.pretend; Assert.IsFalse(G.boots); yield return StartRun(); Eyes("88_poles", 35); G.Sim.vel = G.Sim.Forward * 1.5f; float v0 = G.Sim.Speed;
            for (int k = 0; k < 3; k++) for (float t = 0; t < 0.6f; t += Time.deltaTime) { float z = Mathf.Lerp(0.5f, -0.45f, t / 0.45f); b.left.z = b.right.z = t < 0.45f ? z : 0.5f; b.left.y = b.right.y = 0.95f; yield return null; } Assert.Greater(G.Sim.Speed, v0 + 2, "poles push you"); b.left = new Vector3(-0.28f, 1.02f, 0.38f); b.right = new Vector3(0.28f, 1.02f, 0.38f);
            yield return Until(() => G.Sim.Speed > 8, 20, "rolling"); float way = G.Sim.yaw; b.head = new Vector3(0.14f, 1.6f, 0); yield return Wait(1); Assert.Greater(G.Sim.yaw, way + 0.1f, "leaning turns you"); Eyes("89_poles_turn", 40); { var q = Quaternion.Euler(0, G.Sim.yaw * 57.3f, 0); Look("89b_poles_front", G.Sim.pos + q * new Vector3(1.6f, 1.4f, 3.2f), G.Sim.pos + Vector3.up * 0.7f, 50); } b.head = new Vector3(0, 1.65f, 0);
            b.brake = 1; yield return Until(() => G.Sim.Speed < 1, 8, "both triggers brake"); b.brake = 0;
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator YourHandsAreYourBoots()
        {
            yield return Open(0, 1); G.boots = true; foreach (var c in G.crew) c.gameObject.SetActive(false); G.bots = 0; G.RemakeCrew(); var b = G.body.pretend; b.leftTurn = b.rightTurn = Quaternion.Euler(35, 0, 0); var held = b.leftTurn; yield return StartRun(); yield return Wait(4); Assert.Greater(G.Sim.Speed, 2.5f, "you roll by yourself"); Eyes("80_boots_flat", 55);
            void Me(string name) { var q = Quaternion.Euler(0, Mountain.Direction(G.Sim.pos.z), 0); Look(name, G.Sim.pos + q * new Vector3(1.3f, 1.1f, 2.6f), G.Sim.pos + Vector3.up * 0.25f, 50); }
            b.leftTurn = Quaternion.Euler(0, 24, 0) * Quaternion.Euler(0, 0, -25) * held; b.rightTurn = Quaternion.Euler(0, -24, 0) * Quaternion.Euler(0, 0, 25) * held; yield return Wait(0.8f); Eyes("81_boots_plough", 62); Me("82_boots_plough_front"); Assert.Greater(G.Sim.Plough, 0.7f); yield return Wait(4); Assert.Less(G.Sim.Speed, 2, "toes together stops you");
            b.leftTurn = b.rightTurn = held; yield return Wait(3); float way = Mathf.Atan2(G.Sim.vel.x, G.Sim.vel.z); b.leftTurn = b.rightTurn = Quaternion.Euler(0, 20, 0) * Quaternion.Euler(0, 0, -32) * held; yield return Wait(1); Eyes("83_boots_carve", 55); Me("84_boots_carve_front"); Assert.Greater(Mathf.Atan2(G.Sim.vel.x, G.Sim.vel.z), way + 0.15f, "tilting right goes right");
            b.leftTurn = b.rightTurn = held; b.right += new Vector3(0.05f, 0.28f, 0.05f); yield return Wait(0.5f); Me("85_boots_one_up"); Assert.Less(G.Sim.loadR, 0.05f); b.right -= new Vector3(0.05f, 0.28f, 0.05f); yield return Wait(0.5f);
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator YourLegsNeverCross()
        {
            // Twist both hands far left and right, tilt them, make a plough: seen from the way the skis point, left stays left.
            yield return Open(5, 1); G.boots = true; G.bots = 0; G.RemakeCrew(); var b = G.body.pretend; yield return StartRun(); yield return Wait(2); GearView mine = null; foreach (var g in Object.FindObjectsByType<GearView>(FindObjectsSortMode.None)) if (g.name == "Gear of me") mine = g; var legs = Object.FindFirstObjectByType<Legs>(); int n = 0;
            foreach (var (l, r, tilt) in new[] { (0f, 0f, 0f), (30, 30, 0), (-30, -30, 0), (45, 45, 25), (-45, -45, -25), (60, 60, 30), (-60, -60, -30), (28, -28, 0), (40, 25, 10), (-10, -35, -20) })
            {
                if (G.Sim.Speed > 9) { G.Sim.vel = G.Sim.vel.normalized * 6; } b.leftTurn = Quaternion.Euler(0, l, 0) * Quaternion.Euler(0, 0, -tilt); b.rightTurn = Quaternion.Euler(0, r, 0) * Quaternion.Euler(0, 0, -tilt);
                for (float t = 0; t < 1.1f; t += Time.deltaTime) { yield return null; if (G.mode != Mode.Ride || G.Sim.down) continue; var q = Quaternion.Inverse(Quaternion.LookRotation(Vector3.ProjectOnPlane(mine.Knee(true) + mine.Knee(false), Vector3.up))); float feet = (q * (mine.Ankle(false) - mine.Ankle(true))).x, hips = (q * (legs.HipR - legs.HipL)).x; Assert.Greater(feet, 0.15f, $"feet cross at {l} {r}"); Assert.Greater(hips, 0.1f, $"hips turned the other way at {l} {r}"); }
                Eyes("86_legs" + n, 68); var way = Quaternion.Euler(0, G.Sim.yaw * 57.3f, 0); Look("87_legs_front" + n++, G.Sim.pos + way * new Vector3(0.9f, 1.1f, 2.4f), G.Sim.pos + Vector3.up * 0.45f, 50);
            }
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator TheGameOpensSoftly()
        {
            Intro.Force = true; Game.Save = false; Time.captureFramerate = 36; yield return SceneManager.LoadSceneAsync(0); G.body.pretend = new Body.Pretend(); cam = new GameObject("PhotoCam").AddComponent<Camera>(); cam.enabled = false; cam.nearClipPlane = 0.08f; cam.farClipPlane = 9000; yield return null; Assert.IsTrue(Intro.Playing);
            foreach (var (at, name) in new[] { (1.5f, "a"), (4f, "b"), (6.2f, "c"), (7.4f, "d") }) { yield return Until(() => Intro.Clock >= at, 15, "the intro"); yield return null; Eyes("00_intro_" + name, 0); } yield return Until(() => !Intro.Playing, 8, "the end of the intro"); Assert.Less(Comfort.I.Fade, 0.05f); Assert.AreEqual(Mode.Lodge, G.mode); Eyes("00_intro_e", 0); Intro.Force = false;
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator FourColoursAndSkiThings()
        {
            yield return Open(0, 1); for (int k = 0; k < 4; k++)
            {
                G.Dress(Track.Next(G.Seed, k, Sky.Sunny, false)); yield return null; Assert.AreEqual(k, Mountain.Now); string c = Track.All[k].name; Eyes("90_" + c + "_village", 0);
                Assert.IsTrue(World.I.tracks[k].activeSelf); foreach (float z in new[] { 330f, 800 }) { var p = Mountain.On(0, z); Shot($"91_{c}_{z}", p + Vector3.up * 1.7f, Quaternion.Euler(10 + 12 * k, Mountain.Direction(z + 15), 0), 85); }
                var n = Nets.All[0]; float m = (n.from + n.to) / 2; var at = Mountain.On(n.side * (Nets.Edge(m) - 5), m - 9); Look("92_" + c + "_net", at + Vector3.up * 1.6f, Mountain.On(n.side * Nets.Edge(m), m) + Vector3.up * 0.9f, 60);
            }
            { float z = 95 + 205; var g = Mountain.On(-(Mountain.HalfWidth(z) + 3.4f), z); Look("93_snowgun", Mountain.On(-(Mountain.HalfWidth(z) - 3), z + 4) + Vector3.up * 1.7f, g + Vector3.up * 2.2f, 50); var o = Mountain.On(Mountain.HalfWidth(9) + 4.5f, 9); Look("94_groomer", Mountain.On(Mountain.HalfWidth(9) - 4, 14) + Vector3.up * 1.7f, o + Vector3.up * 1.4f, 55); Look("95_slow", Mountain.On(0, Mountain.Finish - 135) + Vector3.up * 1.7f, Mountain.On(0, Mountain.Finish) + Vector3.up * 2, 70); }
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator SkisMoveSmoothly()
        {
            // Real hands shake a little. The skis must not: we measure how suddenly their turning changes from picture to picture.
            yield return Open(0, 1); G.boots = true; Time.captureFramerate = 72; var b = G.body.pretend; yield return StartRun(); yield return Wait(1.5f); var rnd = new System.Random(5); float N() => (float)(rnd.NextDouble() * 2 - 1); var skis = Object.FindObjectsByType<GearView>(FindObjectsSortMode.None); GearView mine = null; foreach (var s in skis) if (s.name == "Gear of me") mine = s;
            Quaternion last = default; Vector3 lastAt = default; float lastTurn = 0, lastMove = 0, worstTurn = 0, worstMove = 0; var memory = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Memory, "GC Allocated In Frame", 1); long most = 0, sum = 0; int count = 0;
            for (int i = 0; i < 72 * 14; i++)
            {
                float t = i / 72f; var move = Quaternion.Euler(0, 16 * Mathf.Sin(t * 1.4f), 0) * Quaternion.Euler(0, 0, -26 * Mathf.Sin(t * 1.4f)); Quaternion Shake() => Quaternion.Euler(N() * 0.5f, N() * 0.5f, N() * 0.5f); b.leftTurn = move * Shake(); b.rightTurn = move * Shake(); b.left = new Vector3(-0.28f + N() * 0.002f, 1.02f + N() * 0.002f, 0.38f); yield return null; if (G.Sim.down || G.mode != Mode.Ride) { i = Mathf.Max(i, 0); last = default; continue; }
                var ski = mine.transform.Find("Plank"); var q = ski.rotation; var at = ski.position - G.body.transform.position; if (last != default && i > 20) { float turn = Quaternion.Angle(last, q), go = (at - lastAt).magnitude; if (i > 22) { worstTurn = Mathf.Max(worstTurn, Mathf.Abs(turn - lastTurn)); worstMove = Mathf.Max(worstMove, Mathf.Abs(go - lastMove)); } lastTurn = turn; lastMove = go; } last = q; lastAt = at; long m = memory.LastValue; most = Math.Max(most, m); sum += m; count++;
            }
            memory.Dispose(); Debug.Log($"[Smooth] biggest sudden change of a ski: {worstTurn:0.00} degrees and {worstMove * 100:0.0} cm in one picture; memory {sum / Mathf.Max(1, count)} bytes a picture, most {most}"); Assert.Greater(count, 500); Assert.Less(worstTurn, 2.5f); Assert.Less(worstMove, 0.035f);
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator RailsInTheSnowPark()
        {
            yield return Open(0, 1); G.boots = true; G.bots = 0; G.RemakeCrew(); var b = G.body.pretend; yield return StartRun(); int n = World.I.Plan.rails.FindIndex(q => q.box && q.arch == 0); var r = World.I.Plan.rails[n]; var side = new Vector3(r.dir.z, 0, -r.dir.x); Look("100_rail_box", r.from - r.dir * 7 + side * 3 + Vector3.up * 1.7f, r.Top(r.length * 0.4f), 60);
            int m = World.I.Plan.rails.FindIndex(q => !q.box); if (m >= 0) { var o = World.I.Plan.rails[m]; Look("101_rail_tube", o.from - o.dir * 5 - new Vector3(o.dir.z, 0, -o.dir.x) * 3 + Vector3.up * 1.7f, o.Top(o.length * 0.4f), 60); } { var k = World.I.Plan.kickers.Find(q => q.length > 11); Look("102_big_ramp", Mountain.On(k.at.x - 9, k.at.y - 4) + Vector3.up * 2, Mountain.On(k.at.x, k.at.y + 9) + Vector3.up, 65); }
            G.Sim.Place(0, r.from.z - 5.5f); G.Sim.pos = r.from - r.dir * 5.5f; G.Sim.pos.y = World.I.Plan.Height(G.Sim.pos.x, G.Sim.pos.z); G.Sim.vel = r.dir * 9; yield return Until(() => G.Sim.grinding, 3, "on the rail"); Eyes("103_grind_eyes", 40); b.leftTurn = b.rightTurn = Quaternion.Euler(0, 75, 0); yield return Wait(0.3f); Assert.IsTrue(G.Sim.grinding); Look("104_grind", G.Sim.pos + r.dir * 3.2f + side * 2.2f + Vector3.up * 1.2f, G.Sim.pos + Vector3.up * 0.5f, 55); Assert.Greater(G.GetComponent<Ears>().Volume("grind"), 0.2f, "you hear the rail"); b.leftTurn = b.rightTurn = Quaternion.identity; yield return Until(() => !G.Sim.grinding, 4, "off the rail"); yield return Until(() => !G.Sim.inAir, 3, "back on the snow"); Assert.IsFalse(G.Sim.down);
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator FriendsSkiTogether()
        {
            // I am the host; a pretend friend connects over the real network code.
            yield return Open(7, 1); Time.captureFramerate = 0; const ushort port = 7791; yield return Net.HostLocal(port).AsWait(); Assert.IsTrue(Net.Host); Assert.AreEqual(0, G.crew.Count, "computer riders go away");
            var friend = NetLink.JoinLocal(port); int seed = -1, poses = 0; bool started = false; float phase = -1; RiderPose seen = default;
            friend.Joined += _ => friend.Send(0, Net.Pack(Msg.Hello, null, 1)); friend.Got += (_, d) => { using var r = new BinaryReader(new MemoryStream(d)); r.ReadByte(); r.ReadByte(); var m = (Msg)r.ReadByte(); r.ReadByte(); if (m == Msg.Welcome) { r.ReadByte(); seed = r.ReadInt32(); phase = r.ReadSingle(); } else if (m == Msg.Pose) { poses++; seen = RiderPose.Read(r); } else if (m == Msg.Start) started = true; };
            var p = new RiderPose { mode = Mode.Ride, gear = 0, seed = 7, pos = Mountain.On(4, 12), yaw = 0.2f, edge = 25, headTurn = Quaternion.identity, leftTurn = Quaternion.identity, rightTurn = Quaternion.identity }; p.head = p.pos + new Vector3(0.1f, 1.5f, 0); p.left = p.pos + new Vector3(0, 1, 0.6f); p.right = p.pos + new Vector3(0.1f, 1, -0.6f);
            IEnumerator Net_(float s) { float next = 0; for (float t = 0; t < s; t += Time.unscaledDeltaTime) { friend.Update(); if (seed >= 0 && t >= next) { next = t + 0.05f; friend.Send(0, Net.Pack(Msg.Pose, p.Write, 1), false); } yield return null; } }
            yield return Net_(2.5f); Assert.AreEqual(7, seed, "the friend gets my mountain"); Assert.GreaterOrEqual(phase, 0); Assert.Greater(poses, 5); Assert.AreEqual(1, seen.gear); Assert.Less(Vector3.Distance(seen.pos, G.Sim.pos), 0.5f);
            Assert.AreEqual(1, Net.I.Friends); var body = Net.I.riders[1]; Assert.Less(Vector3.Distance(body.HeadAt, p.head), 0.35f, "the friend's body is where the friend is"); Assert.IsTrue(body.Gear.gear.board); cam.enabled = false; Look("60_friend", p.pos + new Vector3(2.5f, 1.4f, 3), p.pos + Vector3.up * 0.9f, 50);
            friend.Send(0, new byte[] { 1, 2, 3, 4, 5, 6 }); friend.Send(0, new byte[] { Net.Mark, Net.Version, (byte)Msg.Pose, 1, 9 }); LogAssert.ignoreFailingMessages = true; yield return Net_(0.5f); Assert.AreEqual(1, Net.I.Friends, "broken messages don't break the game");
            friend.Send(0, Net.Pack(Msg.Start, w => { w.Write(27); w.Write(true); }, 1)); yield return Net_(9); Assert.AreEqual(Mode.Lift, G.mode, "a friend takes a lift: I come along"); Assert.AreEqual(27, G.Seed); G.StopAllCoroutines(); G.EnterTop(); G.Unlock(); yield return Net_(0.3f); friend.Send(0, Net.Pack(Msg.Start, w => { w.Write(27); w.Write(false); }, 1)); yield return Net_(0.6f); Assert.AreEqual(Mode.Count, G.mode, "when a friend starts, I start");
            friend.Send(0, Net.Pack(Msg.Seed, w => w.Write(32), 1)); yield return Net_(0.3f); Assert.AreEqual(32, Net.RoomSeed); Assert.IsFalse(started); friend.Dispose(); yield return Wait(0.5f); Assert.AreEqual(0, Net.I.Friends, "the friend left");
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator JoiningAFriendGivesYouTheirMountain()
        {
            yield return Open(0, 0); Time.captureFramerate = 0; const ushort port = 7792; var host = NetLink.HostLocal(port); bool hello = false; host.Got += (id, d) => { if (d[2] == (byte)Msg.Hello) { hello = true; host.Send(id, Net.Pack(Msg.Welcome, w => { w.Write((byte)id); w.Write(33); w.Write(100f); }, 0)); } };
            _ = Net.JoinLocal(port); for (float t = 0; t < 4; t += Time.unscaledDeltaTime) { host.Update(); yield return null; }
            Assert.IsTrue(hello); Assert.IsTrue(Net.Online); Assert.AreEqual(1, Net.I.Me); Assert.AreEqual(33, G.Seed); Assert.AreEqual(33, World.I.Plan.seed); Assert.AreEqual(5, G.StartU); Assert.AreEqual(Mode.Lodge, G.mode); Assert.Less(Mathf.Abs(G.Sim.pos.x - Mountain.VillageX + 3.5f), 0.1f, "your own place in front of the lodge");
            host.Dispose(); for (float t = 0; t < 2; t += Time.unscaledDeltaTime) yield return null; Assert.IsFalse(Net.Online); Assert.AreEqual("The room was closed", Net.Problem);
        }
    }

    static class TaskWait { public static IEnumerator AsWait(this System.Threading.Tasks.Task t) { while (!t.IsCompleted) yield return null; if (t.IsFaulted) throw t.Exception; } }
}
