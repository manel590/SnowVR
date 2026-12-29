using UnityEngine;

namespace SnowVR
{
    /// <summary>Green, blue, red, black: like on every real mountain in Europe. Steeper, narrower and bumpier.</summary>
    public class Track
    {
        public string name, about, hint; public Color paint; public Color sign;
        public float steep, wave, width, curve, rollers, moguls, jumps; public int coins;

        public static readonly Track[] All =
        {
            new() { name = "GREEN", about = "easy and wide", hint = "easy", paint = new(0.02f, 0.42f, 0.10f), sign = new(0.10f, 0.55f, 0.20f), steep = 0.155f, wave = 0.6f, width = 1.52f, curve = 0.9f, rollers = 0.6f, jumps = 0.6f, coins = 60 },
            new() { name = "BLUE", about = "a bit faster", hint = "medium", paint = new(0.02f, 0.13f, 0.62f), sign = new(0.10f, 0.35f, 0.85f), steep = 0.250f, wave = 1, width = 1.24f, curve = 1, rollers = 1, jumps = 0.9f, coins = 100 },
            new() { name = "RED", about = "steep: you need good edges", hint = "steep", paint = new(0.66f, 0.02f, 0.02f), sign = new(0.80f, 0.12f, 0.10f), steep = 0.355f, wave = 1.1f, width = 1.08f, curve = 0.9f, rollers = 0.9f, jumps = 1, coins = 160 },
            new() { name = "BLACK", about = "very steep, narrow, with bumps", hint = "expert", paint = new(0.012f, 0.012f, 0.015f), sign = new(0.09f, 0.09f, 0.10f), steep = 0.465f, wave = 1.2f, width = 0.94f, curve = 0.65f, rollers = 0.5f, moguls = 1, jumps = 0.9f, coins = 240 },
        };
        public static int Of(int seed) => ((seed / 5 % 4) + 4) % 4;
        /// <summary>The next mountain of this colour (and this weather). Always a bigger number, so everybody in a room agrees which is newest.</summary>
        public static int Next(int seed, int track, Sky? sky = null, bool? fresh = null) { int s = Mathf.Max(0, seed + 1); while (Of(s) != track || sky.HasValue && s % 5 != (int)sky.Value || fresh.HasValue && Fresh(s) != fresh.Value) s++; return s; }
        /// <summary>Did it snow last night? Soft fluffy snow everywhere. Otherwise the run was groomed: firm and fast. Snowy days start fluffy.</summary>
        public static bool Fresh(int seed) { seed = Mathf.Max(0, seed); var sky = (Sky)(seed % 5); return (seed / 20 % 2 == 1) != (sky == Sky.Storm || sky == Sky.Cloudy); }
    }
}
