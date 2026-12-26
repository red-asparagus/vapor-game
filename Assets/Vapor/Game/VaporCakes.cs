using VaporStore.Core;
using UnityEngine;
using UnityEngine.UI;

namespace VaporStore
{
    /// New games leave the Publish button like hot cakes and fly, steaming, to the store.
    public sealed class VaporCakes : MonoBehaviour
    {
        sealed class Cake { public VaporCover Cover; public RawImage Steam; public uint Id; public float Age = 9, Turn; public Vector2 From; }

        const int Most = 16;
        const float Flight = .75f, SteamTime = 1.1f, Size = 120, Pause = .07f;
        readonly Cake[] cakes = new Cake[Most];
        VaporStorePage map; RectTransform oven;
        int next, left; long last; float nextBake;

        public void Init(VaporStorePage shelf, RectTransform code, Material source, Texture icons, int steamIcon)
        {
            map = shelf; oven = code; var mid = new Vector2(.5f, .5f);
            for (int i = 0; i < Most; i++)
            {
                var c = cakes[i] = new Cake();
                c.Steam = Ui.Icon(transform, icons, steamIcon, mid, Vector2.zero, 80);
                c.Cover = VaporCover.Create(transform, source, mid, Vector2.zero, Size);
            }
            Clear();
        }

        public void Clear() { left = 0; foreach (var c in cakes) { c.Age = 9; c.Cover.gameObject.SetActive(false); c.Steam.gameObject.SetActive(false); } }

        /// Late in the game only a few of the new games are shown: a constant stream.
        public void Bake(long before, long now) { last = now; left = (int)System.Math.Min(8, now - before); }

        void Launch(long id)
        {
            var c = cakes[next]; next = (next + 1) % Most;
            var r = oven.rect; c.From = oven.TransformPoint(new Vector2(r.xMax * Random.Range(.8f, 1), r.yMax * Random.Range(-.3f, .8f)));
            c.Id = (uint)id; c.Age = 0; c.Turn = Random.Range(-28f, 28f);
            c.Cover.gameObject.SetActive(true); c.Steam.gameObject.SetActive(true); c.Cover.transform.SetAsLastSibling();
            Move(c);
        }

        void Update()
        {
            if (left > 0 && Time.time >= nextBake) { nextBake = Time.time + Pause; left--; Launch(last - left); }
            foreach (var c in cakes) if (c.Age < SteamTime) { c.Age += Time.deltaTime; Move(c); }
        }

        void Move(Cake c)
        {
            float scale = transform.lossyScale.x, t = Mathf.Clamp01(c.Age / Flight), go = t * t * (3 - 2 * t);
            if (t < 1)
            {
                var to = map.PointOf(c.Id, out float cell);
                var p = Vector2.Lerp(c.From, to, go); p.y += Mathf.Sin(t * Mathf.PI) * 80 * scale;
                float pop = Mathf.Clamp01(t / .15f), land = Mathf.Clamp(cell / (Size * scale), .08f, 1.6f);
                c.Cover.transform.position = p;
                c.Cover.transform.localScale = Vector3.one * (pop * Mathf.Lerp(1, land, go));
                c.Cover.transform.localRotation = Quaternion.Euler(0, 0, c.Turn * Mathf.Sin(t * Mathf.PI));
                c.Cover.Show(c.Id, true, true, 1 - t);
            }
            else c.Cover.gameObject.SetActive(false);

            float s = Mathf.Clamp01(c.Age / SteamTime);
            c.Steam.transform.position = c.From + new Vector2((30 + c.Turn) * s, 40 + 110 * s) * scale;
            c.Steam.transform.localScale = Vector3.one * Mathf.Lerp(.5f, 1.3f, s);
            c.Steam.color = new Color(1, 1, 1, .4f * (1 - s));
            if (s >= 1) c.Steam.gameObject.SetActive(false);
        }
    }
}
