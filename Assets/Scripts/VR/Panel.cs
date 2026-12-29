using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

namespace SnowVR
{
    /// <summary>A calm, rounded sign with soft buttons. Point at a button and pull the trigger.</summary>
    public class Panel : MonoBehaviour
    {
        public class Button { public Rect area; public Func<string> label; public Action act; public Image back, ring; public Text text; public Color colour; public Func<bool> chosen, open; public float glow; }
        public static readonly List<Panel> All = new();
        public readonly List<Button> buttons = new();
        readonly List<(Text t, Func<string> f)> live = new();
        RectTransform canvas; float next; Vector2 size;
        Button hot; float hotUntil;

        public static readonly Color Night = new(0.030f, 0.046f, 0.075f, 0.94f), Soft = new(0.115f, 0.155f, 0.220f), Ice = new(0.80f, 0.91f, 1f), White = new(0.96f, 0.98f, 1f), Quiet = new(0.62f, 0.72f, 0.84f), Ink = new(0.04f, 0.07f, 0.12f);

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        // ---------- round shapes ----------

        const int Px = 96, Edge = 46; static Sprite round, ringed;
        static Sprite Shape(bool hollow)
        {
            var t = new Texture2D(Px, Px, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 4, hideFlags = HideFlags.HideAndDontSave }; var c = new Color32[Px * Px];
            for (int y = 0; y < Px; y++) for (int x = 0; x < Px; x++) { float d = Edge - new Vector2(Mathf.Max(0, Mathf.Abs(x + 0.5f - Px / 2f) - (Px / 2f - Edge)), Mathf.Max(0, Mathf.Abs(y + 0.5f - Px / 2f) - (Px / 2f - Edge))).magnitude, a = Mathf.Clamp01(d); if (hollow) a *= Mathf.Clamp01(6.5f - d); c[y * Px + x] = new Color32(255, 255, 255, (byte)(a * 255)); }
            t.SetPixels32(c); t.Apply(); return Sprite.Create(t, new Rect(0, 0, Px, Px), Vector2.one * 0.5f, 100, 0, SpriteMeshType.FullRect, Vector4.one * (Edge + 1));
        }

        Image Rounded(string name, Rect r, float radius, Color c, bool hollow = false)
        {
            var i = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>(); i.rectTransform.SetParent(canvas, false); i.rectTransform.anchoredPosition = new Vector2(r.x, r.y) * 1000; i.rectTransform.sizeDelta = new Vector2(r.width, r.height) * 1000;
            i.sprite = hollow ? ringed != null ? ringed : ringed = Shape(true) : round != null ? round : round = Shape(false); i.type = Image.Type.Sliced; i.pixelsPerUnitMultiplier = (Edge + 1) / (radius * 1000); i.color = c; i.raycastTarget = false; return i;
        }

