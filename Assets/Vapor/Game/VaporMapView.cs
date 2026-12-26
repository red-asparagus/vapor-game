using VaporStore.Core;
using UnityEngine;
using UnityEngine.UI;

namespace VaporStore
{
    /// Shows the store and zooms: all games, or a few covers around the mouse.
    public sealed class VaporMapView : MonoBehaviour
    {
        public double Side { get; private set; } = 3;
        public bool Zoomed { get; private set; }
        static readonly int Cell = Shader.PropertyToID("_Cell"), SideId = Shader.PropertyToID("_Side"), CountHigh = Shader.PropertyToID("_CountHigh"), CountLow = Shader.PropertyToID("_CountLow"), NewHigh = Shader.PropertyToID("_NewHigh"), NewLow = Shader.PropertyToID("_NewLow"), Pixels = Shader.PropertyToID("_Pixels");
        RectTransform rect; Material material;
        double x, y;
        const float NewSeconds = 1;
        readonly System.Collections.Generic.Queue<(float At, long Count)> past = new System.Collections.Generic.Queue<(float, long)>();
        long newAfter = -1, last, far; Material source;
        /// Games that are in the store before older ones: the shader only knows how many there are.
        readonly System.Collections.Generic.List<VaporCover> early = new System.Collections.Generic.List<VaporCover>(); const int MostEarly = 64;
        const double Closest = 5;

        public void Init(Material covers)
        {
            source = covers; gameObject.AddComponent<RectMask2D>();
            var image = gameObject.AddComponent<RawImage>(); image.raycastTarget = false;
            material = new Material(source); image.material = material; rect = image.rectTransform;
        }

        static double Fit(long count) => System.Math.Min(VaporPlace.Side, System.Math.Max(2, System.Math.Ceiling(System.Math.Sqrt(count + 1)) * 1.02));

        public bool Contains(Vector2 pointer) => RectTransformUtility.RectangleContainsScreenPoint(rect, pointer);

        /// 0 to 1 from the upper left corner.
        Vector2 Part(Vector2 pointer)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, pointer, null, out var p);
            return new Vector2((p.x - rect.rect.xMin) / rect.rect.width, 1 - (p.y - rect.rect.yMin) / rect.rect.height);
        }

        public uint IdAt(Vector2 pointer)
        {
            var p = Part(pointer);
            int Clamp(double v) => (int)System.Math.Max(0, System.Math.Min(VaporPlace.Side - 1, System.Math.Floor(v)));
            return VaporPlace.IdAt(Clamp(x + p.x * Side), Clamp(y + p.y * Side));
        }

        /// Where a game stands on the screen; games outside of the picture are at its edge.
        public Vector2 PointOf(uint id, out float cell)
        {
            var (cx, cy) = VaporPlace.Of(id); var r = rect.rect; cell = (float)(r.width * rect.lossyScale.x / Side);
            float px = Mathf.Clamp01((float)((cx + .5 - x) / Side)), py = Mathf.Clamp01((float)((cy + .5 - y) / Side));
            return rect.TransformPoint(new Vector2(Mathf.Lerp(r.xMin, r.xMax, px), Mathf.Lerp(r.yMax, r.yMin, py)));
        }

        /// A game is new for one second. After that there are newer ones.
        void Age(long count)
        {
            if (newAfter < 0 || count < last) { past.Clear(); newAfter = count; }
            last = count; past.Enqueue((Time.time, count));
            while (past.Peek().At < Time.time - NewSeconds) newAfter = past.Dequeue().Count;
            material.SetFloat(NewHigh, newAfter / 65536); material.SetFloat(NewLow, newAfter % 65536);
        }

        public void WholeStore() => Zoomed = false;

        /// Zooms to one game.
        public void LookAt(uint id) { var (cx, cy) = VaporPlace.Of(id); Side = System.Math.Min(Closest, Fit(far)); x = cx + .5 - Side / 2; y = cy + .5 - Side / 2; Zoomed = Side < Fit(far); }

        public void Show(VaporState s, VaporInput input)
        {
            long count = s.Unbroken; far = count; foreach (long id in s.Data.Early) far = System.Math.Max(far, id);
            double fit = Fit(far);
            if (input.Scroll != 0 && Contains(input.Pointer))
            {
                double side = System.Math.Max(System.Math.Min(Closest, fit), Side * System.Math.Pow(1.3, -input.Scroll));
                if (side >= fit) Zoomed = false;
                else
                {
                    var p = Part(input.Pointer); // the game under the mouse stays there
                    x += p.x * (Side - side); y += p.y * (Side - side); Side = side; Zoomed = true;
                }
            }
            if (input.Back) Zoomed = false;
            if (Zoomed)
            {
                x = System.Math.Max(0, System.Math.Min(fit - Side, x)); y = System.Math.Max(0, System.Math.Min(fit - Side, y));
            }
            else
            {
                double t = 1 - System.Math.Exp(-7 * Time.deltaTime);
                Side += (fit - Side) * t; x -= x * t; y -= y * t;
            }
            double cx = System.Math.Floor(x), cy = System.Math.Floor(y);
            material.SetVector(Cell, new Vector4((float)cx, (float)cy, (float)(x - cx), (float)(y - cy)));
            material.SetFloat(SideId, (float)Side);
            Age(count);
            material.SetFloat(CountHigh, count / 65536); material.SetFloat(CountLow, count % 65536);
            material.SetFloat(Pixels, rect.rect.width * rect.lossyScale.x);
            int shown = System.Math.Min(MostEarly, s.Data.Early.Count); float size = (float)(rect.rect.width / Side);
            while (early.Count < shown) early.Add(VaporCover.Create(transform, source, new Vector2(0, 1), Vector2.zero, size));
            for (int i = 0; i < early.Count; i++)
            {
                bool there = i < shown; if (early[i].gameObject.activeSelf != there) early[i].gameObject.SetActive(there); if (!there) continue;
                var id = (uint)s.Data.Early[i]; var (ex, ey) = VaporPlace.Of(id); var r = (RectTransform)early[i].transform;
                r.sizeDelta = new Vector2(size, size); r.anchoredPosition = new Vector2((float)((ex - x) * size), (float)((y - ey) * size)); early[i].Show(id, true);
            }
        }

        void OnDestroy() => Destroy(material);
    }
}
