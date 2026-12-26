using VaporStore.Core;
using UnityEngine;
using UnityEngine.UI;

namespace VaporStore
{
    /// The cover of one game, drawn by the same shader as the map, so both always look the same.
    public sealed class VaporCover : MonoBehaviour
    {
        RectTransform rect; Material material;

        public static VaporCover Create(Transform parent, Material source, Vector2 anchor, Vector2 pos, float size) => Create(parent, source, anchor, pos, new Vector2(size, size));

        /// A wide cover has the picture on its left and more background on its right.
        public static VaporCover Create(Transform parent, Material source, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var c = new GameObject("Cover", typeof(RectTransform)).AddComponent<VaporCover>(); c.transform.SetParent(parent, false);
            var image = c.gameObject.AddComponent<RawImage>(); image.raycastTarget = false;
            c.material = new Material(source); image.material = c.material; c.material.SetFloat("_Side", 1); c.material.SetFloat("_Glow", 0);
            c.rect = image.rectTransform; c.rect.anchorMin = c.rect.anchorMax = c.rect.pivot = anchor; c.rect.anchoredPosition = pos; c.rect.sizeDelta = size; c.material.SetFloat("_Wide", size.x / size.y);
            return c;
        }

        public void Show(uint id, bool exists, bool isNew = false, float heat = 0)
        {
            var (x, y) = VaporPlace.Of(id); float count = exists ? 65535 : 0;
            material.SetVector("_Cell", new Vector4(x, y, 0, 0));
            material.SetFloat("_CountHigh", count); material.SetFloat("_CountLow", count);
            material.SetFloat("_NewHigh", isNew ? 0 : 65535); material.SetFloat("_NewLow", isNew ? 0 : 65535); material.SetFloat("_Heat", heat);
            material.SetFloat("_Pixels", rect.rect.height * rect.lossyScale.x);
        }

        void OnDestroy() => Destroy(material);
    }
}
