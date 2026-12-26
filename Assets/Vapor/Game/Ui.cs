using UnityEngine;
using UnityEngine.UI;

namespace VaporStore
{
    /// Makes the parts of the screen in code.
    public static class Ui
    {
        static readonly Vector2 Middle = new Vector2(.5f, .5f);

        static Font mono;
        /// The font of the code editor. A browser has no fonts to borrow, so the web build brings its own.
#if UNITY_WEBGL && !UNITY_EDITOR
        public static Font Mono => mono != null ? mono : mono = Resources.Load<Font>("RobotoMono-Regular");
#else
        public static Font Mono => mono != null ? mono : mono = Font.CreateDynamicFontFromOSFont(new[] { "Menlo", "Consolas", "DejaVu Sans Mono", "Courier New" }, 16);
#endif

        static Font sans;
        /// The font of everything else. The built-in one borrows Cyrillic letters from the computer, which a browser does not allow.
#if UNITY_WEBGL && !UNITY_EDITOR
        public static Font Sans => sans != null ? sans : sans = Resources.Load<Font>("VaporSans-Regular");
#else
        public static Font Sans => sans != null ? sans : sans = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
#endif

        public static GameObject Canvas(string name, int order)
        {
            var go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler));
            var c = go.GetComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = order;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = 1;
            return go;
        }

        /// Gives a part of the screen its own mesh, so that a change in it does not rebuild all the others.
        public static void Isolate(Component part) => part.gameObject.AddComponent<Canvas>();

        public static Image Panel(Transform parent, Color c, Vector2 pos, Vector2 size)
        {
            var i = new GameObject("Panel", typeof(Image)).GetComponent<Image>();
            i.transform.SetParent(parent, false); i.color = c; i.raycastTarget = false;
            var r = i.rectTransform; r.anchorMin = r.anchorMax = r.pivot = Middle; r.anchoredPosition = pos; r.sizeDelta = size;
            return i;
        }

        static Sprite round, tick, dot;
        /// Gives a panel round corners.
        public static Image Round(Image i)
        {
            if (round == null) round = Draw(64, 200, 24, p => 16 - (new Vector2(Mathf.Max(0, Mathf.Abs(p.x - 32) - 16), Mathf.Max(0, Mathf.Abs(p.y - 32) - 16))).magnitude);
            i.sprite = round; i.type = Image.Type.Sliced; return i;
        }
        public static Image Dot(Image i) { if (dot == null) dot = Draw(64, 100, 0, p => 31 - (p - new Vector2(32, 32)).magnitude); i.sprite = dot; return i; }
        /// Makes a panel a tick. Not every font has one.
        public static Image Tick(Image i)
        {
            if (tick == null) tick = Draw(64, 100, 0, p => 5 - Mathf.Min(Away(p, new Vector2(9, 33), new Vector2(25, 16)), Away(p, new Vector2(25, 16), new Vector2(55, 50))));
            i.sprite = tick; return i;
        }
        static float Away(Vector2 p, Vector2 a, Vector2 b) => (p - a - (b - a) * Mathf.Clamp01(Vector2.Dot(p - a, b - a) / (b - a).sqrMagnitude)).magnitude;
        /// A white shape: `inside` says how many pixels a point is inside it.
        static Sprite Draw(int size, float perUnit, float border, System.Func<Vector2, float> inside)
        {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear }; var c = new Color32[size * size];
            for (int i = 0; i < c.Length; i++) c[i] = new Color32(255, 255, 255, (byte)(255 * Mathf.Clamp01(inside(new Vector2(i % size + .5f, i / size + .5f)) + .5f)));
            t.SetPixels32(c); t.Apply(true, true);
            return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(.5f, .5f), perUnit, 0, SpriteMeshType.FullRect, Vector4.one * border);
        }

        /// One picture of Art/VaporIcons.png, counted from the upper left.
        public static RawImage Icon(Transform parent, Texture sheet, int index, Vector2 anchor, Vector2 pos, float size)
        {
            var i = new GameObject("Icon", typeof(RawImage)).GetComponent<RawImage>();
            i.transform.SetParent(parent, false); i.texture = sheet; i.raycastTarget = false;
            Picture(i, index);
            var r = i.rectTransform; r.anchorMin = r.anchorMax = r.pivot = anchor; r.anchoredPosition = pos; r.sizeDelta = new Vector2(size, size);
            return i;
        }

        public static void Picture(RawImage i, int index) => i.uvRect = new Rect(index % 16 / 16f, 1 - (index / 16 + 1) / 9f, 1 / 16f, 1 / 9f);

        public static Text Label(Transform parent, int size, TextAnchor anchor)
        {
            var t = new GameObject("Text", typeof(Text)).GetComponent<Text>();
            t.transform.SetParent(parent, false);
            t.font = Sans;
            t.fontSize = size; t.alignment = anchor; t.fontStyle = FontStyle.Bold; t.raycastTarget = false;
            var r = t.rectTransform; r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero;
            return t;
        }

        public static Text Place(Text t, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var r = t.rectTransform; r.anchorMin = r.anchorMax = r.pivot = anchor; r.anchoredPosition = pos; r.sizeDelta = size;
            return t;
        }
    }
}
