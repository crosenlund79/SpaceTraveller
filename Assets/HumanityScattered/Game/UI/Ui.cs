using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace HumanityScattered.UI
{
    /// <summary>Interface palette. Cyan-white for information, amber for attention, red for danger.</summary>
    public static class Tone
    {
        public static readonly Color Text = new Color32(0xD6, 0xE4, 0xE6, 0xFF), Dim = new Color32(0x86, 0x9A, 0xA0, 0xFF), Accent = new Color32(0xF2, 0xA0, 0x3D, 0xFF), Info = new Color32(0x7F, 0xD6, 0xD8, 0xFF), Good = new Color32(0x6F, 0xE0, 0xA0, 0xFF), Bad = new Color32(0xFF, 0x5A, 0x3C, 0xFF), Panel = new Color32(0x0A, 0x10, 0x14, 0xF8), Line = new Color32(0x4A, 0x64, 0x6C, 0xB0), Button = new Color32(0x1A, 0x26, 0x2C, 0xF0);
        public static Color A(this Color c, float a) { c.a = a; return c; }
    }

    /// <summary>Small helpers that build uGUI elements in code with one consistent style.</summary>
    public static class Ui
    {
        public static GameAssets Assets; static Sprite ring, dot, thinRing, diamond;
        public static Sprite Ring => ring ? ring : ring = Shape(128, r => Band(r, 0.93f, 0.035f)); public static Sprite ThinRing => thinRing ? thinRing : thinRing = Shape(256, r => Band(r, 0.965f, 0.011f)); public static Sprite Dot => dot ? dot : dot = Shape(32, r => Mathf.Clamp01((0.85f - r) * 12));
        static Sprite disc; public static Sprite Disc => disc ? disc : disc = Shape(256, r => Mathf.Clamp01((0.99f - r) * 100)); /// <summary>A broad ring between two radii, for wheels.</summary>
        public static Sprite Band(int size, float inner, float outer) => Shape(size, r => Mathf.Clamp01((r - inner) * size * 0.4f) * Mathf.Clamp01((outer - r) * size * 0.4f));
        public static Sprite Diamond => diamond ? diamond : diamond = Make(64, (x, y) => Mathf.Clamp01((0.08f - Mathf.Abs(Mathf.Abs(x) + Mathf.Abs(y) - 0.85f)) * 20));
        static float Band(float r, float c, float w) => Mathf.Clamp01((w - Mathf.Abs(r - c)) / 0.02f + 0.2f);
        static Sprite Shape(int n, System.Func<float, float> f) => Make(n, (x, y) => f(Mathf.Sqrt(x * x + y * y)));
        static Sprite Make(int n, System.Func<float, float, float> f)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp }; var p = new Color32[n * n]; for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) p[y * n + x] = new Color(1, 1, 1, f((x + .5f) / n * 2 - 1, (y + .5f) / n * 2 - 1)); t.SetPixels32(p); t.Apply(true, true); return Sprite.Create(t, new Rect(0, 0, n, n), Vector2.one / 2, 100, 0, SpriteMeshType.FullRect);
        }

        public static RectTransform Node(string n, Transform parent) { var go = new GameObject(n, typeof(RectTransform)); go.transform.SetParent(parent, false); return (RectTransform)go.transform; }
        public static T Place<T>(T g, Vector2 anchor, Vector2 pos, Vector2 size, Vector2? pivot = null) where T : Component { var r = (RectTransform)g.transform; r.anchorMin = r.anchorMax = anchor; r.pivot = pivot ?? anchor; r.sizeDelta = size; r.anchoredPosition = pos; return g; }
        public static T Fill<T>(T g, float l = 0, float b = 0, float r = 0, float t = 0) where T : Component { var q = (RectTransform)g.transform; q.anchorMin = Vector2.zero; q.anchorMax = Vector2.one; q.offsetMin = new Vector2(l, b); q.offsetMax = new Vector2(-r, -t); return g; }

        public static Canvas Overlay(string n, int order, bool raycast = false)
        {
            var go = new GameObject(n); var c = go.AddComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = order; var s = go.AddComponent<CanvasScaler>(); s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; s.referenceResolution = new Vector2(1920, 1080); s.matchWidthOrHeight = 1; if (raycast) go.AddComponent<GraphicRaycaster>(); return c;
        }

        /// <summary>World-space panel: size in metres, laid out in 'pixels'.</summary>
        public static Canvas World(string n, Transform parent, Vector3 pos, Quaternion rot, Vector2 metres, float pixelsPerMetre)
        {
            var go = new GameObject(n); go.transform.SetParent(parent, false); var c = go.AddComponent<Canvas>(); c.renderMode = RenderMode.WorldSpace; go.AddComponent<CanvasScaler>().dynamicPixelsPerUnit = 2; var r = (RectTransform)go.transform; r.sizeDelta = metres * pixelsPerMetre; r.localPosition = pos; r.localRotation = rot; r.localScale = Vector3.one / pixelsPerMetre; return c;
        }

        public static Image Box(Transform p, Color c, string n = "Box") { var i = Node(n, p).gameObject.AddComponent<Image>(); i.color = c; i.raycastTarget = false; return i; }
        public static Image Icon(Transform p, Sprite s, Color c, string n = "Icon") { var i = Box(p, c, n); i.sprite = s; return i; }
        public enum Face { Body, Bold, Heading, Mono }
        public static Text Label(Transform p, string s, int size, Color c, TextAnchor a = TextAnchor.MiddleLeft, Face f = Face.Body, string n = "Text")
        {
            var t = Node(n, p).gameObject.AddComponent<Text>(); t.font = f == Face.Mono ? Assets.mono : f == Face.Bold ? Assets.headingBold : f == Face.Heading ? Assets.heading : Assets.body; t.text = s; t.fontSize = size; t.color = c; t.alignment = a; t.raycastTarget = false; t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow; return t;
        }
        public static void Shadow(Graphic g) { var s = g.gameObject.AddComponent<Shadow>(); s.effectColor = new Color(0, 0, 0, 0.7f); s.effectDistance = new Vector2(1.5f, -1.5f); }

        public static Image Panel(Transform p, string n, string title = null)
        {
            var i = Box(p, Tone.Panel, n); i.raycastTarget = true; var line = Box(i.transform, Tone.Accent); var r = (RectTransform)line.transform; r.anchorMin = new Vector2(0, 1); r.anchorMax = new Vector2(1, 1); r.pivot = new Vector2(0.5f, 1); r.sizeDelta = new Vector2(0, 2); if (title != null) Place(Label(i.transform, title, 28, Tone.Text, TextAnchor.MiddleLeft, Face.Bold), new Vector2(0, 1), new Vector2(24, -14), new Vector2(500, 36)); return i;
        }

        public static Button Button(Transform p, string s, System.Action click, int size = 22)
        {
            var i = Box(p, Tone.Button, "Button " + s); i.raycastTarget = true; var b = i.gameObject.AddComponent<Button>(); var cb = b.colors; cb.normalColor = Color.white; cb.highlightedColor = new Color(1.9f, 1.7f, 1.3f); cb.pressedColor = new Color(2.4f, 1.9f, 1.2f); cb.selectedColor = Color.white; cb.disabledColor = new Color(1, 1, 1, 0.35f); cb.fadeDuration = 0.07f; b.colors = cb; b.navigation = new Navigation { mode = Navigation.Mode.None }; Fill(Label(i.transform, s, size, Tone.Text, TextAnchor.MiddleCenter, Face.Heading)); b.onClick.AddListener(() => { Clicked?.Invoke(); click(); }); return b;
        }
        public static event System.Action Clicked; public static void ResetStatics() { Clicked = null; }

        public static Slider Slider(Transform p, float min, float max, float v, System.Action<float> change)
        {
            var root = Node("Slider", p); var s = root.gameObject.AddComponent<Slider>(); var back = Box(root, Tone.Line.A(0.5f)); back.raycastTarget = true; Fill(back, 0, 8, 0, 8); var area = Fill(Node("Fill area", root), 0, 8, 0, 8); var fill = Box(area, Tone.Accent.A(0.85f)); Fill(fill); var ha = Fill(Node("Handle area", root)); var h = Box(ha, Tone.Text); h.raycastTarget = true; ((RectTransform)h.transform).sizeDelta = new Vector2(8, 0); s.fillRect = (RectTransform)fill.transform; s.handleRect = (RectTransform)h.transform; s.targetGraphic = h; s.minValue = min; s.maxValue = max; s.value = v; s.navigation = new Navigation { mode = Navigation.Mode.None }; s.onValueChanged.AddListener(x => change(x)); return s;
        }
    }

    /// <summary>Anti-aliased polyline graphic for orbits, brackets and gauges.</summary>
    public sealed class LineGraphic : MaskableGraphic
    {
        public struct Seg { public Vector2 a, b; public float w; public Color c; }
        public readonly List<Seg> segs = new List<Seg>();
        public void Clear() { segs.Clear(); SetVerticesDirty(); }
        public void Line(Vector2 a, Vector2 b, float w, Color c) => segs.Add(new Seg { a = a, b = b, w = w, c = c });
        public void Circle(Vector2 o, float r, float w, Color c, int n = 96, float from = 0, float to = 360, bool dash = false)
        {
            Vector2 P(int i) { float a = Mathf.Lerp(from, to, i / (float)n) * Mathf.Deg2Rad; return o + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r; }
            for (int i = 0; i < n; i++) if (!dash || i % 2 == 0) Line(P(i), P(i + 1), w, c);
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            foreach (var s in segs)
            {
                Vector2 d = (s.b - s.a).normalized, n = new Vector2(-d.y, d.x) * (s.w * 0.5f), f = n.normalized * 0.8f; int i = vh.currentVertCount; Color z = s.c * color; Color t = z.A(0);
                vh.AddVert(s.a - n - f, t, Vector4.zero); vh.AddVert(s.b - n - f, t, Vector4.zero); vh.AddVert(s.a - n, z, Vector4.zero); vh.AddVert(s.b - n, z, Vector4.zero); vh.AddVert(s.a + n, z, Vector4.zero); vh.AddVert(s.b + n, z, Vector4.zero); vh.AddVert(s.a + n + f, t, Vector4.zero); vh.AddVert(s.b + n + f, t, Vector4.zero);
                for (int k = 0; k < 6; k += 2) { vh.AddTriangle(i + k, i + k + 2, i + k + 3); vh.AddTriangle(i + k, i + k + 3, i + k + 1); }
            }
        }
    }
}
