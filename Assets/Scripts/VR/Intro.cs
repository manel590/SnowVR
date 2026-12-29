using System.Collections;
using UnityEngine;

namespace SnowVR
{
    /// <summary>When the game opens: soft snow in the dark, the name, and then the mountains appear behind it. Pull a trigger to skip it.</summary>
    public class Intro : MonoBehaviour
    {
        /// <summary>Tests only want it when they ask for it.</summary>
        public static bool Force; public static bool Playing { get; private set; } public static float Clock { get; private set; }
        const int N = 90; readonly Vector3[] at = new Vector3[N], v = new Vector3[N * 4]; readonly float[] size = new float[N], sway = new float[N]; readonly Color[] c = new Color[N * 4];
        Mesh mesh; Material snow, ink; TextMesh name_, line; static readonly Color Night = new(0.012f, 0.022f, 0.045f);

        public static IEnumerator Play(Game g, SnowFx fx)
        {
            Playing = Force || Game.Save; Clock = 0; yield return Warm.Up(g.body.head, fx, g.Sim.pos);
            if (!Playing) { yield return Comfort.I.FadeTo(0, 0.7f, Color.black); yield break; }
            while (!g.Awake_) yield return null; // the headset knows where you are
            var i = new GameObject("Intro").AddComponent<Intro>(); var head = g.body.head; var f = head.forward; f.y = 0; i.transform.SetPositionAndRotation(head.position, Quaternion.LookRotation(f.sqrMagnitude > 0.01f ? f : Vector3.forward)); i.Build(); Art.Ear("intro", 0.75f); bool shown = false;
            while (Clock < 9.2f)
            {
                float dt = Time.deltaTime; if (g.body.PressL || g.body.PressR) Clock = Mathf.Max(Clock, 5); Clock += dt;
                if (!shown) Comfort.I.Solid(Color.Lerp(Color.black, Night, Mathf.SmoothStep(0, 1, Clock / 1.6f))); if (!shown && Clock > 5) { shown = true; g.StartCoroutine(Comfort.I.FadeTo(0, 2.6f)); }
                i.Show(dt); yield return null;
            }
            Playing = false; Destroy(i.gameObject);
        }

        void Build()
        {
            snow = new Material(Art.I.veilSpray) { renderQueue = 4020 }; snow.SetFloat("_ZTest", 8); mesh = new Mesh { name = "Intro snow" }; mesh.MarkDynamic(); var uv = new Vector2[N * 4]; var t = new int[N * 6]; var r = new System.Random(3); float R(float a, float b) => a + (float)r.NextDouble() * (b - a);
            for (int i = 0; i < N; i++) { float a = R(-1.3f, 1.3f), d = R(1.4f, 5); at[i] = new Vector3(Mathf.Sin(a) * d, R(-2.2f, 2.4f), Mathf.Cos(a) * d); size[i] = R(0.006f, 0.02f); sway[i] = R(0, 6); int q = i * 4, k = i * 6; uv[q] = new(0, 0); uv[q + 1] = new(0, 1); uv[q + 2] = new(1, 1); uv[q + 3] = new(1, 0); t[k] = q; t[k + 1] = q + 1; t[k + 2] = q + 2; t[k + 3] = q; t[k + 4] = q + 2; t[k + 5] = q + 3; }
            mesh.vertices = v; mesh.uv = uv; mesh.colors = c; mesh.triangles = t; mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 20); Art.Show("Snow", mesh, snow, transform, false);
            name_ = Art.Text("Name", transform, new Vector3(0, 0.10f, 4), 0.085f, Color.white); name_.fontStyle = FontStyle.Normal; name_.fontSize = 160; name_.characterSize = 0.045f; name_.text = "SnowVR"; line = Art.Text("Line", transform, new Vector3(0, -0.42f, 4), 0.02f, Color.white); line.fontStyle = FontStyle.Normal; line.text = "a quiet morning in the mountains";
            ink = new Material(Art.Face.material) { renderQueue = 4030 }; foreach (var x in new[] { name_, line }) x.GetComponent<Renderer>().sharedMaterial = ink; Show(0);
        }

        void Show(float dt)
        {
            float S(float a, float b) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, Clock)); float snowing = S(0.2f, 2) * (1 - S(6.4f, 8.8f)), word = S(1.0f, 3.0f) * (1 - S(6.6f, 8.6f)), small = S(2.2f, 3.8f) * (1 - S(5.6f, 7.2f));
            for (int i = 0; i < N; i++)
            {
                var p = at[i]; p.y -= dt * (0.16f + size[i] * 9); p.x += Mathf.Sin(Clock * 0.7f + sway[i]) * dt * 0.06f; if (p.y < -2.3f) p.y += 4.7f; at[i] = p; var side = Vector3.Cross(Vector3.up, p).normalized * size[i]; var up = Vector3.up * size[i]; int q = i * 4; v[q] = p - side - up; v[q + 1] = p - side + up; v[q + 2] = p + side + up; v[q + 3] = p + side - up; var k = new Color(0.85f, 0.93f, 1, snowing * (0.35f + 0.6f * Mathf.Repeat(sway[i], 1))); c[q] = c[q + 1] = c[q + 2] = c[q + 3] = k;
            }
            mesh.vertices = v; mesh.colors = c; ink.mainTexture = Art.Face.material.mainTexture;
            name_.color = new Color(1, 1, 1, word); line.color = new Color(0.72f, 0.84f, 1, small); name_.transform.localPosition = new Vector3(0, 0.10f + 0.5f * S(5, 9), 4); name_.transform.localScale = Vector3.one * Mathf.Lerp(1.07f, 1, S(1, 4));
        }
        void OnDestroy() { Destroy(mesh); Destroy(snow); Destroy(ink); }
    }
}
