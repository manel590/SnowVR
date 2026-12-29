using UnityEngine;

namespace SnowVR
{
    /// <summary>The signs in the village: skis or snowboard, your day, friends and the shop. And small ones at the top.</summary>
    public class Lodge
    {
        const int CodeLength = 6;
        readonly Game game; GameObject root; Panel pad; Rider model; Slot slot = Slot.Jacket; int design, colour; string typed = "";
        public string Typed => typed;
        Vector3 at; float yaw;

        public Lodge(Game g) => game = g;

        public void Close() { if (model != null) { model.gameObject.SetActive(false); Object.Destroy(model.gameObject); model = null; } if (root != null) { root.SetActive(false); Object.Destroy(root); } root = null; pad = null; typed = ""; }

        /// <summary>A sign around you: angle from "ahead", distance, height, all in metres and degrees.</summary>
        Panel Sign(GameObject parent, string name, float angle, float far, float high, Vector2 size, string title, float tilt = 0)
        {
            var q = Quaternion.Euler(0, yaw + angle, 0); var p = Panel.Make(name, at + q * new Vector3(0, high, far), q * Quaternion.Euler(tilt, 0, 0), size, title); p.transform.SetParent(parent.transform, true); return p;
        }
        static string Two(string a, string b, int small = 34) => a + $"\n<size={small}>{b}</size>";

        // ---------- the village ----------

        public void Open(Vector3 where, float look)
        {
            Close(); at = where; yaw = look; root = new GameObject("Lodge signs"); Rack(); Day(); Friends(); Store();
        }

        void Rack()
        {
            var q = Quaternion.Euler(0, yaw - 68, 0); var mid = at + q * new Vector3(0, 0, 2.4f); var go = new GameObject("Rack"); go.transform.SetParent(root.transform); go.transform.SetPositionAndRotation(mid, q); var wood = new MeshKit { paint = MeshKit.C(0.7f, 0.62f, 0.52f, 0.2f) };
            var metal = Props.Rack(wood, 1.5f); Art.Show("Wood", wood.Build("RackWood"), Art.I.wood, go.transform); Art.Show("Metal", metal.Build("Rack"), Art.I.paint, go.transform);
            for (int i = 0; i < Gear.All.Length; i++)
            {
                var g = Gear.All[i]; float x = (i - 0.5f) * 0.72f;
                // Standing up, nose to the sky, the painted side towards you.
                foreach (float s in g.board ? new[] { 0f } : new[] { -0.075f, 0.075f }) { var t = Art.Show(g.name, Art.I.planks[i], Art.I.wear, go.transform).transform; GearView.PaintDeck(t.GetComponent<Renderer>(), g, game.Things.wear); t.localPosition = new Vector3(x + s, g.length / 2 + 0.13f, 0.03f); t.localRotation = Quaternion.LookRotation(Quaternion.Euler(4, 0, 0) * Vector3.up, Quaternion.Euler(4, 0, 0) * Vector3.back); }
            }
            var p = Panel.Make("Gear", mid + q * new Vector3(0, 0.60f, -0.46f), q * Quaternion.Euler(24, 0, 0), new Vector2(1.52f, 0.44f), ""); p.transform.SetParent(root.transform, true);
            for (int i = 0; i < Gear.All.Length; i++) { int n = i; p.Add(new Rect((i - 0.5f) * 0.72f, 0.045f, 0.68f, 0.24f), () => Gear.All[n].name, () => game.ChooseGear(n), Panel.Soft, 66, () => game.GearIndex == n); }
            p.Label("", new Rect(0, -0.145f, 1.4f, 0.09f), 38, Panel.Quiet, () => Gear.All[game.GearIndex].about);
        }

