using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace SnowVR
{
    /// <summary>The whole day on the mountain: stand at the top, 3-2-1, ride, finish, chairlift, and again in new weather.</summary>
    [DefaultExecutionOrder(-20)]
    public class Game : MonoBehaviour
    {
        public static Game I { get; private set; }
        public Body body;
        public Mode mode { get; private set; } = Mode.Lodge;
        public RideSim Sim { get; private set; }
        public int Seed { get; private set; }
        public int GearIndex { get; private set; }
        public bool Goofy;
        public int Chair { get; private set; } = -1;
        /// <summary>Tests: a robot rides instead of your body.</summary>
        public Bot pilot;
        /// <summary>Tests don't touch your saved settings.</summary>
        public static bool Save = true;

        public Wardrobe Things { get; private set; } = new();
        /// <summary>Coins from the last run.</summary>
        public int Earned { get; private set; }

        /// <summary>true: your controllers are your boots. false: you hold ski poles and steer by leaning.</summary>
        public bool boots;
        public Style style = Style.Real; public bool calm = true, followSkis, hops, skipLifts; public int leanEasy = 1, bots = 3;
        public readonly BodyReader reader = new();
        public readonly List<Rider> crew = new(); readonly List<(RideSim sim, Bot bot, int gear, float late)> crewRide = new();

        GearView gear; Legs legs; SnowFx fx; Ears ears; Transform poleL, poleR; GloveHand handL, handR; Renderer[] lines; Watch watch; Lodge lodge;
        /// <summary>The headset knows where you are.</summary>
        public bool Awake_ => sleep >= 1.5f;
        float travelLocal, viewYaw, rigY, gripTime, doneTime, sleep; Vector3 neutralXZ, seatHead; bool aligned, busy, jumped; RideInput input; float tipL, tipR;
        Transform Rig => body.transform;
        static readonly float[] Places = { 0, 5, -5, 10 };
        public float StartU => Places[Mathf.Clamp(Net.Online ? Net.I.Me : 0, 0, 3)];
        public const float StartZ = 1;

        void Awake()
        {
            I = this;
            if (Save)
            {
                Seed = PlayerPrefs.GetInt("snow_seed", 0); GearIndex = Mathf.Clamp(PlayerPrefs.GetInt("snow_kind", Gear.Skis), 0, Gear.All.Length - 1); style = (Style)PlayerPrefs.GetInt("snow_style", 0); calm = PlayerPrefs.GetInt("snow_calm3", 1) == 1; followSkis = PlayerPrefs.GetInt("snow_view3", 0) == 1; hops = PlayerPrefs.GetInt("snow_hops", 0) == 1;
                leanEasy = PlayerPrefs.GetInt("snow_lean", 1); skipLifts = PlayerPrefs.GetInt("snow_skip", 0) == 1; bots = PlayerPrefs.GetInt("snow_bots", 3); boots = PlayerPrefs.GetInt("snow_hands", 0) == 1; Goofy = PlayerPrefs.GetInt("snow_goofy", 0) == 1; Things = Wardrobe.Parse(PlayerPrefs.GetString("snow_things", ""));
            }
        }

        /// <summary>0 full: steady view, narrow goggles, calm speed. 1 medium. 2 off: for people who never feel sick.</summary>
        public int ComfortLevel => followSkis || Comfort.Edges == 0 ? 2 : Comfort.Edges == 1 ? 1 : 0;
        public void SetComfort(int level) { followSkis = level == 2; calm = level == 0; Comfort.Edges = 2 - level; ChooseGear(GearIndex); Keep(); }

        public void Keep()
        {
            if (!Save) return;
            PlayerPrefs.SetInt("snow_seed", Seed); PlayerPrefs.SetInt("snow_kind", GearIndex); PlayerPrefs.SetInt("snow_style", (int)style); PlayerPrefs.SetInt("snow_calm3", calm ? 1 : 0); PlayerPrefs.SetInt("snow_view3", followSkis ? 1 : 0); PlayerPrefs.SetInt("snow_hops", hops ? 1 : 0); PlayerPrefs.SetInt("snow_lean", leanEasy); PlayerPrefs.SetInt("snow_skip", skipLifts ? 1 : 0); PlayerPrefs.SetInt("snow_bots", bots); PlayerPrefs.SetInt("snow_edges3", Comfort.Edges); PlayerPrefs.SetInt("snow_hands", boots ? 1 : 0); PlayerPrefs.SetInt("snow_goofy", Goofy ? 1 : 0); PlayerPrefs.SetString("snow_things", Things.Text()); PlayerPrefs.Save();
        }

        void Start()
        {
            gear = GearView.Make("me", GearIndex); legs = Legs.Make(); fx = SnowFx.Make("me"); ears = gameObject.AddComponent<Ears>();
            handL = GloveHand.Make(body.left, true); handR = GloveHand.Make(body.right, false);
            poleL = Art.Show("MyPoleL", Art.I.pole, Art.I.paint, body.left).transform; poleR = Art.Show("MyPoleR", Art.I.pole, Art.I.paint, body.right).transform;
            foreach (var (p, h) in new[] { (poleL, handL), (poleR, handR) }) { p.localPosition = h != null ? h.Fist : Vector3.zero; p.localRotation = Rider.PoleTilt; }
            var k = new MeshKit(); k.Cyl(Vector3.zero, Vector3.forward, 0.002f, -1, 8); var beam = k.Build("Laser"); lines = new Renderer[2]; for (int i = 0; i < 2; i++) { lines[i] = Art.Show("Laser", beam, Art.I.veilLine, null, false).GetComponent<Renderer>(); lines[i].enabled = false; }
            watch = Watch.Make(body.left); lodge = new Lodge(this); DressMe();
            Dress(Seed); EnterLodge(); StartCoroutine(Intro.Play(this, fx));
        }

        /// <summary>Put your shop things on.</summary>
        public void DressMe() { gear.Dress(Things.wear); legs.Dress(Things.wear); if (handL != null) handL.Dress(Things.wear); if (handR != null) handR.Dress(Things.wear); }

        // ---------- The mountain of this run ----------

        public void Dress(int seed)
        {
            Seed = seed; if (World.I.Plan == null || World.I.Plan.seed != seed) World.I.Dress(new RunPlan(seed)); Weather.I.Set(World.I.Plan.sky);
            ridden = false; Sim = mode == Mode.Lodge ? Standing() : NewSim(GearIndex, StartU, true); fx.Clear(); MakeCrew(); Keep();
        }

        /// <summary>Other weather or other snow, chosen on the sign in the village.</summary>
        public void NewMountain(Sky? sky = null, bool? fresh = null)
        {
            if (mode != Mode.Lodge || busy) return; int s = Runs.Next(Mathf.Max(Seed, Net.Online ? Net.RoomSeed : 0), Runs.Of(Seed), sky, fresh); Net.RoomSeed = s; Net.SendSeed(s); StartCoroutine(Change(s));
        }
        bool ridden;
        /// <summary>For tests, after stopping everything by hand.</summary>
        public void Unlock() => busy = leaving = stepping = false;
        public bool Busy => busy;

        IEnumerator Change(int s) { busy = true; yield return Comfort.I.FadeTo(1, 0.3f, Color.black); Dress(s); EnterLodge(); yield return null; yield return Comfort.I.FadeTo(0, 0.5f, Color.black); busy = false; }

        RideSim NewSim(int g, float u, bool me)
        {
            var s = new RideSim(World.I.Plan, Gear.All[g]) { style = style, speedLimit = me && calm ? 8.5f : 99 }; s.Place(u, StartZ); if (!me) return s;
            s.TookOff += v => { Art.Ear("takeoff", 0.5f); body.Buzz(0.5f, 0.5f); };
            s.Landed += hard => { if (hard < 0.6f && Sim.airTime < 0.2f) return; Art.Ear(hard > 5 ? "land_hard" : "land_soft", Mathf.Clamp(0.25f + hard * 0.08f, 0.2f, 1)); fx.Burst(Sim.pos, Sim.vel, (int)Mathf.Min(30, 4 + hard * 4), 1 + hard * 0.35f); body.Buzz(0.4f + hard * 0.08f, 0.4f + hard * 0.08f, 0.3f); };
            s.Fell += why => { Art.Ear("fall", 0.9f); body.Buzz(1, 1, 0.2f); fx.Burst(Sim.pos, Sim.vel, 45, 3); StartCoroutine(Comfort.I.FadeTo(0.97f, 0.3f, Weather.I.SprayColor * 0.8f)); Pop.Show(Rig, Ahead, Panel.Nice(why), "you get up in a moment"); };
            s.GotUp += () => { viewYaw = Mountain.Direction(Sim.pos.z); rigY = Sim.pos.y; calmY = 0; Art.Ear("puff", 0.6f); fx.Clear(); StartCoroutine(Comfort.I.FadeTo(0, 0.6f)); };
            s.OnRail += _ => { Art.Ear("rail_hit", 0.8f); body.Buzz(0.9f, 0.9f, 0.3f); }; s.OffRail += () => Art.Ear("rail_off", 0.45f);
            s.Finish += Finished; return s;
        }

        // ---------- Computer riders, when no friend is here ----------

        void MakeCrew()
        {
            foreach (var r in crew) if (r != null) Destroy(r.gameObject); crew.Clear(); crewRide.Clear(); if (Net.Online) return;
            var names = new[] { "Tom", "Mia", "Lena" }; var rnd = new System.Random(Seed);
            for (int i = 0; i < Mathf.Min(bots, 3); i++) { int g = rnd.Next(3) == 0 ? Gear.Board : Gear.Skis; crew.Add(Rider.Make(names[i], Outfit.Random(Seed * 5 + i), true)); var s = NewSim(g, Places[i + 1], false); if (mode == Mode.Lodge) { var at = Spots[i]; s.pos = new Vector3(at.x, Mountain.Height(at.x, at.y), at.y); s.yaw = at.z * Mathf.Deg2Rad; } crewRide.Add((s, new Bot(Seed * 3 + i, 0.55f + 0.16f * i), g, 0.25f + 0.5f * (float)rnd.NextDouble())); }
        }
        public void RemakeCrew() => MakeCrew();
        static readonly Vector3[] Spots = { new(100, 1759, 205), new(111.5f, 1757, 160), new(121, 1764, 190) }; // people waiting on the square: x, z, turned

        void RideCrew(float dt)
        {
            for (int i = 0; i < crew.Count; i++)
            {
                var (s, b, g, late) = crewRide[i]; bool go = goAt > 0 && Time.time > goAt + late; var q = new RideInput(); if (go) { q = b.Think(s); s.Step(dt, q); }
                var p = Rider.FromSim(s, g, i == 1, Time.time + i * 2, q); if (!go) { p.mode = Mode.Ready; if (mode == Mode.Lodge) p.headTurn = Quaternion.Euler(4, s.yaw * Mathf.Rad2Deg + 12 * Mathf.Sin(Time.time * 0.4f + i), 0); } crew[i].Show(p);
            }
        }
        float goAt = -1;

        // ---------- Your place in the world ----------

        float Ahead => Rig.eulerAngles.y + (mode == Mode.Lodge ? Gaze : travelLocal);
        float Gaze { get { var f = Rig.InverseTransformDirection(body.head.forward); if (f.x * f.x + f.z * f.z < 0.05f) f = Rig.InverseTransformDirection(body.head.up); return Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg; } }

        /// <summary>Where you look now becomes "ahead", and where you stand becomes the middle.</summary>
        void Align() { travelLocal = Gaze; var h = body.Local(body.head); neutralXZ = new Vector3(h.x, 0, h.z); aligned = true; }

        void PlaceRig(Vector3 at, float yaw) { var q = Quaternion.Euler(0, yaw - travelLocal, 0); Rig.SetPositionAndRotation(at - q * neutralXZ, q); }
        Vector3 Travel(Transform t) => Quaternion.Euler(0, -travelLocal, 0) * (body.Local(t) - neutralXZ);

        /// <summary>In front of the lodge, looking up at the chairlifts.</summary>
        RideSim Standing() { var s = NewSim(GearIndex, StartU, true); float x = Mountain.VillageX - StartU * 0.7f, z = Mountain.VillageZ; s.pos = new Vector3(x, Mountain.Height(x, z), z); s.yaw = Mathf.PI; return s; }

        /// <summary>You slide off the lift: at the top of the run, skis on.</summary>
        public void EnterTop()
        {
            mode = Mode.Ready; onSkis = false; gear.Bare = false; showFeet = false; gear.onL = gear.onR = 1; goAt = -1; Lift.I.mine = Chair = -1; Sim = NewSim(GearIndex, StartU, true); MakeCrew(); viewYaw = Mountain.Direction(StartZ); rigY = Sim.pos.y; Align(); PlaceRig(Sim.pos, viewYaw); lodge.OpenTop(Sim.pos, viewYaw); gripTime = 0;
        }

        void EnterLodge()
        {
            mode = Mode.Lodge; onSkis = false; walk = Vector3.zero; showFeet = false; gear.onL = gear.onR = 0; goAt = -1; Lift.I.mine = Chair = -1; Sim = Standing(); MakeCrew(); viewYaw = 180; rigY = Sim.pos.y; Align(); PlaceRig(Sim.pos, viewYaw); lodge.Open(Sim.pos, viewYaw); gripTime = 0;
        }

        public void ChooseGear(int i) { if (mode != Mode.Lodge) return; GearIndex = i; var at = Sim.pos; float turn = Sim.yaw; Sim = Standing(); Sim.pos = at; Sim.yaw = turn; gear.Use(i); Art.Ear("binding", 0.8f); Keep(); }

        /// <summary>Ride! Friends who stand at the top start with you.</summary>
        public void Go(bool tell = true)
        {
            if (mode != Mode.Ready || busy) return; ridden = true; if (tell) Net.SendStart(Seed, false);
            Align(); reader.boots = boots; reader.sensitivity = leanEasy == 0 ? 0.75f : leanEasy == 2 ? 1.45f : 1; var h = Travel(body.head); reader.Calibrate(h);
            FlatFeet();
            Sim = NewSim(GearIndex, StartU, true); viewYaw = Mountain.Direction(StartZ); PlaceRig(Sim.pos, viewYaw); lodge.Close(); mode = Mode.Count; StartCoroutine(Counting());
        }

        IEnumerator Counting()
        {
            yield return new WaitForSeconds(0.2f); if (mode != Mode.Count) yield break;
            if (boots)
            {
                Pop.Show(Rig, Ahead, "Your hands are your boots", "hold them flat, pointing ahead", 2.4f); yield return new WaitForSeconds(2.2f); if (mode != Mode.Count) yield break; FlatFeet(); showFeet = true; Art.Ear("binding", 0.5f, 1.2f);
            }
            if (!boots) { Pop.Show(Rig, Ahead, "Push off!", Sim.gear.board ? "lean to turn, both triggers to brake" : "swing your poles back. Lean to turn, both triggers to brake", 2.6f); yield return new WaitForSeconds(1.2f); if (mode == Mode.Count) StartRiding(); yield break; }
            var tips = boots ? new[] { Sim.gear.board ? "tilt more to stop" : "toes together to slow down", "tilt both to turn", "twist them to steer" } : new[] { "stand up fast to jump", "crouch to go fast", "lean to turn" }; float each = boots ? 1.5f : 0.9f;
            for (int i = 3; i > 0; i--) { if (mode != Mode.Count) yield break; Pop.Show(Rig, Ahead, i.ToString(), tips[i - 1], each); Art.Ear("count", 0.7f); yield return new WaitForSeconds(each); }
            if (mode != Mode.Count) yield break; Pop.Show(Rig, Ahead, "Go!", "", 1.0f); StartRiding();
        }
        void StartRiding() { Sim.vel = Sim.Forward * 2.8f; Art.Ear("go", 0.5f); mode = Mode.Ride; goAt = Time.time; }

        bool showFeet;
        /// <summary>Put your feet in: reach down and squeeze at each boot. If you can't, it does it for you after a moment.</summary>
        IEnumerator StepIn()
        {
            Pop.Show(Rig, Ahead, Sim.gear.board ? "Strap in" : "Step into your skis", "reach down and squeeze at your boots", 3.2f); stepping = true; gear.Bare = false;
            foreach (bool left in new[] { true, false })
            {
                float wait = 0; var boot = left ? gear.Left : gear.Right; yield return new WaitForSeconds(0.25f);
                while (wait < 1.5f && mode == Mode.Lodge && !skipNow) { wait += Time.deltaTime; bool l = body.GripL > 0.6f || body.TriggerL > 0.6f, r = body.GripR > 0.6f || body.TriggerR > 0.6f; if (l && Low(body.left, boot) || r && Low(body.right, boot)) break; yield return null; }
                Art.Play("puff", boot.position, 0.5f); for (float t = 0; t < 1 && mode == Mode.Lodge; t += Time.deltaTime / 0.45f) { if (left) gear.onL = t; else gear.onR = t; yield return null; }
                if (left) gear.onL = 1; else gear.onR = 1; Art.Play("binding", boot.position, 1, left ? 1 : 0.94f); body.Buzz(left ? 1 : 0.2f, left ? 0.2f : 1, 0.2f);
            }
            stepping = false; yield return new WaitForSeconds(0.35f);
        }
        bool stepping;
        static bool Low(Transform hand, Transform boot) { var d = hand.position - boot.position; return d.y < 0.62f && d.x * d.x + d.z * d.z < 0.5f * 0.5f; }

        void Finished()
        {
            Earned = Things.Earn(Track.Of(Seed)); mode = Mode.Done; doneTime = 0; Art.Ear("cowbells", 0.8f); Pop.Show(Rig, Ahead, "The village", $"you earned {Earned} coins", 3.5f); Keep();
        }

        // ---------- The way back up ----------

        /// <summary>You are a guest now: go to your place in the row, on the mountain of the room.</summary>
        public void JoinedRoom(int seed) { StopAllCoroutines(); busy = false; StartCoroutine(Join(seed)); }
        IEnumerator Join(int seed) { busy = true; lodge.Close(); mode = Mode.Lodge; yield return Comfort.I.FadeTo(1, 0.3f, Color.black); Seed = seed - 1; Dress(seed); EnterLodge(); yield return null; yield return Comfort.I.FadeTo(0, 0.5f, Color.black); busy = false; }
        public void ToVillage() { if (busy) return; StopAllCoroutines(); StartCoroutine(Village()); }
        IEnumerator Village()
        {
            busy = true; yield return Comfort.I.FadeTo(1, 0.4f, Color.black); lodge.Close(); mode = Mode.Lodge; if (Net.Online && Net.RoomSeed > Seed) Dress(Net.RoomSeed); yield return null; EnterLodge(); yield return null; yield return Comfort.I.FadeTo(0, 0.6f, Color.black); busy = false;
        }

        /// <summary>Every chairlift goes to its own run. Friends who stand in the village come along.</summary>
        public void TakeLift(int lift)
        {
            if (busy || mode != Mode.Lodge && mode != Mode.Done) return; int from = Mathf.Max(Seed, Net.Online ? Net.RoomSeed : 0);
            int s = ridden ? Runs.Next(from, lift) : Runs.Of(Seed) == lift ? Seed : Runs.Next(from, lift, World.I.Plan.sky, World.I.Plan.fresh > 0.5f); Net.RoomSeed = Mathf.Max(Net.RoomSeed, s); Net.SendStart(s, true); StartCoroutine(Board(s));
        }
        /// <summary>A friend takes a lift, or starts at the top.</summary>
        public void Follow(int seed, bool lift) { if (busy) return; if (lift && (mode == Mode.Lodge || mode == Mode.Done)) StartCoroutine(Board(seed)); else if (!lift && mode == Mode.Ready && seed == Seed) Go(false); }

        IEnumerator Board(int s)
        {
            busy = true; skipNow = skipLifts; if (mode == Mode.Lodge) { lodge.Close(); if (!onSkis && !skipNow) yield return StepIn(); }
            yield return Comfort.I.FadeTo(1, 0.3f, Color.black); lodge.Close(); goAt = -1; Lift.I.mine = Chair = -1; mode = Mode.Lift; onSkis = false; gear.Bare = false; jumped = false; gear.onL = gear.onR = 1; if (s != Seed) Dress(s); fx.Clear();
            if (skipNow) { yield return ToTop(); yield break; }
            Align(); seatHead = body.Local(body.head); sat = 0; int f = Net.FriendChair(); if (f >= 0) { sat = 1; Chair = Lift.I.mine = f; } Sit(); yield return null; yield return Comfort.I.FadeTo(0, 0.6f, Color.black);
            if (Chair < 0)
            {
                // You stand on the line. The next chair comes from behind and picks you up.
                Pop.Show(Rig, Ahead, Runs.Name(Mountain.Lift), "the chair comes from behind you. Press A to skip the lift", 4); int c = Lift.I.NextToLoad(); for (float t = 0; t < 24 && !(Lift.I.Where(c) > LiftPath.Load - 1.0f && Lift.I.Where(c) < LiftPath.Load + 8); t += Time.deltaTime) yield return null;
                yield return Comfort.I.FadeTo(1, 0.18f, Color.black); Chair = Lift.I.mine = c; sat = 1; Art.Ear("land_soft", 0.35f); body.Buzz(0.4f, 0.4f, 0.2f); yield return null; yield return Comfort.I.FadeTo(0, 0.45f, Color.black); // you never feel the chair pull you
            }
            yield return new WaitForSeconds(1.2f); Art.Ear("bar", 0.7f); busy = false;
        }
        bool skipNow;
        /// <summary>Press A at any moment of the lift: a short dark moment, and you stand at the top.</summary>
        void SkipLift() { skipNow = true; if (mode != Mode.Lift || leaving) return; StopAllCoroutines(); StartCoroutine(ToTop()); }
        IEnumerator ToTop() { busy = leaving = true; yield return Comfort.I.FadeTo(1, 0.25f, Color.black); EnterTop(); yield return null; yield return Comfort.I.FadeTo(0, 0.6f, Color.black); busy = leaving = false; }
        bool leaving;
        float sat;

        Vector3 Seat => new(-0.825f + 0.55f * ((Net.Online ? Net.I.Me : 0) + 1) % 2.2f, -2.90f, 0.02f);

        /// <summary>Where you wait for the chair.</summary>
        Vector3 Line { get { float x = Mountain.LiftX - LiftPath.Half - Seat.x, z = LiftPath.BottomZ - LiftPath.Load; return new Vector3(x, Mountain.Height(x, z), z); } }
        void Sit()
        {
            float yaw = Chair < 0 ? 180 : Lift.I.Chair(Chair).eulerAngles.y; var q = Quaternion.Euler(0, yaw - travelLocal, 0); viewYaw = yaw; var stand = Line - q * neutralXZ;
            if (Chair < 0) { Rig.SetPositionAndRotation(stand, q); return; }
            var c = Lift.I.Chair(Chair); var seated = c.TransformPoint(Seat + Vector3.up * 0.80f) - q * seatHead; Rig.SetPositionAndRotation(sat >= 1 ? seated : Vector3.Lerp(stand, seated, Mathf.SmoothStep(0, 1, sat)), q);
        }

        IEnumerator Halfway()
        {
            // The ride is long: skip the middle.
            jumped = true; busy = true; yield return Comfort.I.FadeTo(1, 1.2f, RenderSettings.fogColor);
            float want = LiftPath.BottomZ - LiftPath.TopZ - 200; int best = Chair; float d = 1e9f; for (int i = 0; i < Lift.Count; i++) { if (Lift.Taken(i)) continue; float x = Mathf.Abs(Lift.I.Where(i) - want); if (x < d) { d = x; best = i; } }
            Chair = best; Lift.I.mine = best; Sit(); yield return null; yield return Comfort.I.FadeTo(0, 1.4f, RenderSettings.fogColor); Pop.Show(Rig, Ahead, Runs.Name(Mountain.Lift), World.I.Plan.fresh > 0.5f ? "fluffy snow is waiting" : "freshly groomed"); busy = false;
        }

        // ---------- Every frame ----------

        void Update()
        {
            if (!aligned || Sim == null) return; float dt = Mathf.Min(Body.Dt, 0.05f); bool waking = sleep < 1.5f; sleep += dt;
            if (waking && mode == Mode.Lodge) { Align(); PlaceRig(Sim.pos, viewYaw); if (sleep >= 1.5f) lodge.Open(Sim.pos, viewYaw); } // tracking needs a moment after the start
            if (Intro.Playing) { Dressed(dt); return; }
            if (body.Menu && !busy && mode != Mode.Lodge) ToVillage();
            if (body.Skip && (mode == Mode.Lift || stepping)) SkipLift();
            input = default;
            switch (mode)
            {
                case Mode.Lodge:
                    if (Net.Online && Net.RoomSeed > Seed && !busy) { StartCoroutine(Change(Net.RoomSeed)); break; }
                    Walk(dt); break;
                case Mode.Ready:
                    bool down = Mathf.Abs(Mathf.DeltaAngle(Gaze + Rig.eulerAngles.y, viewYaw)) < 50; gripTime = body.GripL > 0.6f && down ? gripTime + dt : 0; if (gripTime > 0.35f) Go(); break;
                case Mode.Ride: case Mode.Done: Riding(dt); break;
                case Mode.Lift:
                    Sit(); if (Chair < 0) break; Comfort.Moving(0.6f); float at = Lift.I.Where(Chair); if (!jumped && at > 200 && at < 900 && !busy) StartCoroutine(Halfway()); else if (jumped && at > LiftPath.BottomZ - LiftPath.TopZ - 7 && !busy) StartCoroutine(Arrive()); break;
            }
            RideCrew(dt); Dressed(dt); Hands(dt); ears.Hear(Sim, mode == Mode.Ride || mode == Mode.Done || onSkis, mode == Mode.Lift, dt, Sim.Speed > 3 ? Mathf.DeltaAngle(Mathf.Atan2(Sim.vel.x, Sim.vel.z) * Mathf.Rad2Deg, Gaze + Rig.eulerAngles.y) : 0, input.tuck);
            watch.Show(mode == Mode.Lift || mode == Mode.Lodge || mode == Mode.Ready ? 0 : Sim.Kmh, Mountain.Piste);
        }

        IEnumerator Arrive() { busy = true; yield return Comfort.I.FadeTo(1, 0.5f, Color.black); Art.Ear("bar", 0.6f); EnterTop(); yield return null; yield return Comfort.I.FadeTo(0, 0.6f, Color.black); busy = false; }

        void Riding(float dt)
        {
            if (pilot != null) input = pilot.Think(Sim);
            else input = ReadBody(dt);
            Sim.Step(dt, input);
            // Your view never turns by itself: only your own head turns it, or the right stick in one step. Nothing makes people sick faster than a view that turns alone.
            if (body.Turn != 0) { viewYaw += 30 * body.Turn; turning = 0; Comfort.I.Blink(); }
            float want = Mountain.Direction(Sim.pos.z + 15); if (Sim.Speed > 3) want += Mathf.Clamp(Mathf.DeltaAngle(want, Mathf.Rad2Deg * Mathf.Atan2(Sim.vel.x, Sim.vel.z)), -75, 75) * 0.75f; if (Sim.Speed < 0.3f) want = viewYaw;
            if (followSkis) { turning = Mathf.Lerp(turning, Mathf.Clamp(Mathf.DeltaAngle(viewYaw, want) * 1.1f, -28, 28), 1 - Mathf.Exp(-5 * dt)); viewYaw += turning * dt; }
            // Your legs swallow the bumps: your eyes follow the big shape of the hill, your skis follow every bump.
            Knees(dt);
            PlaceRig(new Vector3(Sim.pos.x, rigY, Sim.pos.z), viewYaw);
            fx.own = Feet && !Sim.gear.board; if (fx.own) { fx.atL = gear.Sole(true); fx.atR = gear.Sole(false); fx.touchL = Sim.loadL > 0.1f; fx.touchR = Sim.loadR > 0.1f; }
            fx.Ride(Sim.pos, Sim.vel, Sim.yaw, Sim.edge, Sim.skid, Sim.gear.board, !Sim.inAir && !Sim.down, dt);
            Comfort.Moving(Mathf.Clamp01(Sim.Speed / 10) * 0.8f + Mathf.Clamp01(Mathf.Abs(Sim.edge) / 40) * 0.35f + (Sim.inAir ? 0.25f : 0));
            float r = !Sim.inAir && !Sim.down ? Sim.carve * 0.28f + Mathf.Clamp01(Sim.skid / 6) * 0.3f + Mathf.Clamp01(Sim.Speed / 25) * 0.06f : 0, side = Mathf.Clamp(Sim.edge / 40, -1, 1); if (Sim.grinding) body.Buzz(0.5f, 0.5f, 0.9f); else if (Feet && !Sim.inAir && !Sim.down) body.Buzz(Feel(Sim.L, Sim.slipL, Sim.loadL), Feel(Sim.R, Sim.slipR, Sim.loadR), 0.3f); else body.Buzz(r * (1 - side * 0.5f), r * (1 + side * 0.5f), 0.35f);
            if (mode == Mode.Done) { doneTime += dt; if (!busy && !Sim.down && !Sim.inAir && (doneTime > 1 && body.GripL > 0.6f && body.GripR < 0.6f || doneTime > 2.5f && Sim.Speed < 1.2f)) IntoVillage(); }
        }

        float knees, wasY, rise; Vector3 look;
        /// <summary>How high your eyes are carried: the average of the snow a second behind and ahead of you. So the eyes know a bump before it comes, like a good skier's knees.</summary>
        void Knees(float dt)
        {
            knees = Mathf.MoveTowards(knees, Sim.inAir || Sim.down ? 0 : 1, dt * 2.5f); look = Vector3.Lerp(look, Sim.vel * 1.1f, 1 - Mathf.Exp(-3 * dt)); var v = look; var plan = World.I.Plan; float sum = 0, all = 0;
            for (int i = -16; i <= 16; i++) { float f = i / 17f, w = 1 + Mathf.Cos(f * Mathf.PI); sum += w * (plan.Height(Sim.pos.x + v.x * f, Sim.pos.z + v.z * f)); all += w; }
            float aim = Sim.pos.y + 0.5f * (float)System.Math.Tanh((sum / all - Sim.pos.y) / 0.5f) * Mathf.SmoothStep(0, 1, knees); if (dt < 1e-5f) return;
            // a soft spring takes the rest, like the bang of a landing
            const float K = 4; if (Mathf.Abs(aim - rigY) > 1.2f) { rigY = wasY = aim; calmY = rise = Sim.vel.y; } rise = Mathf.Lerp(rise, (aim - wasY) / dt, 1 - Mathf.Exp(-16 * dt)); calmY += (K * K * (aim - rigY) + 2 * K * (rise - calmY)) * dt; wasY = aim; rigY = Mathf.Clamp(rigY + calmY * dt, Sim.pos.y - 0.6f, Sim.pos.y + 0.6f);
        }

        // ---------- Moving in the village ----------

        bool onSkis; Vector3 walk; float steps, walked, hint, held, way, hopWait, calmY;
        /// <summary>Down from the mountain: you simply glide on, from lift to lift.</summary>
        void IntoVillage() { mode = Mode.Lodge; onSkis = true; walk = new Vector3(Sim.vel.x, 0, Sim.vel.z); input = default; hint = 0; walked = 0; var home = Standing(); lodge.Open(home.pos, 180); }

        /// <summary>Hold the left grip: you go where you look. The right stick turns you.</summary>
        void Walk(float dt)
        {
            Comfort.Moving(Mathf.Clamp01(walk.magnitude / 3)); if (busy || stepping) { walk = Vector3.zero; Sim.vel = walk; return; }
            if (body.Turn != 0) { var was = body.head.position; viewYaw += 45 * body.Turn; PlaceRig(Sim.pos, viewYaw); var now = body.head.position; Sim.pos += new Vector3(was.x - now.x, 0, was.z - now.z); Comfort.I.Blink(); }
            bool go = body.GripL > 0.5f; float look = (Gaze + Rig.eulerAngles.y) * Mathf.Deg2Rad; // The way you looked when you started. Small looks around don't bend your path; a real turn of your head does.
            if (!go || held <= 0) way = look; else { float turnTo = Mathf.DeltaAngle(way * Mathf.Rad2Deg, look * Mathf.Rad2Deg); if (Mathf.Abs(turnTo) > 16) way += Mathf.Clamp(turnTo - Mathf.Sign(turnTo) * 14, -70 * dt, 70 * dt) * Mathf.Deg2Rad; } held = go ? held + dt : 0;
            // A quick start to an even speed feels much better than a long pull. After a few seconds you go a bit faster, very gently.
            float pace = (onSkis ? 4.6f : 3.6f) + 2 * Mountain.Smooth(3, 8, held); var ahead = new Vector3(Mathf.Sin(way), 0, Mathf.Cos(way)); var want = go && !hops ? ahead * pace : Vector3.zero;
            if (hops) { walk = Vector3.zero; hopWait -= dt; if (go && hopWait <= 0) { hopWait = 0.55f; Hop(ahead * 2.6f); if (mode != Mode.Lodge || busy) return; } }
            walk = Vector3.Lerp(walk, want, 1 - Mathf.Exp(-(go ? 11 : 12) * dt)); if (!go && walk.magnitude < 0.05f) walk = Vector3.zero;
            if (walk != Vector3.zero)
            {
                var h = body.head.position; var a = new Vector2(h.x + walk.x * dt, h.z + walk.z * dt); var b = Square.Block(a); Sim.pos += new Vector3(b.x - h.x, 0, b.y - h.z); if ((b - a).sqrMagnitude > 1e-6f) walk = new Vector3((b.x - h.x) / dt, 0, (b.y - h.z) / dt); walked += walk.magnitude * dt;
                if (onSkis && b.y > 1772 && Mathf.Abs(b.x - 109.2f) < 12) { onSkis = false; gear.onL = gear.onR = 0; Art.Ear("binding", 0.6f); }
                int gate = Square.Gate(b); if (gate >= 0) { TakeLift(gate); }
            }
            float speed = walk.magnitude; if (!onSkis && speed > 0.3f) { float old = Mathf.Floor(steps / Mathf.PI); steps += speed * dt / Mathf.Lerp(0.55f, 1.45f, speed / 6) * Mathf.PI; if (Mathf.Floor(steps / Mathf.PI) != old) Art.Play("step" + Random.Range(0, 3), Sim.pos, 0.55f, Random.Range(0.9f, 1.1f)); }
            float ground = Mountain.Height(Sim.pos.x, Sim.pos.z) + (Sim.pos.z > 1774.4f && Mathf.Abs(Sim.pos.x - 109.2f) < 11 ? 0.04f : 0); Sim.pos.y = ground; rigY = Mathf.Lerp(rigY, ground, 1 - Mathf.Exp(-12 * dt)); PlaceRig(new Vector3(Sim.pos.x, rigY, Sim.pos.z), viewYaw);
            Sim.vel = walk; Sim.edge = 0; float to = speed > 0.6f ? Mathf.Atan2(walk.x, walk.z) : look; if (speed > 0.6f || Mathf.Abs(Mathf.DeltaAngle(Sim.yaw * Mathf.Rad2Deg, to * Mathf.Rad2Deg)) > 45 || turnFeet) { float left = Mathf.DeltaAngle(Sim.yaw * Mathf.Rad2Deg, to * Mathf.Rad2Deg); turnFeet = Mathf.Abs(left) > 4; Sim.yaw += left * Mathf.Deg2Rad * (1 - Mathf.Exp(-7 * dt)); }
            if (walked < 2) { hint += dt; if (hint > 3) { hint = -6; Pop.Show(Rig, Ahead, "Hold the left grip to move", "walk through any gate to take that lift", 5); } }
        }
        bool turnFeet;

        /// <summary>One step in the blink of an eye: nothing moves past you, so nothing can make you sick.</summary>
        void Hop(Vector3 by)
        {
            Comfort.I.Blink(); Art.Play("step" + Random.Range(0, 3), Sim.pos, 0.5f); walked += by.magnitude; var h = body.head.position; var a = new Vector2(h.x, h.z); int gate = -1;
            for (int i = 0; i < 13 && gate < 0; i++) { a = Square.Block(a + new Vector2(by.x, by.z) / 13); gate = Square.Gate(a); } Sim.pos += new Vector3(a.x - h.x, 0, a.y - h.z); rigY = Mountain.Height(Sim.pos.x, Sim.pos.z); if (gate >= 0) TakeLift(gate);
        }

        /// <summary>You feel every ski in its own hand.</summary>
        float Feel(Foot f, float slip, float load) => load * 2 * (Mathf.Clamp01(slip / 6) * 0.42f + Mathf.Clamp01(Mathf.Abs(f.edge) / 50) * Mathf.Clamp01(Sim.Speed / 14) * 0.25f + Mathf.Clamp01(Sim.Speed / 25) * 0.05f);

        bool Feet => boots && pilot == null;
        Quaternion Turned(Transform t) => Quaternion.Euler(0, -travelLocal, 0) * Quaternion.Inverse(Rig.rotation) * t.rotation;
        /// <summary>How you hold the controllers now = boots flat, toes ahead.</summary>
        void FlatFeet() => reader.CalibrateFeet(Travel(body.left), Turned(body.left), Travel(body.right), Turned(body.right));

        RideInput ReadBody(float dt)
        {
            Vector3 h = Travel(body.head), l = Travel(body.left), r = Travel(body.right); var i = reader.Read(h, l, r, !Sim.gear.board, body.BothGrips, dt); if (body.GripL > 0.6f && body.GripR < 0.6f) i.push = Mathf.Max(i.push, 0.8f); // the left grip always means: forward
            if (!boots) { i.lean = Mathf.Clamp(i.lean + reader.Poles(Turned(body.left), Turned(body.right)) * reader.sensitivity, -1, 1); i.brake = Mathf.Max(i.brake, Mathf.Min(body.TriggerL, body.TriggerR)); planted = Mathf.Max(0, planted - dt / 0.6f); i.plant = planted; return i; }
            reader.Feet(ref i, l, Turned(body.left), r, Turned(body.right), viewYaw * Mathf.Deg2Rad, h);
            // Hold both triggers for a moment: "my feet are flat now".
            flatTime = body.TriggerL > 0.6f && body.TriggerR > 0.6f ? flatTime + dt : 0; if (flatTime > 0.5f) { flatTime = -9; FlatFeet(); Art.Ear("binding", 0.6f, 1.2f); }
            return i;
        }
        float flatTime, turning, planted;

        /// <summary>Your own gear, legs and poles.</summary>
        void Dressed(float dt)
        {
            bool board = Sim.gear.board, onFoot = mode == Mode.Lodge && !onSkis && !stepping && gear.onL <= 0; gear.goofy = Goofy; Vector3 hip, face;
            if (mode == Mode.Lift && Chair >= 0 && sat >= 0.5f)
            {
                var c = Lift.I.Chair(Chair); hip = c.TransformPoint(Seat + new Vector3(0, 0.10f, -0.04f)); face = c.forward; var q = c.rotation * Quaternion.Euler(-10, board ? (Goofy ? 24 : -24) : 0, 0); gear.Set(c.TransformPoint(Seat + new Vector3(0, -0.86f, 0.62f)), q, 0, 0, dt);
            }
            else
            {
                var at = mode == Mode.Lift ? Line : Sim.pos; bool free = false; // free: every ski follows its own hand
                if (onFoot) gear.Walk(new Vector3(Sim.pos.x, rigY, Sim.pos.z), Sim.yaw, steps, Mathf.Clamp01(walk.magnitude / 5)); else if (mode == Mode.Lift) gear.Ride(at, Mountain.Normal(at.x, at.z), Mathf.PI, 0, 0, false, dt);
                else if (Feet && !board && (mode == Mode.Ride || mode == Mode.Done)) { free = true; gear.Feet(Sim.pos, viewYaw, Sim.L, Sim.R, Sim.FootYaw(true) + (Sim.backwards ? Mathf.PI : 0), Sim.FootYaw(false) + (Sim.backwards ? Mathf.PI : 0), Sim.inAir, World.I.Plan, dt); }
                else if (Feet && !board && mode == Mode.Count && gear.onR >= 1 && showFeet) { free = true; input = ReadBody(dt); gear.Feet(Sim.pos, viewYaw, input.left, input.right, input.left.yaw, input.right.yaw, false, World.I.Plan, dt); }
                else {
                var n = Sim.inAir ? Vector3.Lerp(Vector3.up, Mountain.Normal(Sim.pos.x, Sim.pos.z), 0.6f) : Mountain.Normal(Sim.pos.x, Sim.pos.z, 0.6f); gear.Ride(Sim.pos, n, Sim.yaw, Sim.edge, Feet ? 0 : input.brake, Sim.backwards, dt); }
                var h = body.head.position; float tall = h.y - at.y; hip = Vector3.Lerp(free ? gear.transform.position : at, new Vector3(h.x, at.y, h.z), 0.6f); hip.y = at.y + Mathf.Clamp(tall - 0.74f, 0.35f, 0.88f);
                float way = mode == Mode.Lift ? 180 : Sim.yaw * Mathf.Rad2Deg + (Sim.backwards ? 180 : 0); if (free) { float turn = Mathf.DeltaAngle(viewYaw, gear.transform.eulerAngles.y); way = viewYaw + turn * (0.85f + 0.15f * Mathf.Abs(turn) / 180); } // your hips turn with your feet
                var f = Quaternion.Euler(0, way, 0); face = f * (board && !onFoot ? Goofy ? Vector3.left : Vector3.right : Vector3.forward); hip -= face * 0.13f;
            }
            var side = Vector3.Cross(Vector3.up, face).normalized * 0.10f; var hd = body.head; legs.Pose(hip - side, hip + side, gear, hd.position - Vector3.up * 0.2f - face.normalized * 0.13f);
            bool poles = Holding; poleL.gameObject.SetActive(poles); poleR.gameObject.SetActive(poles); if (!poles) return;
            Plant(poleL, ref tipL, true); Plant(poleR, ref tipR, false);
        }

        /// <summary>Ski poles in your hands: always, except on foot in the lodge.</summary>
        bool Holding => !Sim.gear.board && !boots && (mode != Mode.Lodge || onSkis);

        void Plant(Transform pole, ref float was, bool left)
        {
            var t = pole.TransformPoint(new Vector3(0, -1.1f, 0)); float h = t.y - World.I.Plan.Height(t.x, t.z); if (h < 0 && was >= 0.02f && !Sim.down && mode != Mode.Lift) { Art.Play("pole" + Random.Range(0, 3), t, 0.7f, Random.Range(0.9f, 1.1f)); body.Buzz(left ? 0.7f : 0, left ? 0 : 0.7f); planted = 1; }
            was = h < 0 ? -1 : h;
        }

        void Hands(float dt)
        {
            bool point = mode == Mode.Lodge || mode == Mode.Ready;
            for (int side = 0; side < 2; side++)
            {
                bool left = side == 0; var h = left ? handL : handR; var t = left ? body.left : body.right; var line = lines[left ? 0 : 1]; bool ski = Holding; if (h != null) h.Squeeze(ski ? Mathf.Max(0.86f, left ? body.GripL : body.GripR) : left ? body.GripL : body.GripR, ski ? 0.8f : left ? body.TriggerL : body.TriggerR, dt);
                var ray = new Ray(t.position + t.forward * 0.06f, t.forward); bool on = point && Panel.Hit(ray, out var panel, out var button, out float d); line.enabled = on; if (!on) continue; Panel.Hit(ray, out panel, out button, out d);
                line.transform.SetPositionAndRotation(ray.origin, Quaternion.LookRotation(ray.direction)); line.transform.localScale = new Vector3(1, 1, d);
                if (button != null && (left ? body.PressL : body.PressR)) { body.Buzz(left ? 0.6f : 0, left ? 0 : 0.6f); panel.Press(button); return; }
            }
        }

        /// <summary>What your friends see of you.</summary>
        public RiderPose MyPose()
        {
            var p = new RiderPose { mode = mode == Mode.Lodge ? Mode.Ready : mode, gear = (byte)GearIndex, seed = Seed, goofy = Goofy, backwards = Sim.backwards, air = Sim.inAir, down = Sim.down, pos = Sim.pos, vel = mode == Mode.Ride || mode == Mode.Done ? Sim.vel : Vector3.zero, yaw = Sim.yaw, edge = Sim.edge, skid = Sim.skid, brake = Feet ? Sim.Plough : input.brake, time = Sim.time, liftAt = Chair };
            if (mode == Mode.Lift && Chair < 0) { p.mode = Mode.Ready; p.pos = Line; p.yaw = Mathf.PI; } else if (mode == Mode.Lift) { var c = Lift.I.Chair(Chair); p.pos = c.TransformPoint(Seat + new Vector3(0, -0.86f, 0.62f)); p.yaw = c.eulerAngles.y * Mathf.Deg2Rad; p.vel = Vector3.back * Lift.Speed; }
            p.head = body.head.position; p.headTurn = body.head.rotation; p.left = body.left.position; p.leftTurn = body.left.rotation; p.right = body.right.position; p.rightTurn = body.right.rotation; p.outfit = Things.wear; return p;
        }
    }

    /// <summary>The watch on your left wrist: only your speed and the colour of the track.</summary>
    public class Watch : MonoBehaviour
    {
        TextMesh big, small; float next;
        public static Watch Make(Transform hand)
        {
            var w = new GameObject("Watch").AddComponent<Watch>(); w.transform.SetParent(hand, false); w.transform.localPosition = new Vector3(0, 0.048f, -0.19f); w.transform.localRotation = Quaternion.Euler(62, 0, 0);
            var k = new MeshKit { paint = MeshKit.C(0.03f, 0.03f, 0.035f, 0.7f) }; k.Box(Vector3.zero, new Vector3(0.115f, 0.078f, 0.012f)); k.paint = MeshKit.C(0.01f, 0.02f, 0.035f, 0.95f); k.Box(new Vector3(0, 0, -0.005f), new Vector3(0.104f, 0.067f, 0.006f)); Art.Show("Case", k.Build("Watch"), Art.I.paint, w.transform, false);
            w.big = Art.Text("Speed", w.transform, new Vector3(0, 0.012f, -0.0095f), 0.0041f, new Color(1, 0.85f, 0.3f)); w.small = Art.Text("Time", w.transform, new Vector3(0, -0.021f, -0.0095f), 0.0022f, Color.white); return w;
        }
        public void Show(float kmh, Track t) { if (Time.time < next) return; next = Time.time + 0.1f; big.text = Mathf.RoundToInt(kmh) + " km/h"; small.text = Runs.Name(Mountain.Lift); }
    }

    /// <summary>Big words that float ahead of you for a moment.</summary>
    public class Pop : MonoBehaviour
    {
        static Pop now; TextMesh a, b; float left, all; Color ca;
        public static string Last = "";
        public static void Show(Transform rig, float yaw, string big, string small, float seconds = 2)
        {
            Last = big; if (now != null) Destroy(now.gameObject);
            var p = now = new GameObject("Pop").AddComponent<Pop>(); p.transform.SetParent(rig, true); var head = Game.I.body.head.position; p.transform.SetPositionAndRotation(head + Quaternion.Euler(0, yaw, 0) * new Vector3(0, 0.55f, 4.2f), Quaternion.Euler(-7, yaw, 0));
            p.a = Art.Text("Big", p.transform, Vector3.zero, big.Length > 14 ? 0.055f : 0.075f, p.ca = new Color(0.94f, 0.98f, 1)); p.b = Art.Text("Small", p.transform, new Vector3(0, -0.42f, 0), 0.034f, Color.white); p.a.text = big; p.b.text = small; p.left = p.all = seconds;
        }
        void Update() { left -= Time.deltaTime; if (left <= 0) { Destroy(gameObject); return; } float k = Mathf.Clamp01(left / 0.4f), g = Mathf.Clamp01((all - left) / 0.15f); transform.localScale = Vector3.one * Mathf.Lerp(0.6f, 1, g); a.color = new Color(ca.r, ca.g, ca.b, k); b.color = new Color(0.80f, 0.90f, 1, k); }
    }
}
