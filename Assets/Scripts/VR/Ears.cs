using System.Collections.Generic;
using UnityEngine;

namespace SnowVR
{
    /// <summary>Everything you hear while riding, mixed from your speed, your edges and the snow under you.</summary>
    public class Ears : MonoBehaviour
    {
        static readonly string[] Speedy = { "wind_roar", "wind_rush", "wind_hiss" };
        class Loop { public AudioSource s; public float want, pitch = 1, pan; }
        readonly Dictionary<string, Loop> loops = new();

        void Start()
        {
            foreach (var n in new[] { "wind_calm", "wind_roar", "wind_rush", "wind_hiss", "wind_storm", "forest", "flutter", "glide", "carve", "skid", "powder", "grind", "lift_rope" })
            {
                var s = gameObject.AddComponent<AudioSource>(); s.clip = Art.Clip(n); s.loop = true; s.spatialBlend = 0; s.volume = 0; s.Play(); loops[n] = new Loop { s = s };
            }
        }

        void Set(string n, float v, float pitch = 1) { if (loops.TryGetValue(n, out var l)) { l.want = Mathf.Clamp01(v); l.pitch = pitch; } }

        /// <summary>For the tests.</summary>
        public float Volume(string n) => loops.TryGetValue(n, out var l) ? l.s.volume : 0;

        /// <param name="headTurn">Where you look, degrees away from where you ride.</param>
        public void Hear(RideSim s, bool riding, bool lift, float dt, float headTurn = 0, float tuck = 0)
        {
            float speed = riding ? s.Speed : lift ? Lift.Speed * 0.6f : 0, fast = Mathf.Clamp01(speed / 24), storm = Weather.I.Storm;
            bool snow = riding && !s.inAir && !s.down; float deep = snow ? s.plan.Deep(s.pos.x, s.pos.z) : 0, roll = Mathf.Clamp01(speed / 9);
            Set("wind_calm", 0.20f + 0.10f * fast); Set("forest", (1 - fast) * (1 - storm) * 0.30f); Set("wind_storm", storm * 0.55f);
            // Wind gets louder with the square of your speed, first deep, then sharp. Gusts push, a racing crouch makes it quieter,
            // and when you turn your head one ear is out of the wind.
            float t = Time.time, gust = 0.72f + 0.56f * Mathf.PerlinNoise(t * 0.55f, 3) * (0.7f + 0.6f * Mathf.PerlinNoise(t * 2.3f, 9)), kmh = Mathf.Max(0, speed * 3.6f + storm * 14), low = 1 - 0.35f * tuck;
            float roar = Mathf.Clamp01((kmh - 14) / 62), rush = Mathf.Clamp01((kmh - 24) / 60), hiss = Mathf.Clamp01((kmh - 46) / 60);
            Set("wind_roar", Mathf.Pow(roar, 1.5f) * gust * low, 0.72f + 0.42f * roar + 0.06f * gust); Set("wind_rush", Mathf.Pow(rush, 1.4f) * gust * low * 0.85f, 0.75f + 0.5f * rush + 0.08f * gust); Set("wind_hiss", Mathf.Pow(hiss, 1.6f) * gust * low * 0.6f, 0.85f + 0.3f * hiss);
            foreach (var n in Speedy) loops[n].pan = -Mathf.Sin(headTurn * Mathf.Deg2Rad) * 0.55f * fast;
            Set("flutter", Mathf.Clamp01((kmh - 38) / 50) * gust * 0.55f, 0.8f + 0.5f * fast);
            Set("glide", snow ? roll * 0.42f * (1 - deep * 0.7f) : 0, 0.75f + 0.5f * fast);
            Set("carve", snow ? s.carve * 0.85f * (1 - deep * 0.7f) : 0, 0.8f + 0.4f * fast);
            Set("skid", snow ? Mathf.Clamp01(s.skid / 5) * 0.9f * (1 - deep * 0.6f) : 0, 0.85f + 0.3f * fast);
            Set("powder", snow ? deep * roll * 0.75f : 0, 0.8f + 0.4f * fast); Set("grind", riding && s.grinding ? Mathf.Clamp01(speed / 9) * 0.8f : 0, 0.75f + 0.5f * fast); Set("lift_rope", lift ? 0.25f : 0);
            float k = 1 - Mathf.Exp(-9 * dt); foreach (var l in loops.Values) { l.s.volume = Mathf.Lerp(l.s.volume, l.want, k); l.s.pitch = Mathf.Lerp(l.s.pitch, l.pitch, k); l.s.panStereo = Mathf.Lerp(l.s.panStereo, l.pan, k); }
        }
    }
}
