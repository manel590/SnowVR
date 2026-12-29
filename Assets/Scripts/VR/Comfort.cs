using UnityEngine;

namespace SnowVR
{
    /// <summary>Stops you feeling sick: while you move, the edges of your view show a calm room that stands still, and fades hide every jump.</summary>
    public class Comfort : MonoBehaviour
    {
        public static Comfort I { get; private set; }
        /// <summary>0 off, 1 soft, 2 strong.</summary>
        public static int Edges = 2;
        /// <summary>How open your view is now: tangent of the angle from the middle.</summary>
        public float Open { get; private set; } = 2;
        public Transform head; Renderer edges, core, veil; float amount, wanted, fade; Color colour = Color.black; MaterialPropertyBlock block;
        public float Fade => fade;

        void Awake() { I = this; Edges = PlayerPrefs.GetInt("snow_edges3", 2); }
        void Start() { edges = Frame("Edges", 0, Art.I.veilEdge); var solid = new Material(Art.I.veilEdge) { renderQueue = 1900 }; solid.SetFloat("_Solid", 1); solid.SetFloat("_Src", 1); solid.SetFloat("_Dst", 0); solid.SetFloat("_ZTest", 4); solid.SetFloat("_ZWrite", 1); core = Frame("EdgesCore", 1, solid); veil = Sheet("Fade", 0.22f, 2, Art.I.veilFade); }

        Renderer Sheet(string name, float z, float size, Material m)
        {
            var k = new MeshKit(); float h = size / 2; k.Quad(new(-h, -h, 0), new(-h, h, 0), new(h, h, 0), new(h, -h, 0), true); var go = Art.Show(name, k.Build(name), m, head, false); go.transform.localPosition = new Vector3(0, 0, z); var r = go.GetComponent<Renderer>(); r.enabled = false; return r;
        }

        Renderer Frame(string name, int ring, Material mat)
        {
            const int N = 48; var k = new MeshKit(); for (int r = 0; r < 3; r++) for (int i = 0; i <= N; i++) { float a = i * 2 * Mathf.PI / N; k.v.Add(new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0)); k.n.Add(Vector3.back); k.c.Add(Color.white); k.uv.Add(new Vector2(r, 0)); }
            for (int r = ring; r <= ring; r++) for (int i = 0; i < N; i++) { int a = r * (N + 1) + i, b = a + N + 1; k.t.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 }); }
            var mesh = k.Build(name); mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 12); var go = Art.Show(name, mesh, mat, head, false); go.transform.localPosition = new Vector3(0, 0, 1); var x = go.GetComponent<Renderer>(); x.enabled = false; return x;
        }

        /// <summary>A very short dark moment that hides a jump of the view.</summary>
        public void Blink() { if (fade > 0.05f) return; colour = Color.black; StartCoroutine(Blinking()); }
        System.Collections.IEnumerator Blinking() { int my = ++turn; fade = 0.85f; yield return null; yield return null; while (my == turn && fade > 0) { fade = Mathf.MoveTowards(fade, 0, Time.deltaTime / 0.16f); yield return null; } }

        public static void Moving(float how) { if (I != null) I.wanted = Mathf.Max(I.wanted, how); }
        int turn;
        public void Black() => Solid(Color.black);
        public void Solid(Color c) { turn++; colour = c; fade = 1; }
        /// <summary>A newer fade always wins over an older one.</summary>
        public System.Collections.IEnumerator FadeTo(float to, float seconds, Color? c = null) { int my = ++turn; if (c.HasValue) colour = c.Value; while (my == turn && !Mathf.Approximately(fade, to)) { fade = Mathf.MoveTowards(fade, to, Time.deltaTime / seconds); yield return null; } }

        void LateUpdate()
        {
            block ??= new MaterialPropertyBlock(); float to = Edges == 0 ? 0 : Mathf.Clamp01(wanted); amount = Mathf.MoveTowards(amount, to, Time.deltaTime * (to > amount ? 3.5f : 1.2f)); wanted = 0;
            // Soft: you still see 80 degrees. Strong: 62 degrees, enough to ski, and the edges of your eyes see nothing rushing past.
            Open = Mathf.Lerp(1.75f, Edges == 1 ? 0.84f : 0.60f, Mathf.SmoothStep(0, 1, amount)); edges.enabled = core.enabled = amount > 0.01f; Shader.SetGlobalMatrix("_Room", transform.worldToLocalMatrix); block.SetColor("_Color", new Color(0.030f, 0.042f, 0.062f, Mathf.Clamp01(amount * 8))); block.SetFloat("_In", Open); block.SetFloat("_Soft", Edges == 1 ? 0.55f : 0.36f); edges.SetPropertyBlock(block); core.SetPropertyBlock(block);
            Show(veil, fade, colour);
        }
        void Show(Renderer r, float a, Color c) { r.enabled = a > 0.01f; c.a = a; block.SetColor("_Color", c); r.SetPropertyBlock(block); }
    }
}
