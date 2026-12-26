using System.Globalization;
using VaporStore.Core;
using UnityEngine;
using UnityEngine.UI;
using static VaporStore.Core.VaporWords;

namespace VaporStore
{
    /// The Vapor store: a front page with featured games, offers and lists, and a second page with the map of all games.
    public sealed class VaporStorePage : MonoBehaviour
    {
        /// The wide picture of a game, with the title written on it.
        sealed class Capsule { public VaporCover Cover; public Text Title; public long Id = -1; }
        sealed class PriceTag { public Image Back, Strike; public Text Old, Now; public float Right; public double Shown = -1, ShownOld = -1; }
        sealed class Row { public Image Back; public Capsule Art; public Text Name, Tags, Review; public PriceTag Price; }
        sealed class Link { public Text Name; public Image Mark; public float Hot; }

        public const float Wide = 700, High = 768;
        const float HeadHigh = 46, NavHigh = 34, MapSize = 684, Edge = 8, ShowTime = 7, OfferTime = 20;
        const int Slots = 6, Offers = 3, Rows = 5, Shots = 4;

        static CultureInfo Us => Numbers;
        static Color Hex(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
        static readonly Color Page = Hex(0x1B2838), Head = Hex(0x171A21), Dark = Hex(0x0F1922), RowBack = Hex(0x16202D), RowOver = Hex(0x31506B), Words1 = Hex(0xC6D4DF), Dim = Hex(0x7C93A5), Blue = Hex(0x66C0F4), Chip = Hex(0x2C4257), Lime = Hex(0xBEEE11), OfferGreen = Hex(0x4C6B22);
        static readonly string[] Lists = { "New Releases", "Top Sellers", "Never Played" };
        static readonly string[] Reasons = { "Now available", "Recommended because you exist", "Because you published it", "Similar to all other games", "Your agent follows this agent", "Popular with nobody", "Your fridge has this on its wishlist", "Contains traces of goose", "You played this in a dream", "Kevin counted this one", "Goes well with soup" };

        VaporMapView map; Transform front; Image frame, search, nav;
        Text counter, hint, searchText, empty, reason; Link store, all, lucky; Link[] navs, tabs;
        Capsule featured; Text featuredTitle; readonly VaporCover[] shots = new VaporCover[Shots]; Text[] chips; Image[] chipBacks; PriceTag featuredPrice; Image panel, left, right; Image[] dots;
        Capsule[] offers; PriceTag[] offerPrices; Text offerHead; Row[] rows;
        readonly long[] slots = new long[Slots], rowIds = new long[Rows];
        int slot, slotCount, list; long chosen = -1, top, counted = -1; float nextSlot, nextOffers, nextTop, flash; bool showAll;

        static readonly Vector2 TopLeft = new Vector2(0, 1), TopRight = Vector2.one;
        static Image Box(Transform p, Color c, float x, float y, float wide, float high)
        {
            var i = Ui.Panel(p, c, Vector2.zero, new Vector2(wide, high)); var r = i.rectTransform; r.anchorMin = r.anchorMax = r.pivot = TopLeft; r.anchoredPosition = new Vector2(x, -y); return i;
        }
        static Text Words(Transform p, int size, TextAnchor align, Color c, float x, float y, float wide, float high, bool bold = false, int least = 0)
        {
            var t = Ui.Place(Ui.Label(p, size, align), TopLeft, new Vector2(x, -y), new Vector2(wide, high)); t.color = c; t.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            if (least > 0) { t.resizeTextForBestFit = true; t.resizeTextMinSize = least; t.resizeTextMaxSize = size; }
            return t;
        }
        static bool Over(Graphic g, Vector2 p) => g.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(g.rectTransform, p);
        static bool Over(Component c, Vector2 p) => c.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint((RectTransform)c.transform, p);
        static Vector2 Middle(Component c) { var r = (RectTransform)c.transform; return r.TransformPoint(r.rect.center); }

        static Capsule Art(Transform p, Material source, float x, float y, float wide, float high, int size)
        {
            var c = new Capsule { Cover = VaporCover.Create(p, source, TopLeft, new Vector2(x, -y), new Vector2(wide, high)) };
            if (size == 0) return c;
            c.Title = Words(c.Cover.transform, size, TextAnchor.MiddleCenter, Color.white, high * .98f, 6, wide - high * .98f - 8, high - 12, true, 9);
            c.Title.lineSpacing = .9f; var o = c.Title.gameObject.AddComponent<Outline>(); o.effectColor = new Color(.05f, .03f, .1f, .9f); o.effectDistance = new Vector2(2, -2); return c;
        }
        static void Draw(Capsule c, long id)
        {
            if (c.Title != null && c.Id != id) c.Title.text = new VaporGame((uint)id).Title.ToUpperInvariant();
            c.Id = id; c.Cover.Show((uint)id, true);
        }

        static PriceTag Tag(Transform p, float right, float y, float high, int size)
        {
            var t = new PriceTag { Right = right, Back = Box(p, Dark, 0, y, 100, high) };
            t.Old = Words(t.Back.transform, size - 3, TextAnchor.MiddleLeft, Dim, 8, 0, 200, high); t.Now = Words(t.Back.transform, size, TextAnchor.MiddleRight, Words1, 0, 0, 200, high);
            t.Strike = Box(t.Back.transform, Dim, 8, high / 2, 10, 1.5f); return t;
        }
        /// The old price is crossed out; 0 for none.
        static void Draw(PriceTag t, double now, double old)
        {
            if (t.Shown == now && t.ShownOld == old) return;
            t.Shown = now; t.ShownOld = old;
            t.Now.text = now == 0 ? T("Free") : Money(now); t.Now.color = old > 0 ? Lime : Words1; t.Back.color = old > 0 ? OfferGreen : Dark; t.Old.text = old > 0 ? Money(old) : ""; t.Strike.enabled = old > 0;
            float before = old > 0 ? t.Old.preferredWidth + 8 : 0, wide = before + t.Now.preferredWidth + 16; var r = t.Back.rectTransform;
            r.sizeDelta = new Vector2(wide, r.sizeDelta.y); r.anchoredPosition = new Vector2(t.Right - wide, r.anchoredPosition.y);
            t.Now.rectTransform.anchoredPosition = new Vector2(wide - 208, 0); t.Strike.rectTransform.sizeDelta = new Vector2(before - 4, 1.5f); t.Strike.rectTransform.anchoredPosition = new Vector2(6, -r.sizeDelta.y / 2);
        }
        static string Money(double v) => "$" + (v < 1000 ? v.ToString("0.00", Us) : VaporScreen.Short(v));

        static readonly double[] Worth = { .5, .8, 1, 1, 1.2, 1.5, 0 };
        /// Around the price that all games have now. Some are free, and still too expensive.
        static double Price(VaporState s, long id) => s.ListPrice * Worth[(id * 7 + id / 7) % Worth.Length];
        static void DrawPrice(PriceTag t, VaporState s, long id) { double p = Price(s, id); Draw(t, s.OnSale ? p * VaporState.SalePrice : p, s.OnSale ? p : 0); }

        static Link MakeLink(Transform p, string name, int size, float x, float wide, float high, bool bold)
        {
            var l = new Link { Name = Words(p, size, TextAnchor.MiddleCenter, Words1, x, 0, wide, high, bold) }; l.Name.text = name;
            l.Mark = Box(l.Name.transform, Blue, 4, high - 5, wide - 8, 3); return l;
        }

        public void Init(Material source, Texture icons, int logo)
        {
            var t = transform; Box(t, Page, 0, 0, Wide, High); var glow = Box(t, Color.white, 0, HeadHigh, Wide, 330); UiGradient.Down(glow, Hex(0x2A5578), Page);
            var head = Box(t, Head, 0, 0, Wide, HeadHigh).transform;
            Ui.Icon(head, icons, logo, new Vector2(0, .5f), new Vector2(8, 0), 38); Words(head, 24, TextAnchor.MiddleLeft, Color.white, 52, 0, 110, HeadHigh, true).text = "VAPOR";
            store = MakeLink(head, T("STORE"), 17, Ukrainian ? 156 : 158, Ukrainian ? 114 : 74, HeadHigh, true); all = MakeLink(head, T("ALL GAMES"), 17, Ukrainian ? 274 : 240, Ukrainian ? 100 : 112, HeadHigh, true);
            counter = Words(head, 23, TextAnchor.LowerRight, Color.white, Wide - 292, 0, 280, 28, true); Words(head, 13, TextAnchor.UpperRight, Dim, Wide - 292, 27, 280, 18).text = T("of 4,294,967,295 possible games");

            nav = Box(t, Color.white, 0, HeadHigh, Wide, NavHigh); UiGradient.Add(nav, Hex(0x3A78B0), Hex(0x2A4F8F), Hex(0x2B5C8C), Hex(0x1F3A6B)); var n = nav.transform;
            navs = new Link[Lists.Length]; float x = Edge; for (int i = 0; i < navs.Length; i++) { navs[i] = MakeLink(n, T(Lists[i]), 15, x, 108, NavHigh, false); x += 110; }
            lucky = MakeLink(n, T("Random Game"), 15, x, 112, NavHigh, false);
            search = Box(n, Hex(0x1C3550), Wide - 230, 5, 222, NavHigh - 10); searchText = Words(search.transform, 14, TextAnchor.MiddleLeft, Hex(0x9FC3DC), 10, 0, 206, NavHigh - 10, false, 10);
            hint = Words(t, 15, TextAnchor.MiddleCenter, Hex(0xD5E8F5), Edge, HeadHigh + MapSize + 8, MapSize, 26, false, 10);

            var go = new GameObject("Front page", typeof(RectTransform)); front = go.transform; front.SetParent(t, false); var fr = (RectTransform)front; fr.anchorMin = fr.anchorMax = fr.pivot = TopLeft; fr.anchoredPosition = Vector2.zero; fr.sizeDelta = new Vector2(Wide, High);
            FrontPage(source);

            frame = Box(t, Color.white, Edge, HeadHigh + 6, MapSize, MapSize); UiGradient.Add(frame, Hex(0xFF6BB3), Hex(0xFFBF40), Hex(0x7373FF), Hex(0x40E0BF));
            map = new GameObject("Map", typeof(RectTransform)).AddComponent<VaporMapView>(); map.transform.SetParent(frame.transform, false); map.Init(source);
            var mr = (RectTransform)map.transform; mr.anchorMin = Vector2.zero; mr.anchorMax = Vector2.one; mr.offsetMin = new Vector2(2, 2); mr.offsetMax = new Vector2(-2, -2);
            Ui.Isolate(front); Ui.Isolate(frame);
            Clear();
        }

        void FrontPage(Material source)
        {
            Words(front, 16, TextAnchor.MiddleLeft, Color.white, 38, 84, 400, 24).text = T("FEATURED & RECOMMENDED");
            const float y = 110, high = 226, wide = 396, x = 38, side = Wide - 2 * x - wide;
            left = Box(front, Hex(0x24405A), Edge, y + 62, 24, 100); Words(left.transform, 30, TextAnchor.MiddleCenter, Color.white, 0, 0, 24, 96).text = "‹";
            right = Box(front, Hex(0x24405A), Wide - Edge - 24, y + 62, 24, 100); Words(right.transform, 30, TextAnchor.MiddleCenter, Color.white, 0, 0, 24, 96).text = "›";
            panel = Box(front, Dark, x + wide, y, side, high); var p = panel.transform;
            featured = Art(front, source, x, y, wide, high, 27);
            featuredTitle = Words(p, 20, TextAnchor.MiddleLeft, Color.white, 10, 4, side - 18, 46, false, 13);
            float shot = (side - 26) / 2;
            for (int i = 0; i < Shots; i++) shots[i] = VaporCover.Create(p, source, TopLeft, new Vector2(10 + i % 2 * (shot + 6), -52 - i / 2 * 50), new Vector2(shot, 44));
            reason = Words(p, 15, TextAnchor.MiddleLeft, Words1, 10, 150, side - 18, 22, false, 11);
            chips = new Text[2]; chipBacks = new Image[2];
            for (int i = 0; i < 2; i++) { chipBacks[i] = Box(p, Chip, 10, 174, 90, 20); chips[i] = Words(chipBacks[i].transform, 13, TextAnchor.MiddleLeft, Blue, 6, 0, 150, 20); }
            featuredPrice = Tag(p, side - 8, 199, 22, 15);
            dots = new Image[Slots]; for (int i = 0; i < Slots; i++) dots[i] = Box(front, Chip, Wide / 2 - Slots * 11 + i * 22 + 3, 342, 16, 8);

            offerHead = Words(front, 16, TextAnchor.MiddleLeft, Color.white, Edge, 354, 400, 24);
            offers = new Capsule[Offers]; offerPrices = new PriceTag[Offers]; const float each = (Wide - 2 * Edge - 16) / Offers;
            for (int i = 0; i < Offers; i++) { float at = Edge + i * (each + 8); offers[i] = Art(front, source, at, 380, each, 92, 18); offerPrices[i] = Tag(front, at + each, 472, 26, 17); }

            var line = Box(front, Hex(0x2A475E), Edge, 534, Wide - 2 * Edge, 2); line.name = "Line";
            tabs = new Link[Lists.Length]; var bar = Box(front, Color.clear, Edge, 506, Wide - 2 * Edge, 28).transform;
            for (int i = 0; i < tabs.Length; i++) tabs[i] = MakeLink(bar, T(Lists[i]), 15, i * 122, 118, 28, false);
            rows = new Row[Rows];
            for (int i = 0; i < Rows; i++)
            {
                var r = rows[i] = new Row { Back = Box(front, RowBack, Edge, 538 + i * 45.5f, Wide - 2 * Edge, 43) }; var b = r.Back.transform;
                r.Art = Art(b, source, 2, 2, 104, 39, 0); r.Name = Words(b, 16, TextAnchor.MiddleLeft, Words1, 116, 1, 300, 22, false, 11); r.Tags = Words(b, 13, TextAnchor.MiddleLeft, Dim, 116, 21, 300, 19, false, 10);
                r.Review = Words(b, 13, TextAnchor.MiddleLeft, Blue, 424, 2, 140, 39, false, 10); r.Price = Tag(b, Wide - 2 * Edge - 8, 9, 25, 16);
            }
            empty = Words(front, 24, TextAnchor.MiddleCenter, Words1, 40, 200, Wide - 80, 200); empty.text = T("This store has no games yet.") + "\n<size=17><color=#7C93A5>" + T("It will never be this good again.") + "</color></size>";
        }

        /// The game under the mouse, or -1.
        public long Pointed { get; private set; } = -1;
        public bool ShowsAll => showAll;
        public bool Zoomed => showAll && map.Zoomed;
        public double MapSide => map.Side;
        public long Featured => featured.Id;
        public int List => list;
        public Vector2 AllCentre => Middle(all.Name);
        public Vector2 StoreCentre => Middle(store.Name);
        public Vector2 TabCentre(int i) => Middle(tabs[i].Name);
        public Vector2 RowCentre(int i) => Middle(rows[i].Back);
        public Vector2 FeaturedCentre => Middle(featured.Cover);
        public Vector2 MapPoint(float x, float y) { var r = (RectTransform)map.transform; return r.TransformPoint(new Vector2(Mathf.Lerp(r.rect.xMin, r.rect.xMax, x), Mathf.Lerp(r.rect.yMax, r.rect.yMin, y))); }

        public void Open(bool allGames) { showAll = allGames; front.gameObject.SetActive(!showAll); frame.gameObject.SetActive(showAll); nav.gameObject.SetActive(!showAll); hint.gameObject.SetActive(showAll); }
        public void WholeStore() { Open(true); map.WholeStore(); }
        public void Clear() { chosen = -1; top = 0; slot = slotCount = 0; nextSlot = nextOffers = nextTop = 0; list = 0; Pointed = -1; map.WholeStore(); Open(false); }
        public void Flash() => flash = 1;

        /// Where a new game lands: on its place in the map, or in the list of new games.
        public Vector2 PointOf(uint id, out float cell)
        {
            if (showAll) return map.PointOf(id, out cell);
            cell = 40 * transform.lossyScale.x; if (list != 0) return Middle(tabs[0].Name);
            return Middle(rows[Mathf.Max(0, System.Array.IndexOf(rowIds, id))].Art.Cover);
        }

        VaporState shop;
        /// Some game that is in the store, and the one after it.
        long Any(long count) => shop.IdOf(1 + (long)((Random.Range(0, 1 << 30) + (double)Random.value) / (1 << 30) * (count - 1) + .5));
        long Other(long id, long count) => shop.IdOf(shop.PlaceOf(id) % count + 1);

        void Pick(int to) { list = to; nextTop = 0; Open(false); }
        void Feature(long id) { chosen = id; nextSlot = Time.time + 2 * ShowTime; }

        void NewSlots(long count)
        {
            slotCount = (int)System.Math.Min(Slots, count); slot = 0; slots[0] = shop.IdOf(count);
            for (int i = 1; i < slotCount; i++) { slots[i] = count <= Slots ? shop.IdOf(count - i) : Any(count); for (int k = 0; k < i; k++) if (slots[k] == slots[i]) { slots[i] = Other(slots[i], count); k = -1; } }
        }

        void Turn(int by) { if (slotCount == 0) return; chosen = -1; slot = (slot + by + slotCount) % slotCount; nextSlot = Time.time + ShowTime; }

        void NewOffers(long count)
        {
            for (int i = 0; i < Offers && i < count; i++)
            {
                long id = Any(count); for (int k = 0; k < i; k++) if (offers[k].Id == id) { id = Other(id, count); k = -1; }
                offers[i].Id = -1; Draw(offers[i], id);
            }
        }

        void NewRows(long count)
        {
            top = count;
            for (int i = 0; i < Rows; i++)
            {
                long id = i >= count ? -1 : shop.IdOf(count - i);
                if (list > 0 && id > 0)
                {
                    id = Any(count); if (list == 2) for (int n = 0; n < 12 && !new VaporGame((uint)id).NeverPlayed; n++) id = Any(count);
                    if (count >= 2 * Rows) for (int k = 0; k < i; k++) if (rowIds[k] == id) { id = Other(id, count); k = -1; }
                    if (count < 2 * Rows) id = shop.IdOf(count - i);
                }
                rowIds[i] = id; var r = rows[i]; r.Back.gameObject.SetActive(id > 0); if (id <= 0) continue;
                var g = new VaporGame((uint)id); r.Art.Id = id; r.Name.text = g.Title; r.Tags.text = g.Tags; r.Review.text = list == 1 ? F("#{0} today", i + 1) : list == 2 ? T("No players. No bugs.") : g.Review;
            }
        }

        void Paint(Link l, bool on, Vector2 p) { bool over = Over(l.Name, p); l.Name.color = on || over ? Color.white : Words1; l.Mark.enabled = on; }

        /// Draws the page and handles the mouse on it. Returns true when something was clicked.
        public bool Show(VaporState s, VaporInput input)
        {
            shop = s; long count = s.Published; var p = input.Pointer; bool click = false; Pointed = -1;
            bool Click(Component c) { bool hit = input.Pressed && !click && Over(c, p); click |= hit; return hit; }
            flash = Mathf.MoveTowards(flash, 0, Time.deltaTime * .5f);
            if (counted != count) { counted = count; counter.text = count.ToString("N0", Us); } counter.color = Color.Lerp(s.Full ? Lime : Color.white, Hex(0xF48771), flash);

            if (Click(store.Name)) Open(false);
            if (Click(all.Name)) Open(true);
            for (int i = 0; i < navs.Length; i++) { if (Click(navs[i].Name)) Pick(i); Paint(navs[i], !showAll && list == i, p); }
            if (count > 0 && (Click(lucky.Name) || Click(search))) { Open(false); Feature(Any(count)); }
            Paint(store, !showAll, p); Paint(all, showAll, p); Paint(lucky, false, p);
            searchText.text = count >= 1000000 ? T("search was removed out of kindness") : T("search (finds any game)");

            map.Show(s, showAll ? input : default);
            if (showAll)
            {
                hint.text = map.Zoomed ? F("{0} x {0} games. Right click: all", VaporScreen.Short(System.Math.Ceiling(map.Side))) : T("Every square is a game. Scroll!");
                if (map.Contains(p)) Pointed = map.IdAt(p);
                return click;
            }

            bool any = count > 0;
            if (empty.gameObject.activeSelf == any || panel.gameObject.activeSelf != any)
            {
                empty.gameObject.SetActive(!any); foreach (var g in new Component[] { panel, featured.Cover, left, right }) g.gameObject.SetActive(any);
                foreach (var t in tabs) t.Name.gameObject.SetActive(any);
            }
            for (int i = 0; i < Offers; i++) { bool there = i < count; if (offers[i].Cover.gameObject.activeSelf != there) { offers[i].Cover.gameObject.SetActive(there); offerPrices[i].Back.gameObject.SetActive(there); nextOffers = 0; } }
            offerHead.text = !any ? "" : s.OnSale ? "<color=#BEEE11>" + T("SEASONAL SALE! EVERYTHING IS HALF PRICE") + "</color>" : T("SPECIAL OFFERS");
            for (int i = 0; i < Slots; i++) dots[i].gameObject.SetActive(any && i < System.Math.Max(1, slotCount));
            if (!any) { foreach (var r in rows) r.Back.gameObject.SetActive(false); return click; }

            // The front page
            bool reads = Over(featured.Cover, p) || Over(panel, p);
            if (slotCount < System.Math.Min(Slots, count)) { NewSlots(count); nextSlot = Time.time + ShowTime; }
            if (Click(left)) Turn(-1); if (Click(right)) Turn(1);
            for (int i = 0; i < slotCount; i++) if (Click(dots[i])) Turn(i - slot);
            if (Time.time > nextSlot && !reads) { if (slot == slotCount - 1) NewSlots(count); else slot++; chosen = -1; nextSlot = Time.time + ShowTime; }
            left.color = Over(left, p) ? RowOver : Hex(0x24405A); right.color = Over(right, p) ? RowOver : Hex(0x24405A);
            for (int i = 0; i < slotCount; i++) dots[i].color = chosen < 0 && i == slot ? Words1 : Over(dots[i], p) ? RowOver : Chip;

            for (int i = 0; i < tabs.Length; i++) { if (Click(tabs[i].Name)) Pick(i); Paint(tabs[i], i == list, p); }
            if (Time.time > nextOffers) { nextOffers = Time.time + OfferTime; NewOffers(count); }
            if (Time.time > nextTop || list == 0 && count - top > 0 && Time.time > nextTop - OfferTime + .35f) { nextTop = Time.time + OfferTime; NewRows(count); }

            for (int i = 0; i < Offers && i < count; i++)
            {
                Draw(offers[i], offers[i].Id); double price = System.Math.Max(Price(s, offers[i].Id), s.ListPrice * .5); Draw(offerPrices[i], price * (s.OnSale ? VaporState.SalePrice : 1), price * 10);
                if (Over(offers[i].Cover, p)) Pointed = offers[i].Id;
                if (Click(offers[i].Cover)) Feature(offers[i].Id);
            }
            for (int i = 0; i < Rows; i++)
            {
                if (rowIds[i] <= 0 || !s.Has(rowIds[i])) continue;
                var r = rows[i]; bool over = Over(r.Back, p); r.Back.color = over ? RowOver : RowBack; r.Name.color = over ? Color.white : Words1; Draw(r.Art, rowIds[i]); DrawPrice(r.Price, s, rowIds[i]);
                if (over) Pointed = rowIds[i];
                if (Click(r.Back)) Feature(rowIds[i]);
            }

            long now = chosen > 0 && s.Has(chosen) ? chosen : slots[slot]; long art = now;
            for (int i = 0; i < Shots; i++)
            {
                // Four pictures of the same design in other colours
                uint same = ((uint)now & ~0xF0u) | (uint)((now >> 4) + 1 + i * 5 & 15) << 4; shots[i].Show(same, true); if (Over(shots[i], p)) art = same;
            }
            if (Click(featured.Cover)) { Open(true); map.LookAt((uint)now); return true; }
            bool changed = featured.Id != now; featured.Cover.Show((uint)art, true);
            if (changed)
            {
                featured.Id = now; var g = new VaporGame((uint)now); featured.Title.text = g.Title.ToUpperInvariant(); featuredTitle.text = g.Title;
                reason.text = now == s.IdOf(count) ? T("New: nobody has played it yet") : T(Reasons[now % Reasons.Length]); var tags = g.Tags.Split(','); float x = 10;
                for (int i = 0; i < 2; i++)
                {
                    bool there = i < tags.Length; chipBacks[i].gameObject.SetActive(there); if (!there) continue;
                    chips[i].text = tags[i].Trim(); float w = chips[i].preferredWidth + 12; chipBacks[i].rectTransform.sizeDelta = new Vector2(w, 20); chipBacks[i].rectTransform.anchoredPosition = new Vector2(x, -174); x += w + 5;
                }
            }
            DrawPrice(featuredPrice, s, now);
            return click;
        }
    }
}