        void Day()
        {
            var p = Sign(root, "Day", 52, 2.15f, 1.40f, new Vector2(1.28f, 1.50f), "Your day"); float y = 0.545f; const float h = 0.093f;
            void Row(string name, System.Func<string> now, System.Action act) { p.Row(y, h, name, now, act); y -= h + 0.0115f; }
            Row("Weather", () => Panel.Nice(Weather.Name(Weather.I.Now)), () => game.NewMountain((Sky)(((int)Weather.I.Now + 1) % 5), null));
            Row("Snow", () => World.I.Plan.fresh > 0.5f ? "Fluffy, fresh" : "Groomed, firm", () => game.NewMountain(Weather.I.Now, World.I.Plan.fresh < 0.5f));
            Row("Jumps", () => game.style == Style.Real ? "Like real life" : "Big air", () => { game.style = game.style == Style.Real ? Style.BigAir : Style.Real; game.ChooseGear(game.GearIndex); });
            Row("Comfort", () => game.ComfortLevel == 0 ? "Full" : game.ComfortLevel == 1 ? "Medium" : "Off", () => game.SetComfort((game.ComfortLevel + 1) % 3));
            Row("Walking", () => game.hops ? "In steps, no gliding" : "Glide", () => { game.hops = !game.hops; game.Keep(); });
            Row("Chairlift", () => game.skipLifts ? "Skip to the top" : "Ride, A skips", () => { game.skipLifts = !game.skipLifts; game.Keep(); });
            Row("Speed", () => game.calm ? "Calm" : "Free", () => { game.calm = !game.calm; game.ChooseGear(game.GearIndex); });
            Row("Steering", () => game.boots ? "Hands are boots" : "Poles, lean your body", () => { game.boots = !game.boots; game.Keep(); });
            Row("Tilt needed", () => game.leanEasy == 0 ? "A lot" : game.leanEasy == 1 ? "Normal" : "A little", () => { game.leanEasy = (game.leanEasy + 1) % 3; game.Keep(); });
            Row("Front foot on a board", () => game.Goofy ? "Right" : "Left", () => { game.Goofy = !game.Goofy; game.Keep(); });
            Row("Other skiers", () => Net.Online ? "Your friends" : game.bots == 0 ? "Nobody" : game.bots.ToString(), () => { game.bots = (game.bots + 1) % 4; game.RemakeCrew(); game.Keep(); });
            Row("Pictures a second", () => Pace.Words, Pace.Again);
        }

        // ---------- the shop ----------

        /// <summary>What you are trying on. It only stays on when it is yours.</summary>
        Outfit Trying => game.Things.wear.With(slot, design, colour);
        static readonly Color[] Rarities = { new(0.17f, 0.21f, 0.27f), new(0.07f, 0.24f, 0.46f), new(0.28f, 0.15f, 0.46f), new(0.46f, 0.29f, 0.07f) };

