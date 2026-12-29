using UnityEngine;

namespace SnowVR
{
    /// <summary>The fire in the lodge: flames, warm light that flickers, and crackling. Sleeps when you are far away.</summary>
    public class Hearth : MonoBehaviour
    {
        Renderer flames; Light glow; AudioSource sound; bool on = true;

        void Start()
        {
            var k = new MeshKit(); int n = 0;
            foreach (var (x, z, w, h, turn) in new[] { (0f, 0.02f, 0.62f, 0.62f, 0f), (-0.16f, 0.09f, 0.40f, 0.44f, 24f), (0.17f, 0.10f, 0.38f, 0.48f, -22f), (0.02f, 0.14f, 0.34f, 0.34f, 8f) })
            {
                var side = Quaternion.Euler(0, turn, 0) * Vector3.right * (w / 2); var c = new Vector3(x, -0.02f, z); k.paint = new Color(0.13f + 0.21f * n++, 0, 0, 1); int a = k.v.Count; k.Quad(c - side, c - side + Vector3.up * h, c + side + Vector3.up * h, c + side, true);
            }
            flames = Art.Show("Flames", k.Build("Flames"), Art.I.fire, transform, false).GetComponent<Renderer>();
            glow = new GameObject("Glow").AddComponent<Light>(); glow.transform.SetParent(transform, false); glow.transform.localPosition = new Vector3(0, 0.6f, 1.15f); glow.type = LightType.Point; glow.range = 10; glow.color = new Color(1, 0.70f, 0.42f); glow.shadows = LightShadows.None;
            sound = gameObject.AddComponent<AudioSource>(); sound.clip = Art.Clip("fire"); sound.loop = true; sound.spatialBlend = 1; sound.minDistance = 1.2f; sound.maxDistance = 14; sound.rolloffMode = AudioRolloffMode.Linear; sound.volume = 0.75f; sound.Play();
        }

        void Update()
        {
            var cam = Camera.main; if (cam == null) return; bool near = (cam.transform.position - transform.position).sqrMagnitude < 40 * 40;
            if (near != on) { on = near; glow.enabled = flames.enabled = near; if (near) { sound.Play(); } else { sound.Stop(); } }
            if (on) glow.intensity = 3.0f * (0.8f + 0.4f * Mathf.PerlinNoise(Time.time * 7, 1));
        }
    }
}
