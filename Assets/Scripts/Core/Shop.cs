using System.IO;
using UnityEngine;

namespace SnowVR
{
    public enum Slot { Deck, Jacket, Pants, Helmet, Goggles, Gloves }
    public enum Rarity { Common, Rare, Epic, Legendary }

    /// <summary>Everything that is for sale. Coins are earned by riding, never with real money.</summary>
    public static class Shop
    {
        public const int Slots = 6, Designs = 10, Bodies = 4;
        static readonly string[][] names =
        {
            new[] { "CLEAN", "SUMMIT", "RACER", "SHARDS", "LIGHTNING", "AURORA", "PANELS", "CAMO", "PEAKS", "NEON" }, new[] { "CLASSIC", "TWO-TONE", "SLASH", "SHARDS", "LIGHTNING", "AURORA", "PANELS", "CAMO", "PEAKS", "NEON" }, new[] { "CLASSIC", "TWO-TONE", "SLASH", "SHARDS", "LIGHTNING", "AURORA", "PANELS", "CAMO", "PEAKS", "NEON" },
            new[] { "MATTE", "TWO-TONE", "SLASH", "SHARDS", "LIGHTNING", "AURORA", "PANELS", "CAMO", "PEAKS", "NEON" }, new[] { "BASIC", "MIRROR", "SUNSET", "PRISM", "STORM", "AURORA", "SPORT", "SMOKE", "GLACIER", "NEON" }, new[] { "BASIC", "TWO-TONE", "SLASH", "SHARDS", "LIGHTNING", "AURORA", "PANELS", "CAMO", "PEAKS", "NEON" },
        };
        public static readonly string[] SlotNames = { "BOARD + SKIS", "JACKET", "PANTS", "HELMET", "GOGGLES", "GLOVES" };
        public static readonly string[] ColourNames = { "ICE BLUE", "PURPLE", "WHITE", "FIRE", "MIDNIGHT", "GREEN", "RED", "GOLD" };
        /// <summary>Main colour, second colour, bright colour.</summary>
        public static readonly (Color main, Color second, Color bright)[] Colours =
        {
            (new(0.046f, 0.052f, 0.068f), new(0.02f, 0.15f, 0.52f), new(0.10f, 0.52f, 1.00f)), (new(0.050f, 0.044f, 0.066f), new(0.20f, 0.03f, 0.46f), new(0.56f, 0.16f, 1.00f)), (new(0.74f, 0.76f, 0.80f), new(0.035f, 0.037f, 0.045f), new(0.42f, 0.48f, 0.56f)),
            (new(0.056f, 0.050f, 0.048f), new(0.52f, 0.06f, 0.01f), new(1.00f, 0.38f, 0.04f)), (new(0.022f, 0.054f, 0.145f), new(0.70f, 0.74f, 0.80f), new(0.24f, 0.60f, 1.00f)), (new(0.030f, 0.075f, 0.058f), new(0.02f, 0.30f, 0.16f), new(0.22f, 1.00f, 0.48f)),
            (new(0.46f, 0.022f, 0.020f), new(0.82f, 0.83f, 0.86f), new(1.00f, 0.75f, 0.70f)), (new(0.056f, 0.050f, 0.040f), new(0.42f, 0.24f, 0.03f), new(1.00f, 0.70f, 0.20f)),
        };
        public static readonly Color[] RarityColours = { new(0.30f, 0.36f, 0.43f), new(0.05f, 0.36f, 0.85f), new(0.48f, 0.14f, 0.82f), new(0.90f, 0.50f, 0.03f) };

        public static string Name(Slot s, int design) => names[(int)s][design];
        public static Rarity RarityOf(int design) => design switch { 0 or 1 or 6 => Rarity.Common, 2 or 3 or 7 => Rarity.Rare, 4 or 8 => Rarity.Epic, _ => Rarity.Legendary };
        /// <summary>The order on the shop sign: common first, legendary last.</summary>
        public static readonly int[] Order = { 0, 1, 6, 2, 3, 7, 4, 8, 5, 9 };
        /// <summary>The first design of everything is yours from the start.</summary>
        public static int Price(int design) => design == 0 ? 0 : RarityOf(design) switch { Rarity.Common => 150, Rarity.Rare => 450, Rarity.Epic => 1100, _ => 2500 };
        /// <summary>Rarer things come in more colours.</summary>
        public static int ColourCount(int design) => 5 + (int)RarityOf(design);
        /// <summary>Coins for a run that you finished.</summary>
        /// <summary>Coins for skiing down to the village: harder colours pay more.</summary>
        public static int Pay(int track) => Track.All[Mathf.Clamp(track, 0, Track.All.Length - 1)].coins;
    }