        void Store()
        {
            design = game.Things.wear.Design(slot); colour = game.Things.wear.Colour(slot); var t = game.Things;
            var p = Sign(root, "Shop", 153, 2.2f, 1.42f, new Vector2(1.80f, 1.66f), ""); p.Label("Snow shop", new Rect(-0.42f, 0.725f, 0.85f, 0.12f), 72, null, null, TextAnchor.MiddleLeft); p.Label("", new Rect(0.42f, 0.725f, 0.85f, 0.12f), 54, Panel.Ice, () => t.coins + " coins", TextAnchor.MiddleRight);
            for (int i = 0; i < Shop.Slots; i++) { var s = (Slot)i; p.Add(new Rect((i - 2.5f) * 0.288f, 0.575f, 0.272f, 0.115f), () => Panel.Nice(Shop.SlotNames[(int)s]), () => { slot = s; design = t.wear.Design(s); colour = t.wear.Colour(s); TryOn(); }, Panel.Soft, 34, () => slot == s); }
            for (int i = 0; i < Shop.Designs; i++)
            {
                int d = Shop.Order[i]; p.Add(new Rect((i % 5 - 2) * 0.346f, 0.345f - i / 5 * 0.288f, 0.328f, 0.268f), () => Panel.Nice(Shop.Name(slot, d)) + $"\n<size=28><color=#b9cce0>{Shop.RarityOf(d)}</color></size>\n<size=34>" + (t.wear.Design(slot) == d ? "Wearing" : t.Owns(slot, d) ? "Yours" : Shop.Price(d) + " coins") + "</size>", () => { design = d; colour = Mathf.Min(colour, Shop.ColourCount(d) - 1); TryOn(); }, Rarities[(int)Shop.RarityOf(d)], 46, () => design == d);
            }
            for (int i = 0; i < Shop.Colours.Length; i++) { int c = i; var k = Shop.Colours[i]; var show = (i == 2 ? k.main : k.bright).gamma; show.a = 1; p.Add(new Rect((i - 3.5f) * 0.216f, -0.235f, 0.19f, 0.12f), () => "", () => { if (c < Shop.ColourCount(design)) { colour = c; TryOn(); } }, show, 40, () => colour == c, () => c < Shop.ColourCount(design)); }
            p.Label("", new Rect(0, -0.365f, 1.7f, 0.08f), 40, Panel.Quiet, () => Panel.Nice(Shop.ColourNames[colour]) + ", " + Shop.Name(slot, design).ToLower());
            p.Add(new Rect(-0.29f, -0.51f, 1.12f, 0.15f), () => t.Owns(slot, design) ? (t.wear.Same(Trying) ? "You are wearing this" : "Wear it") : t.CanBuy(slot, design) ? $"Buy for {Shop.Price(design)} coins" : $"{Shop.Price(design) - t.coins} more coins needed", BuyOrWear, Panel.Ice, 54, null, () => t.Owns(slot, design) || t.CanBuy(slot, design));
            p.Add(new Rect(0.58f, -0.51f, 0.56f, 0.15f), () => "Other person", () => { t.wear.body = (byte)((t.wear.body + 1) % Shop.Bodies); game.Keep(); TryOn(); }, Panel.Soft, 44);
            p.Label("Ski down to earn coins. Harder tracks pay more.", new Rect(0, -0.70f, 1.7f, 0.1f), 36, Panel.Quiet); TryOn();
        }

        void BuyOrWear()
        {
            var t = game.Things; if (!t.Owns(slot, design)) { if (!t.Buy(slot, design)) { Art.Ear("click", 0.5f, 0.6f); return; } Art.Ear("points", 0.8f); }
            t.Wear(slot, design, colour); Art.Ear("binding", 0.5f); game.DressMe(); game.Keep(); TryOn();
        }

        /// <summary>You, standing in the lodge, in the things you look at.</summary>
        void TryOn()
        {
            if (model != null && model.outfit.body != Trying.body) { Object.Destroy(model.gameObject); model = null; }
            if (model == null) model = Rider.Make("Model", Trying, false); else model.Dress(Trying);
            var q = Quaternion.Euler(0, yaw + 194, 0); var g = Gear.All[game.GearIndex]; float face = yaw + 14 + (g.board ? -90 : 0); var at = this.at + q * new Vector3(0, 0, 2.2f); at.y = this.at.y + 0.05f;
            var s = new RideSim(World.I.Plan, g); s.pos = at; s.vel = Vector3.zero; s.yaw = face * Mathf.Deg2Rad; var pose = Rider.FromSim(s, game.GearIndex, false, 0, default); pose.mode = Mode.Ready; pose.headTurn = Quaternion.Euler(0, yaw + 14, 0); model.Show(pose);
        }

        // ---------- friends ----------

