using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace SnowVR
{
    /// <summary>Watches how many pictures a second the headset really gets. Late pictures make people sick, so when there are too many, the game draws a little less.</summary>
    public static class Pace
    {
        static float time, late, best = 72; static int count, bad, wanted, sharp = -1;
        /// <summary>Pictures a second in the last seconds, and how many the headset wants.</summary>
        public static int Now { get; private set; } = 72;
        /// <summary>0 everything, 1 shorter shadows, 2 and 3 also fewer dots.</summary>
        public static int Level { get; private set; } = PlayerPrefs.GetInt("snow_picture", 0);
        public static string Words => $"{Now} of {Mathf.RoundToInt(best)}, " + (Level == 0 ? "full detail" : Level == 1 ? "a bit lighter" : Level == 2 ? "lighter" : "lightest");
        public static void Again() { Level = 0; bad = 0; Save(); }
        static void Save() { if (!Game.Save) return; PlayerPrefs.SetInt("snow_picture", Level); PlayerPrefs.Save(); }

        public static void Tick()
        {
            if (Application.isEditor) return; float d = Time.unscaledDeltaTime; if (OVRManager.display != null && OVRManager.display.displayFrequency > 30) best = OVRManager.display.displayFrequency;
            var urp = UniversalRenderPipeline.asset; if (urp != null)
            {
                float far = Level == 0 ? 38 : Level == 1 ? 22 : 16; if (urp.shadowDistance != far) urp.shadowDistance = far;
                // Changing the number of dots takes a moment, so it waits for a dark one.
                wanted = Mathf.Max(0, Level - 1); if (wanted != sharp && (sharp < 0 || Comfort.I != null && Comfort.I.Fade > 0.95f)) { sharp = wanted; urp.renderScale = sharp == 0 ? 1 : sharp == 1 ? 0.88f : 0.78f; count = 0; time = late = 0; }
            }
            if (d > 0.25f || Comfort.I != null && Comfort.I.Fade > 0.3f) return; // loading a mountain, nobody sees it
            time += d; count++; if (d > 1.5f / best) late++; if (time < 3) return;
            Now = Mathf.Min(Mathf.RoundToInt(count / time), Mathf.RoundToInt(best)); bad = late > count * 0.05f ? bad + 1 : Mathf.Max(0, bad - 1); Debug.Log($"[Speed] {Now} pictures a second, {late} late, level {Level}"); time = late = 0; count = 0;
            if (bad >= 3 && Level < 3) { Level++; bad = 0; Save(); }
        }
    }
}