        /// <summary>Size in metres. The sign is read from its -z side.</summary>
        public static Panel Make(string name, Vector3 at, Quaternion turn, Vector2 size, string title)
        {
            var p = new GameObject("Panel " + name).AddComponent<Panel>(); p.transform.SetPositionAndRotation(at, turn); p.size = size;
            var c = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas)); c.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace; p.canvas = (RectTransform)c.transform; p.canvas.SetParent(p.transform, false); p.canvas.sizeDelta = size * 1000; p.canvas.localScale = Vector3.one * 0.001f;
            p.Rounded("Rim", new Rect(0, 0, size.x + 0.006f, size.y + 0.006f), 0.063f, new Color(0.55f, 0.70f, 0.88f, 0.30f)); p.Rounded("Board", new Rect(0, 0, size.x, size.y), 0.060f, Night);
            if (title != "") p.Label(title, new Rect(0, size.y / 2 - 0.115f, size.x - 0.14f, 0.12f), 72, White);
            return p;
        }

        public Text Label(string s, Rect r, int font, Color? c = null, Func<string> f = null, TextAnchor at = TextAnchor.MiddleCenter)
        {
            var t = new GameObject("Text", typeof(RectTransform), typeof(Text)).GetComponent<Text>(); t.rectTransform.SetParent(canvas, false); t.rectTransform.anchoredPosition = new Vector2(r.x, r.y) * 1000; t.rectTransform.sizeDelta = new Vector2(r.width, r.height) * 1000;
            t.font = Art.Face; t.fontSize = font; t.alignment = at; t.color = c ?? White; t.supportRichText = true; t.raycastTarget = false; t.verticalOverflow = VerticalWrapMode.Overflow; t.lineSpacing = 0.95f; t.text = f != null ? f() : s; if (f != null) live.Add((t, f)); return t;
        }

        /// <summary>x, y = middle of the button, metres from the middle of the sign. chosen: draws a bright ring. open: false = it looks asleep.</summary>
        public Button Add(Rect r, Func<string> label, Action act, Color colour, int font = 52, Func<bool> chosen = null, Func<bool> open = null, TextAnchor at = TextAnchor.MiddleCenter)
        {
            float radius = Mathf.Min(0.038f, r.height * 0.42f); var ring = Rounded("Ring", new Rect(r.x, r.y, r.width + 0.018f, r.height + 0.018f), radius + 0.009f, Ice, true); var img = Rounded("Button", r, radius, colour); bool bright = colour.r * 0.3f + colour.g * 0.6f + colour.b * 0.1f > 0.55f;
            var b = new Button { area = r, label = label, act = act, back = img, ring = ring, colour = colour, chosen = chosen, open = open }; b.text = Label("", new Rect(r.x, r.y, r.width - (at == TextAnchor.MiddleCenter ? 0.02f : 0.07f), r.height), font, bright ? Ink : White, null, at); b.text.text = label(); buttons.Add(b); Paint(b, 0); return b;
        }

        /// <summary>A setting: its name on the left, how it is now on the right.</summary>
        public void Row(float y, float high, string name, Func<string> now, Action act)
        {
            var r = new Rect(0, y, size.x - 0.12f, high); Add(r, () => name, act, Soft, 42, null, null, TextAnchor.MiddleLeft); Label("", new Rect(0, y, r.width - 0.07f, high), 42, Ice, now, TextAnchor.MiddleRight);
        }

        void Paint(Button b, float dt)
        {
            b.glow = Mathf.MoveTowards(b.glow, b == hot && Time.unscaledTime < hotUntil ? 1 : 0, dt * 7); float k = Mathf.SmoothStep(0, 1, b.glow); bool open = b.open == null || b.open(); var c = Color.Lerp(b.colour, Color.white, k * 0.16f); c.a = open ? 1 : 0.30f; b.back.color = c;
            var s = Vector3.one * (1 + 0.025f * k); b.back.rectTransform.localScale = b.text.rectTransform.localScale = b.ring.rectTransform.localScale = s; b.ring.enabled = b.chosen != null && b.chosen(); var tc = b.text.color; tc.a = open ? 1 : 0.45f; b.text.color = tc;
        }

        void Update()
        {
            foreach (var b in buttons) Paint(b, Time.unscaledDeltaTime); next -= Time.unscaledDeltaTime; if (next > 0) return; next = 0.2f; Refresh();
        }
        public void Refresh() { foreach (var b in buttons) { var s = b.label(); if (b.text.text != s) b.text.text = s; } foreach (var (t, f) in live) { var s = f(); if (t.text != s) t.text = s; } }

        /// <summary>"SNOW STORM" becomes "Snow storm".</summary>
        public static string Nice(string s) { if (string.IsNullOrEmpty(s)) return s; s = s.ToLower(CultureInfo.InvariantCulture); return char.ToUpper(s[0], CultureInfo.InvariantCulture) + s[1..]; }

        /// <summary>Which button does this ray point at, on any sign?</summary>
        public static bool Hit(Ray ray, out Panel panel, out Button button, out float distance)
        {
            panel = null; button = null; distance = 6;
            foreach (var p in All)
            {
                var plane = new Plane(-p.transform.forward, p.transform.position); if (!plane.Raycast(ray, out float d) || d > distance || d > 6) continue; var q = p.transform.InverseTransformPoint(ray.GetPoint(d)); if (Mathf.Abs(q.x) > p.size.x / 2 + 0.03f || Mathf.Abs(q.y) > p.size.y / 2 + 0.03f) continue;
                panel = p; button = null; distance = d; foreach (var b in p.buttons) if (Mathf.Abs(q.x - b.area.x) < b.area.width / 2 && Mathf.Abs(q.y - b.area.y) < b.area.height / 2) button = b;
            }
            if (button != null) { panel.hot = button; panel.hotUntil = Time.unscaledTime + 0.06f; }
            return panel != null;
        }

        public void Press(Button b) { Art.Play("click", transform.position, 0.6f); b.act?.Invoke(); if (this != null) Refresh(); }
        /// <summary>For tests: press the button whose text contains this.</summary>
        public static bool PressText(string s) { foreach (var p in All.ToArray()) foreach (var b in p.buttons.ToArray()) if (b.label().IndexOf(s, StringComparison.OrdinalIgnoreCase) >= 0) { p.Press(b); return true; } return false; }
    }
}
