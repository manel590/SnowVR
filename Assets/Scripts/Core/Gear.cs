using UnityEngine;

namespace SnowVR
{
    /// <summary>A snowboard or a pair of skis. The numbers really change how it rides.</summary>
    public class Gear
    {
        public string name, about;
        public bool board;
        /// <summary>Metres: a small radius turns tight, a big one likes long fast turns.</summary>
        public float radius;
        public float grip, quick, pop, glide, floats;
        public float length, waist, tip; // the shape, metres
        public bool twin;
        public Color a, b, c;            // paint
        public int art;

        /// <summary>0 = the snowboard, 1 = the skis.</summary>
        public const int Board = 0, Skis = 1;
        public static readonly Gear[] All =
        {
            new() { name = "Snowboard", about = "Stand sideways on one board.", board = true, radius = 9, grip = 1, quick = 1, pop = 1, glide = 1, floats = 0.6f, length = 1.56f, waist = 0.25f, tip = 0.295f, twin = true, a = new(0.03f, 0.10f, 0.22f), b = new(0.95f, 0.45f, 0.08f), c = new(0.95f, 0.93f, 0.88f), art = 0 },
            new() { name = "Skis", about = "One ski on each foot.", radius = 15, grip = 1.05f, quick = 1, pop = 0.95f, glide = 1.03f, floats = 0.55f, length = 1.70f, waist = 0.080f, tip = 0.125f, a = new(0.05f, 0.05f, 0.07f), b = new(0.10f, 0.52f, 0.90f), c = new(0.93f, 0.95f, 0.97f), art = 0 },
        };
    }
}