    /// <summary>What a rider wears: a person, and for every slot a design and a colour.</summary>
    public struct Outfit
    {
        public byte body; ulong bits; // one byte for each slot
        public int Design(Slot s) => (int)(bits >> ((int)s * 8 + 3)) & 31;
        public int Colour(Slot s) => (int)(bits >> ((int)s * 8)) & 7;
        public Outfit With(Slot s, int design, int colour) { var o = this; int at = (int)s * 8; design = Mathf.Clamp(design, 0, Shop.Designs - 1); colour = Mathf.Clamp(colour, 0, Shop.ColourCount(design) - 1); o.bits = bits & ~(0xFFUL << at) | (ulong)(design * 8 + colour) << at; return o; }
        public bool Same(Outfit o) => body == o.body && bits == o.bits;

        /// <summary>A random but always equal outfit for a computer rider.</summary>
        public static Outfit Random(int seed) { var r = new System.Random(seed * 7919 + 13); var o = new Outfit { body = (byte)r.Next(Shop.Bodies) }; int c = r.Next(5); for (int s = 0; s < Shop.Slots; s++) o = o.With((Slot)s, r.Next(Shop.Designs), r.Next(3) == 0 ? r.Next(5) : c); return o; }

        public void Write(BinaryWriter w) { w.Write(body); w.Write(bits); }
        /// <summary>Numbers from the internet: anything impossible becomes something that exists.</summary>
        public static Outfit Read(BinaryReader r) { byte b = r.ReadByte(); var raw = new Outfit { bits = r.ReadUInt64() }; var o = new Outfit { body = (byte)(b % Shop.Bodies) }; for (int s = 0; s < Shop.Slots; s++) o = o.With((Slot)s, raw.Design((Slot)s), raw.Colour((Slot)s)); return o; }
        public string Text() => body + ":" + bits;
        public static Outfit Parse(string t) { var p = (t ?? "").Split(':'); if (p.Length != 2 || !byte.TryParse(p[0], out var b) || !ulong.TryParse(p[1], out var x)) return default; using var m = new MemoryStream(); using var w = new BinaryWriter(m); new Outfit { body = b, bits = x }.Write(w); w.Flush(); m.Position = 0; using var r = new BinaryReader(m); return Read(r); }
    }

    /// <summary>Your coins and your things.</summary>
    public class Wardrobe
    {
        public int coins = 200; public Outfit wear; readonly int[] owned = { 1, 1, 1, 1, 1, 1 };

        public bool Owns(Slot s, int design) => (owned[(int)s] >> design & 1) != 0;
        public bool CanBuy(Slot s, int design) => !Owns(s, design) && coins >= Shop.Price(design);
        public bool Buy(Slot s, int design) { if (!CanBuy(s, design)) return false; coins -= Shop.Price(design); owned[(int)s] |= 1 << design; return true; }
        /// <summary>You can only wear what is yours.</summary>
        public bool Wear(Slot s, int design, int colour) { if (!Owns(s, design)) return false; wear = wear.With(s, design, colour); return true; }
        public int Earn(int track) { int c = Shop.Pay(track); coins += c; return c; }

        public string Text() => coins + ";" + string.Join(",", owned) + ";" + wear.Text();
        public static Wardrobe Parse(string t)
        {
            var w = new Wardrobe(); var p = (t ?? "").Split(';'); if (p.Length != 3) return w; if (int.TryParse(p[0], out int c)) w.coins = Mathf.Max(0, c);
            var o = p[1].Split(','); for (int i = 0; i < Shop.Slots && i < o.Length; i++) if (int.TryParse(o[i], out int b)) w.owned[i] = b & (1 << Shop.Designs) - 1 | 1;
            var want = Outfit.Parse(p[2]); w.wear.body = want.body; for (int s = 0; s < Shop.Slots; s++) w.Wear((Slot)s, want.Design((Slot)s), want.Colour((Slot)s)); return w;
        }
    }
}
