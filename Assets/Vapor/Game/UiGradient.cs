using UnityEngine;
using UnityEngine.UI;

namespace VaporStore
{
    /// Colours the corners of an image; its own colour is multiplied on top.
    public sealed class UiGradient : BaseMeshEffect
    {
        Color topLeft = Color.white, topRight = Color.white, lowLeft = Color.white, lowRight = Color.white;

        public static void Add(Graphic g, Color topLeft, Color topRight, Color lowLeft, Color lowRight)
        {
            var e = g.gameObject.AddComponent<UiGradient>();
            e.topLeft = topLeft; e.topRight = topRight; e.lowLeft = lowLeft; e.lowRight = lowRight;
            g.SetVerticesDirty();
        }

        public static void Down(Graphic g, Color top, Color low) => Add(g, top, top, low, low);

        public override void ModifyMesh(VertexHelper mesh)
        {
            if (!IsActive()) return;
            var r = graphic.rectTransform.rect; var v = new UIVertex();
            for (int i = 0; i < mesh.currentVertCount; i++)
            {
                mesh.PopulateUIVertex(ref v, i);
                float x = Mathf.InverseLerp(r.xMin, r.xMax, v.position.x), y = Mathf.InverseLerp(r.yMin, r.yMax, v.position.y);
                v.color = (Color)v.color * Color.Lerp(Color.Lerp(lowLeft, lowRight, x), Color.Lerp(topLeft, topRight, x), y);
                mesh.SetUIVertex(v, i);
            }
        }
    }
}
