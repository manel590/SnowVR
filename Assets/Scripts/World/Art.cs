using System.Collections.Generic;
using UnityEngine;

namespace SnowVR
{
    /// <summary>Every picture, shape and sound the game uses. The scene builder fills this in.</summary>
    [DefaultExecutionOrder(-100)]
    public class Art : MonoBehaviour
    {
        public static Art I { get; private set; }
        void Awake() { I = this; if (words != null && face != null) face.material.shader = words.shader; } // words stay behind walls and people, like real signs

        [Header("Snow and forest")] public Material snow; public Material rockSnow, ridge; public Material[] firs; public Material treeShade; public Mesh[] firNear, firFar; public Mesh[] rocks;
        [Header("Things")] public Material paint, wood, glow, veilTrack, veilSpray, veilEdge, veilFade, veilGlow, veilLine, flakes; public Mesh flakeMesh; public Material stone; public Mesh[] houseStone, housePaint, houseGlow; public Mesh cabin;
        public Material words, wear, wearSoft, fire, net, rope; public Texture2D logo; public Mesh[] planks, boots, bindings, edgePoles; public Mesh pole, bar, towerLadder, towerTop, towerFar, towerPole, lamp, lampGlow; public Mesh[] chairs, chairsMid, chairsFar, stations, stationsMid, stationsFar, towerBases, guests, guestsFar, gates, gatesFar;
        [Header("Sky")] public Material sky; public Texture2D[] skies;
        [Header("People")] public GameObject[] riders; public GameObject handLeft, handRight; public Material glove, pants;
        public Font face; public static Font Face => (I != null ? I : FindFirstObjectByType<Art>()).face; // I is empty while the scene is being built
        [Header("Sound")] public AudioClip[] clips;

        static MaterialPropertyBlock block;
        /// <summary>Puts a shop design on something. kind: 0 deck, 1 helmet, 2 lens, 3 sleeve, 4 legs, 5 plain cloth.</summary>
        public static void Paint(Renderer r, Outfit o, Slot s, int kind, Vector4 size = default)
        {
            block ??= new(); block.Clear(); var c = Shop.Colours[o.Colour(s)]; block.SetColor("_Jacket", c.main); block.SetColor("_Jacket2", c.second); block.SetColor("_Accent", c.bright); block.SetVector("_Design", new Vector4(o.Design(s), 0, 0, 0)); block.SetFloat("_Kind", kind); block.SetVector("_Size", size); r.SetPropertyBlock(block);
        }
        /// <summary>The whole suit on a body: jacket, pants and gloves.</summary>
        public static void PaintSuit(Renderer r, Outfit o)
        {
            block ??= new(); block.Clear(); var j = Shop.Colours[o.Colour(Slot.Jacket)]; var p = Shop.Colours[o.Colour(Slot.Pants)]; var g = Shop.Colours[o.Colour(Slot.Gloves)]; block.SetColor("_Jacket", j.main); block.SetColor("_Jacket2", j.second); block.SetColor("_Accent", j.bright); block.SetColor("_Pants", p.main); block.SetColor("_Pants2", p.second); block.SetColor("_PantsA", p.bright); block.SetColor("_Glove", g.main); block.SetColor("_GloveA", g.bright);
            block.SetVector("_Design", new Vector4(o.Design(Slot.Jacket), o.Design(Slot.Pants), o.Design(Slot.Gloves), 0)); block.SetFloat("_Quilt", 0.07f); r.SetPropertyBlock(block);
        }

        Dictionary<string, AudioClip> byName;
        public static AudioClip Clip(string name)
        {
            if (I == null) return null;
            if (I.byName == null) { I.byName = new(); foreach (var c in I.clips) I.byName[c.name] = c; }
            return I.byName.TryGetValue(name, out var x) ? x : null;
        }

        public static void Play(string name, Vector3 at, float volume = 1, float pitch = 1)
        {
            var c = Clip(name); if (c == null) return;
            var go = new GameObject("Sound " + name); go.transform.position = at; var s = go.AddComponent<AudioSource>();
            s.clip = c; s.volume = volume; s.pitch = pitch; s.spatialBlend = 1; s.minDistance = 2; s.maxDistance = 120; s.dopplerLevel = 0; s.Play(); Destroy(go, c.length / pitch + 0.1f);
        }

        /// <summary>A sound that sits in your ears, not in the world.</summary>
        public static void Ear(string name, float volume = 0.7f, float pitch = 1)
        {
            var c = Clip(name); if (c == null) return;
            var go = new GameObject("Ear " + name); var s = go.AddComponent<AudioSource>(); s.clip = c; s.volume = volume; s.pitch = pitch; s.spatialBlend = 0; s.Play(); Destroy(go, c.length / pitch + 0.1f);
        }

        /// <summary>Words in the world, read from their -z side.</summary>
        public static TextMesh Text(string name, Transform parent, Vector3 at, float size, Color c)
        {
            var t = new GameObject(name).AddComponent<TextMesh>(); t.transform.SetParent(parent, false); t.transform.localPosition = at; var f = Face;
            t.font = f; t.fontSize = 72; t.fontStyle = FontStyle.Bold; t.characterSize = size; t.anchor = TextAnchor.MiddleCenter; t.alignment = TextAlignment.Center; t.color = c; var r = t.GetComponent<MeshRenderer>(); r.sharedMaterial = f.material; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; return t;
        }

        public static GameObject Show(string name, Mesh mesh, Material mat, Transform parent = null, bool shadows = true)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer)); go.transform.SetParent(parent, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh; var r = go.GetComponent<MeshRenderer>(); r.sharedMaterial = mat;
            r.shadowCastingMode = shadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            return go;
        }
    }
}