        void Friends()
        {
            var p = Sign(root, "Friends", 104, 2.15f, 1.40f, new Vector2(1.30f, 0.92f), "Ski with friends");
            p.Label("", new Rect(0, 0.135f, 1.2f, 0.26f), 48, null, Status);
            p.Add(new Rect(-0.30f, -0.13f, 0.57f, 0.19f), () => Net.Host ? "Room is open" : Busy ? "Wait..." : "Make a room", () => { if (!Net.Online && !Busy) { ClosePad(); _ = Net.HostOnline(); } }, Panel.Ice, 50);
            p.Add(new Rect(0.30f, -0.13f, 0.57f, 0.19f), () => Net.Online ? "Leave room" : pad != null ? "Cancel" : "Type a code", () => { if (Net.Online) { Net.Leave(); return; } if (Busy) return; Net.Problem = ""; if (pad != null) ClosePad(); else OpenPad(); }, Panel.Soft, 50);
            p.Label("When one of you takes a lift, everybody in the village comes along.", new Rect(0, -0.335f, 1.16f, 0.16f), 36, Panel.Quiet);
        }
        static bool Busy => Net.I != null && Net.I.Busy;

        static string Status()
        {
            if (Net.Host) return $"Code  <size=84>{Net.I.Code}</size>\n<color=#b9cce0>" + (Net.I.Friends == 0 ? "tell it to your friends" : Net.I.Friends == 1 ? "1 friend is here" : Net.I.Friends + " friends are here") + "</color>";
            if (Net.Online) return $"You are in room {Net.I.Code}\n{Net.I.Friends} friend" + (Net.I.Friends == 1 ? " is" : "s are") + " here";
            return Net.Problem != "" ? $"<color=#ffb59a>{Net.Problem}</color>" : "Up to 4 people on one mountain.\nYou can sit in the chairlift together.";
        }

        void OpenPad()
        {
            typed = ""; pad = Sign(root, "Code", 104, 1.75f, 0.94f, new Vector2(1.16f, 0.70f), "", 14); pad.Label("", new Rect(0, 0.26f, 1, 0.12f), 70, null, () => (typed + "------").Substring(0, CodeLength));
            const string keys = "1234567890QWERTYUIOPASDFGHJKL<ZXCVBNM";
            for (int i = 0; i < keys.Length; i++) { char c = keys[i]; pad.Add(new Rect((i % 10 - 4.5f) * 0.108f, 0.125f - i / 10 * 0.118f, 0.096f, 0.106f), () => c == '<' ? "del" : c.ToString(), () => Type(c), Panel.Soft, c == '<' ? 36 : 56); }
        }

        public void Type(char c)
        {
            if (Busy || pad == null) return; if (c == '<') { if (typed.Length > 0) typed = typed[..^1]; return; } if (typed.Length < CodeLength) typed += c; if (typed.Length < CodeLength) return; var code = typed; ClosePad(); _ = Net.JoinOnline(code);
        }
        void ClosePad() { if (pad != null) { pad.gameObject.SetActive(false); Object.Destroy(pad.gameObject); } pad = null; typed = ""; }

        // ---------- at the top ----------

        public void OpenTop(Vector3 where, float look)
        {
            Close(); at = where; yaw = look; root = new GameObject("Top signs"); var t = Mountain.Piste; var p = Sign(root, "Top", 34, 2.2f, 1.32f, new Vector2(0.98f, 0.80f), ""); p.Label(Runs.Name(Mountain.Lift), new Rect(0, 0.27f, 0.9f, 0.12f), 62);
            p.Label($"{Panel.Nice(t.name)}, {Runs.Kind(Mountain.Lift).about}\n{Panel.Nice(Weather.Name(Weather.I.Now))}, {(World.I.Plan.fresh > 0.5f ? "fluffy" : "groomed")} snow", new Rect(0, 0.115f, 0.86f, 0.14f), 38, Panel.Quiet); p.Label(Panel.Nice(t.about), new Rect(0, -0.04f, 0.86f, 0.12f), 38, Panel.Quiet); p.Add(new Rect(0, -0.26f, 0.84f, 0.13f), () => "Back to the village", () => game.ToVillage(), Panel.Soft, 42);
            var h = Sign(root, "Hint", 0, 2.6f, 0.70f, new Vector2(1.36f, 0.20f), "", 32); h.Label("Hold the left grip to push off", new Rect(0, 0, 1.65f, 0.2f), 70);
        }

    }
}
