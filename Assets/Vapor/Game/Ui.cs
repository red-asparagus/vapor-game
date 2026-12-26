using UnityEngine;
using UnityEngine.UI;

namespace VaporStore
{
    /// Makes the parts of the screen in code.
    public static class Ui
    {
        static readonly Vector2 Middle = new Vector2(.5f, .5f);

        static Font mono;
        /// The font of the code editor.
        public static Font Mono => mono != null ? mono : mono = Font.CreateDynamicFontFromOSFont(new[] { "Menlo", "Consolas", "DejaVu Sans Mono", "Courier New" }, 16);

        public static GameObject Canvas(string name, int order)
        {
            var go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler));
            var c = go.GetComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = order;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = 1;
            return go;
        }

        public static Image Panel(Transform parent, Color c, Vector2 pos, Vector2 size)
        {
            var i = new GameObject("Panel", typeof(Image)).GetComponent<Image>();
            i.transform.SetParent(parent, false); i.color = c; i.raycastTarget = false;
            var r = i.rectTransform; r.anchorMin = r.anchorMax = r.pivot = Middle; r.anchoredPosition = pos; r.sizeDelta = size;
            return i;
        }

        /// One picture of Art/VaporIcons.png, counted from the upper left.
        public static RawImage Icon(Transform parent, Texture sheet, int index, Vector2 anchor, Vector2 pos, float size)
        {
            var i = new GameObject("Icon", typeof(RawImage)).GetComponent<RawImage>();
            i.transform.SetParent(parent, false); i.texture = sheet; i.raycastTarget = false;
            i.uvRect = new Rect(index % 16 / 16f, 1 - (index / 16 + 1) / 9f, 1 / 16f, 1 / 9f);
            var r = i.rectTransform; r.anchorMin = r.anchorMax = r.pivot = anchor; r.anchoredPosition = pos; r.sizeDelta = new Vector2(size, size);
            return i;
        }

        public static Text Label(Transform parent, int size, TextAnchor anchor)
        {
            var t = new GameObject("Text", typeof(Text)).GetComponent<Text>();
            t.transform.SetParent(parent, false);
            t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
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
