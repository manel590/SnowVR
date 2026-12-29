using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace SnowVR
{
    /// <summary>
    /// Shows everything once, tiny and behind a black screen, when the game starts.
    /// The headset prepares each thing the first time it is drawn; doing it here means no stutter while you ride.
    /// </summary>
    public static class Warm
    {
        public static bool Done { get; private set; }

        public static IEnumerator Up(Transform head, SnowFx fx, Vector3 at)
        {
            Done = false; Comfort.I.Black(); var a = Art.I; var made = new List<GameObject>(); var root = new GameObject("Warm up"); root.transform.SetParent(head, false); root.transform.localPosition = new Vector3(0, 0, 2);
            void One(Mesh m, params Material[] with) { if (m == null) return; foreach (var x in with) if (x != null) { var g = Art.Show("Warm", m, x, root.transform); g.transform.localScale = Vector3.one * 0.004f; made.Add(g); } }
            foreach (var m in a.planks) One(m, a.wear); foreach (var m in a.boots) One(m, a.paint); foreach (var m in a.bindings) One(m, a.paint);
            foreach (var m in new[] { a.pole, a.bar, a.towerTop, a.towerFar, a.towerPole, a.towerLadder, a.edgePoles[0], a.lamp }) One(m, a.paint); foreach (var l in new[] { a.chairs, a.chairsMid, a.chairsFar, a.stations, a.stationsMid, a.stationsFar, a.towerBases, a.guests, a.guestsFar, a.gates, a.gatesFar }) foreach (var m in l) One(m, a.paint); One(a.pole, a.rope);
            One(a.lampGlow, a.glow); One(a.pole, a.wood, a.pants, a.wearSoft, a.veilTrack, a.veilSpray, a.veilGlow, a.veilLine, a.treeShade); foreach (var m in a.rocks) One(m, a.rockSnow, a.snow); for (int i = 0; i < a.firs.Length; i++) { One(a.firNear[i], a.firs[i]); One(a.firFar[i], a.firs[i]); }
            var font = Art.Face; foreach (var (size, look) in new[] { (72, FontStyle.Bold), (72, FontStyle.Normal), (40, FontStyle.Normal), (58, FontStyle.Normal) }) font.RequestCharactersInTexture("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789 .,:;!?+-/°'%()", size, look);
            fx.Burst(at, Vector3.zero, 20, 1); var now = Weather.I.Now;
            for (int i = 0; i < 5; i++) { Weather.I.Set((Sky)i); yield return null; yield return null; }
            Weather.I.Set(now); yield return null; foreach (var g in made) Object.Destroy(g); Object.Destroy(root); fx.Clear(); yield return null;
            System.GC.Collect(); Done = true;
        }
    }
}
