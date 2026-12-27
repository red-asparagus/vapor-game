using System.Collections.Generic;
using System.Globalization;
using VaporStore.Core;
using UnityEngine;
using UnityEngine.UI;
using static VaporStore.Core.VaporWords;

namespace VaporStore
{
    /// Everything on the screen, laid out like a code editor: upgrades are extensions, games are files, the store is a preview.
    public sealed partial class VaporScreen : MonoBehaviour
    {
        sealed class Card { public Image Back, Button; public RawImage Icon; public Text Title, Tier, Effect, Price; public float Punch; }
        sealed class Row { public Image Button; public Text Info, Do; }
        sealed class Activity { public Image Hit, Bar, Badge; public RawImage Icon; public Text Count; public int Shown = -1; }

        Vapor vapor;
        Card[] cards, perks; Row[] actions; Activity[] activities; Transform[] views;
        VaporStorePage page; VaporCover tipCover; VaporCakes cakes; VaporChat chat;
        VaporCover[] covers; Text[] releases;
        Image tip, toast, status, rewrite;
        Text money, tokens, income, viewName, stats, terminal, problems, warning, tipText, toastText, statusLeft, statusRight, rewriteInfo, rewriteText;
        readonly long[] latest = new long[15];
        readonly List<string> log = new List<string>();
        float rewriteUntil, nextWords, nextRelease, nextLog, toastUntil;
        double shownMoney; int view; long tipFor = -1; bool tipThere;

        /// Numbers change in every frame, but nobody reads faster than this. Every new text costs a new mesh.
        public const float WordsEvery = .1f;

        // Sizes in units of a screen that is 1080 high
        const float TitleHigh = 36, StatusHigh = 26, ActivityWide = 56, SideWide = 400, PanelHigh = 214, TabHigh = 36, CrumbHigh = 24, StoreWide = VaporStorePage.Wide, TipWide = 560, CardHigh = 82, CardGap = 1, StatsWide = 370, ProblemsWide = 470;
        const int LogoIcon = 40, SteamIcon = 136, LogLines = 8;
        static readonly int[] UpgradeIcons = { 105, 42, 43, 44, 45, 65, 46, 47, 28, 37, 34 }, PerkIcons = { 11, 28, 37, 46 }, ViewIcons = { 42, 45, 27, 131 };
        static readonly string[] ViewNames = { "EXTENSIONS: MARKETPLACE", "SOURCE CONTROL: REWRITE", "EXPLORER: JUST RELEASED", "RUN AND DEBUG: THE ODDS" };
        static readonly string[] Languages = { "Rust", "Go", "Zig", "Rust again", "a language made by agents", "assembly, for the climate", "plain English", "interpretive dance", "soup" };
        static CultureInfo Us => Numbers;

        static Color Hex(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
        static readonly Color Editor = Hex(0x1E1E1E), Side = Hex(0x252526), Bar = Hex(0x333333), TitleBar = Hex(0x3C3C3C), TabOff = Hex(0x2D2D2D), Line = Hex(0x454545), Hover = Hex(0x37373D), Off = Hex(0x3A3D41),
            Words1 = Hex(0xCCCCCC), Dim = Hex(0x858585), Blue = Hex(0x007ACC), ButtonBlue = Hex(0x0E639C), Green = Hex(0x89D185), Yellow = Hex(0xFFD866), Red = Hex(0xF48771), Purple = Hex(0x8A3FA8), Orange = Hex(0xCC6633);
        /// One colour for every upgrade.
        static readonly int[] CardAccents = { 10, 0, 1, 2, 3, 9, 4, 5, 6, 7, 8 };
        static readonly Color[] Accents = { Hex(0x8E5BF0), Hex(0xD9691A), Hex(0x0F9A9E), Hex(0x3F9E35), Hex(0xD93A86), Hex(0xB98200), Hex(0x2B7DE0), Hex(0xC2413B), Hex(0x2EA043), Hex(0xB5479E), Hex(0x5F7A94) };

        static readonly string[] Units = { "", "K", "M", "B", "T", "Qa", "Qi" }, UkrainianUnits = { "", "\u00A0тис.", "\u00A0млн", "\u00A0млрд", "\u00A0трлн", "\u00A0квдрлн", "\u00A0квнтлн" };
        public static string Short(double v)
        {
            if (v < 100) return v.ToString(v < 10 && v != System.Math.Floor(v) ? "0.##" : "0.#", Us);
            if (v < 100000) return v.ToString("N0", Us);
            int u = 0; while (v >= 999.5 && u < Units.Length - 1) { v /= 1000; u++; }
            return v.ToString(v < 10 ? "0.00" : v < 100 ? "0.0" : "0", Us) + (Ukrainian ? UkrainianUnits : Units)[u];
        }

        static readonly Vector2 TopLeft = new Vector2(0, 1), TopRight = Vector2.one, Mid = new Vector2(.5f, .5f), Low = Vector2.zero, LowRight = new Vector2(1, 0);

        static Image Box(Transform parent, Color c, Vector2 anchor, float x, float y, float wide, float high)
        {
            var i = Ui.Panel(parent, c, Vector2.zero, new Vector2(wide, high)); var r = i.rectTransform;
            r.anchorMin = r.anchorMax = r.pivot = anchor; r.anchoredPosition = new Vector2(x, y); return i;
        }

        /// Fills its parent up to these distances from the edges.
        static T Fill<T>(T g, float left, float low, float right, float top) where T : Graphic
        {
            var r = g.rectTransform; r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = new Vector2(left, low); r.offsetMax = new Vector2(-right, -top); return g;
        }
        static Image Area(Transform parent, Color c, float left, float low, float right, float top) => Fill(Ui.Panel(parent, c, Vector2.zero, Vector2.zero), left, low, right, top);

        static Text Words(Transform parent, int size, TextAnchor align, Color c, Vector2 anchor, float x, float y, float wide, float high, bool bold = false)
        {
            var t = Ui.Place(Ui.Label(parent, size, align), anchor, new Vector2(x, y), new Vector2(wide, high)); t.color = c; t.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal; return t;
        }
        static Text Fit(Text t, int least) { t.resizeTextForBestFit = true; t.resizeTextMinSize = least; t.resizeTextMaxSize = t.fontSize; return t; }
        static bool Over(Graphic g, Vector2 p) => g.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(g.rectTransform, p);
        static Vector2 Middle(Graphic g) => g.rectTransform.TransformPoint(g.rectTransform.rect.center);

        public void Init(Vapor v)
        {
            vapor = v; System.Array.Fill(latest, -1); var root = Ui.Canvas("Vapor", 0).transform; var icons = v.Map.GetTexture("_Icons");
            Area(root, Editor, 0, 0, 0, 0);
            var main = Area(root, Editor, ActivityWide + SideWide, StatusHigh, 0, TitleHigh).transform;
            Chat(main, v.Map, icons); StoreTab(main, v.Map, icons); Panel(main);
            SideBar(root, v.Map, icons); TitleAndStatus(root, icons);

            var air = new GameObject("Hot cakes", typeof(RectTransform)); air.transform.SetParent(root, false);
            cakes = air.AddComponent<VaporCakes>(); cakes.Init(page, chat.Oven, v.Map, icons, SteamIcon);

            toast = Box(root, Line, LowRight, -ProblemsWide - 10, StatusHigh + 10, 416, 92); Area(toast.transform, Side, 1, 1, 1, 1);
            Ui.Icon(toast.transform, icons, LogoIcon, new Vector2(0, .5f), new Vector2(10, 0), 62);
            toastText = Fit(Words(toast.transform, 18, TextAnchor.MiddleLeft, Words1, TopLeft, 84, -8, 322, 76), 12);

            tip = Box(root, Line, Low, 0, 0, TipWide, 150); Area(tip.transform, Side, 1, 1, 1, 1);
            tipCover = VaporCover.Create(tip.transform, v.Map, TopLeft, new Vector2(10, -10), 130);
            tipText = Fit(Words(tip.transform, 18, TextAnchor.UpperLeft, Words1, TopLeft, 152, -10, TipWide - 162, 132), 12);
            var top = new GameObject("Menus", typeof(RectTransform)); top.transform.SetParent(root, false); var tr = (RectTransform)top.transform; tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one; tr.offsetMin = tr.offsetMax = Vector2.zero;
            Menu = top.AddComponent<VaporMenu>(); Menu.Init(v, this, TitleHigh);
            foreach (var part in new Component[] { chat, page, cakes, toast, tip, Menu, status, money }) Ui.Isolate(part);
            Show(0); chat.Say(v.State.Published > 0 ? T("Welcome back. I kept your ideas. There was one.") : T("Hello! I am your agent. You buy tokens, I make games, you click Publish. Neither of us plays them."));
        }

        void Chat(Transform main, Material covermat, Texture icons)
        {
            var bar = Area(main, Side, 0, 0, StoreWide + 1, 0); Top(bar, TabHigh);
            var active = Box(bar.transform, Editor, TopLeft, 0, 0, 170, TabHigh); Box(active.transform, Blue, TopLeft, 0, 0, 170, 2);
            Ui.Icon(active.transform, icons, 42, new Vector2(0, .5f), new Vector2(8, 0), 28);
            Words(active.transform, 16, TextAnchor.MiddleLeft, Color.white, TopLeft, 42, 0, 124, TabHigh).text = T("Agent chat");
            var area = Area(main, Editor, 0, PanelHigh + 1, StoreWide + 1, TabHigh); area.gameObject.AddComponent<RectMask2D>();
            chat = area.gameObject.AddComponent<VaporChat>(); chat.Init(vapor, covermat, icons);
        }

        static void Top(Graphic g, float high) { var r = g.rectTransform; r.anchorMin = new Vector2(0, 1); r.offsetMin = new Vector2(r.offsetMin.x, r.offsetMax.y - high); }

        void StoreTab(Transform main, Material covermat, Texture icons)
        {
            Box(main, Line, TopRight, -StoreWide, 0, 1, 1080 - TitleHigh - StatusHigh - PanelHigh);
            var b = Box(main, Editor, TopRight, 0, 0, StoreWide, 1080 - TitleHigh - StatusHigh - PanelHigh).transform;
            Box(b, Side, TopLeft, 0, 0, StoreWide, TabHigh);
            var tab = Box(b, Editor, TopLeft, 0, 0, 170, TabHigh).transform; Box(tab, Purple, TopLeft, 0, 0, 170, 2);
            Ui.Icon(tab, icons, LogoIcon, new Vector2(0, .5f), new Vector2(8, 0), 28);
            Words(tab, 16, TextAnchor.MiddleLeft, Color.white, TopLeft, 42, 0, 124, TabHigh).text = T("Vapor Store");
            var go = new GameObject("Store page", typeof(RectTransform)); go.transform.SetParent(b, false); var r = (RectTransform)go.transform;
            r.anchorMin = r.anchorMax = r.pivot = TopLeft; r.anchoredPosition = new Vector2(0, -TabHigh); r.sizeDelta = new Vector2(VaporStorePage.Wide, VaporStorePage.High);
            page = go.AddComponent<VaporStorePage>(); page.Init(covermat, icons, LogoIcon);
        }

        void Panel(Transform main)
        {
            var p = Area(main, Editor, 0, 0, 0, 0); p.rectTransform.anchorMax = new Vector2(1, 0); p.rectTransform.offsetMax = new Vector2(0, PanelHigh); var t = p.transform;
            var line = Area(t, Line, 0, 0, 0, 0); Top(line, 1);
            Words(t, 14, TextAnchor.MiddleLeft, Color.white, TopLeft, 16, -4, 300, 26).text = T("OUTPUT");
            stats = Words(t, 16, TextAnchor.UpperLeft, Words1, TopLeft, 16, -34, StatsWide - 20, 176); stats.lineSpacing = 1.12f;
            var middle = Area(t, Editor, StatsWide, 0, ProblemsWide, 1); middle.gameObject.AddComponent<RectMask2D>();
            Words(middle.transform, 14, TextAnchor.MiddleLeft, Color.white, TopLeft, 12, -3, 300, 26).text = T("TERMINAL");
            terminal = Words(middle.transform, 15, TextAnchor.UpperLeft, Words1, TopLeft, 12, -34, 900, 178); terminal.font = Ui.Mono; terminal.lineSpacing = 1.2f; terminal.horizontalOverflow = HorizontalWrapMode.Overflow;
            var right = Box(t, Editor, TopRight, 0, -1, ProblemsWide, PanelHigh - 1).transform; Box(right, Line, TopLeft, 0, 0, 1, PanelHigh);
            problems = Words(right, 14, TextAnchor.MiddleLeft, Color.white, TopLeft, 14, -3, 300, 26);
            actions = new Row[3];
            for (int i = 0; i < actions.Length; i++)
            {
                var a = actions[i] = new Row(); float y = -32 - i * 46;
                a.Info = Fit(Words(right, 16, TextAnchor.MiddleLeft, Words1, TopLeft, 14, y, 302, 42), 12);
                a.Button = Box(right, ButtonBlue, TopRight, -12, y - 4, 132, 34); a.Do = Fit(Fill(Words(a.Button.transform, 16, TextAnchor.MiddleCenter, Color.white, Mid, 0, 0, 0, 0), 4, 0, 4, 0), 11);
            }
            warning = Fit(Words(right, 16, TextAnchor.MiddleLeft, Red, TopLeft, 14, -170, ProblemsWide - 26, 40), 12);
        }

        void SideBar(Transform root, Material covermat, Texture icons)
        {
            const float high = 1080 - TitleHigh - StatusHigh;
            var bar = Box(root, Bar, TopLeft, 0, -TitleHigh, ActivityWide, high).transform;
            activities = new Activity[ViewIcons.Length];
            for (int i = 0; i < activities.Length; i++)
            {
                var a = activities[i] = new Activity { Hit = Box(bar, Bar, TopLeft, 0, -4 - i * 60, ActivityWide, 56) }; var t = a.Hit.transform;
                a.Icon = Ui.Icon(t, icons, ViewIcons[i], Mid, Vector2.zero, 44); a.Bar = Box(t, Color.white, TopLeft, 0, 0, 2, 56);
                a.Badge = Box(t, Blue, LowRight, -4, 4, 26, 18); a.Count = Fit(Fill(Words(a.Badge.transform, 13, TextAnchor.MiddleCenter, Color.white, Mid, 0, 0, 0, 0, true), 1, 0, 1, 0), 9);
            }
            var side = Box(root, Side, TopLeft, ActivityWide, -TitleHigh, SideWide, high).transform;
            viewName = Words(side, 14, TextAnchor.MiddleLeft, Words1, TopLeft, 18, 0, 370, 34);
            money = Words(side, 38, TextAnchor.MiddleLeft, Green, TopLeft, 16, -28, 230, 40, true); Fit(money, 22);
            tokens = Fit(Words(side, 20, TextAnchor.MiddleLeft, Yellow, TopLeft, 17, -67, 260, 26, true), 13);
            income = Words(side, 18, TextAnchor.MiddleRight, Words1, TopRight, -14, -36, 160, 54);
            views = new Transform[ViewIcons.Length];
            for (int i = 0; i < views.Length; i++) views[i] = Box(side, Side, TopLeft, 0, -96, SideWide, high - 96).transform;

            cards = new Card[VaporUpgradeDef.All.Length];
            for (int i = 0; i < cards.Length; i++) cards[i] = MakeCard(views[0], icons, UpgradeIcons[i], -i * (CardHigh + CardGap), Accents[CardAccents[i]]);

            rewriteInfo = Words(views[1], 17, TextAnchor.UpperLeft, Words1, TopLeft, 18, -4, 366, 270);
            rewrite = Box(views[1], ButtonBlue, TopLeft, 18, -282, 364, 46); rewriteText = Fit(Fill(Words(rewrite.transform, 18, TextAnchor.MiddleCenter, Color.white, Mid, 0, 0, 0, 0), 4, 0, 4, 0), 12);
            perks = new Card[VaporPerkDef.All.Length];
            for (int i = 0; i < perks.Length; i++) perks[i] = MakeCard(views[1], icons, PerkIcons[i], -350 - i * (CardHigh + 4), Accents[i * 2]);

            MakeOdds(views[3], icons);
            covers = new VaporCover[latest.Length]; releases = new Text[latest.Length];
            for (int i = 0; i < latest.Length; i++)
            {
                covers[i] = VaporCover.Create(views[2], covermat, TopLeft, new Vector2(16, -4 - i * 60), 54);
                releases[i] = Fit(Words(views[2], 17, TextAnchor.MiddleLeft, Dim, TopLeft, 80, -4 - i * 60, 310, 54), 12);
            }
        }

        static Card MakeCard(Transform parent, Texture icons, int icon, float y, Color accent)
        {
            var b = Box(parent, Side, TopLeft, 0, y, SideWide, CardHigh); var t = b.transform; Box(t, accent, TopLeft, 0, -4, 3, CardHigh - 8);
            var c = new Card { Back = b, Icon = Ui.Icon(t, icons, icon, TopLeft, new Vector2(13, -9), 64) };
            c.Title = Words(t, 19, TextAnchor.MiddleLeft, Color.white, TopLeft, 90, -1, 300, 26, true);
            c.Tier = Fit(Words(t, 16, TextAnchor.MiddleLeft, Color.Lerp(accent, Color.white, .5f), TopLeft, 90, -25, 302, 27), 12);
            c.Effect = Fit(Words(t, 15, TextAnchor.MiddleLeft, Dim, TopLeft, 90, -51, 152, 30), 11);
            c.Button = Box(t, ButtonBlue, LowRight, -10, 4, 140, 27); c.Price = Fit(Fill(Words(c.Button.transform, 16, TextAnchor.MiddleCenter, Color.white, Mid, 0, 0, 0, 0), 3, 0, 3, 0), 10);
            return c;
        }

        void TitleAndStatus(Transform root, Texture icons)
        {
            var title = Area(root, TitleBar, 0, 0, 0, 0); Top(title, TitleHigh); var t = title.transform;
            Ui.Icon(t, icons, LogoIcon, new Vector2(0, .5f), new Vector2(12, 0), 32);
            var search = Box(t, Side, Mid, 0, 0, 480, 24); Fill(Words(search.transform, 15, TextAnchor.MiddleCenter, Words1, Mid, 0, 0, 0, 0), 0, 0, 0, 0).text = "<color=#FF6FB5>V</color><color=#FFA94D>a</color><color=#FFE066>p</color><color=#69DB7C>o</color><color=#5CC8FF>r</color>" + T(": the store that never runs out of games");
            status = Area(root, Blue, 0, 0, 0, 0); status.rectTransform.anchorMax = new Vector2(1, 0); status.rectTransform.offsetMax = new Vector2(0, StatusHigh);
            statusLeft = Words(status.transform, 15, TextAnchor.MiddleLeft, Color.white, TopLeft, 14, 0, 900, StatusHigh); statusRight = Words(status.transform, 15, TextAnchor.MiddleRight, Color.white, TopRight, -14, 0, 900, StatusHigh);
        }

        public VaporMenu Menu { get; private set; }
        public VaporChat Chatting => chat;
        public VaporStorePage Store => page;
        public bool Shown(int i) => (vapor.State.Data.Seen >> i & 1) == 1;
        public int CardAt(Vector2 p) => System.Array.FindIndex(cards, c => Over(c.Back, p));
        /// 0 fixes bugs, 1 follows the trend, 2 starts a sale.
        public int ActionAt(Vector2 p) => System.Array.FindIndex(actions, a => Over(a.Button, p));
        public Vector2 Centre(VaporUpgrade u) => Middle(cards[(int)u].Button);
        public Vector2 PerkCentre(int i) => Middle(perks[i].Button);
        public Vector2 ActionCentre(int i) => Middle(actions[i].Button);
        public Vector2 ViewCentre(int i) => Middle(activities[i].Hit);
        public int View => view;

        public void News(string text) { toastText.text = text; toastUntil = Time.time + 6; Log($"<color=#FFD866>{text}</color>"); }
        public void Log(string line) { log.Add(line); while (log.Count > LogLines) log.RemoveAt(0); terminal.text = string.Join("\n", log); }
        public void Bought(VaporUpgrade u)
        {
            cards[(int)u].Punch = 1; var d = VaporUpgradeDef.All[(int)u]; int level = vapor.State.Level(u);
            Log($"<color=#89D185>$</color> install {d.Name.ToLowerInvariant().Replace(' ', '-')}@{level}{(d.Tiers != null ? $"  <color=#858585># {T(d.Tiers[level])}</color>" : "")}");
        }
        public void Overflowed() { cakes.Clear(); chat.Clear(); page.Clear(); page.Flash(); System.Array.Fill(latest, -1); Releases(); Show(view); }

        public void Show(int which)
        {
            view = which; viewName.text = T(ViewNames[view]); nextWords = 0;
            for (int i = 0; i < views.Length; i++) { views[i].gameObject.SetActive(i == view); activities[i].Bar.enabled = i == view; activities[i].Icon.color = i == view ? Color.white : new Color(1, 1, 1, .55f); }
            Releases();
        }

        /// Only a few of the new games can be read; the others just exist.
        public void Released(long before, long now)
        {
            cakes.Bake(before, now);
            if (Time.time < nextRelease) return;
            nextRelease = Time.time + .35f;
            for (long id = System.Math.Max(before + 1, now - 1); id <= now; id++) { System.Array.Copy(latest, 0, latest, 1, latest.Length - 1); latest[0] = id; }
            Releases();
            if (Time.time < nextLog) return;
            nextLog = Time.time + 1.2f; var g = new VaporGame((uint)now); Log($"<color=#4EC9B0>{T("published")}</color> {g.Title}");
        }

        void Releases()
        {
            if (view != 2) return;
            for (int i = 0; i < latest.Length; i++)
            {
                bool there = latest[i] >= 0; covers[i].gameObject.SetActive(there); releases[i].text = there ? "" : i == 0 ? T("No games yet. A better time.") : ""; if (!there) continue;
                var g = new VaporGame((uint)latest[i]); covers[i].Show(g.Id, true); releases[i].text = $"<color=#FFFFFF>{g.Title}</color>\n{g.Review}";
            }
        }

        void Update()
        {
            var s = vapor.State; var input = vapor.Input;
            for (int i = 0; i < cards.Length; i++) if (s.Level((VaporUpgrade)i) > 0 || Unlocked(s, (VaporUpgrade)i) && s.Money >= s.Cost((VaporUpgrade)i) * .3) s.Data.Seen |= 1 << i;
            if (input.Pressed) for (int i = 0; i < activities.Length; i++) if (Over(activities[i].Hit, input.Pointer)) { Show(i); vapor.Sounds.Pick(); }

            shownMoney += (s.Money - shownMoney) * (1 - System.Math.Exp(-14 * Time.deltaTime)); if (System.Math.Abs(s.Money - shownMoney) < .5) shownMoney = s.Money;
            money.text = "$" + Short(System.Math.Floor(shownMoney)); income.text = F("${0}\nper second", Short(s.Stopped || !s.Auto && !s.Reeling ? 0 : s.MoneyPerSecond)); tokens.text = VaporReels.Tokens(s.Purse);
            chat.Show(s, input);
            bool words = Time.time >= nextWords || input.Pressed || input.Number > 0 || input.Fix || input.Follow || input.Sale;
            if (words) { nextWords = Time.time + WordsEvery; Status(s); Stats(s); Problems(s); }

            if (page.Show(s, input)) vapor.Sounds.Pick();

            if (toast.gameObject.activeSelf != Time.time < toastUntil) toast.gameObject.SetActive(Time.time < toastUntil);
            Tip(s, input);
            if (view == 0) Cards(s, input, words); else if (view == 1) Rewriting(s, input);
            if (view == 3) Odds(s, input, words);
            int can = 0; for (int i = 0; i < cards.Length; i++) if (Shown(i) && s.CanBuy((VaporUpgrade)i)) can++;
            Badge(0, can); Badge(1, s.Data.Experience > 0 ? s.Data.Experience : s.RewriteGain); Badge(2, 0); Badge(3, 0);
        }

        static bool Unlocked(VaporState s, VaporUpgrade u) => u == VaporUpgrade.Testers ? s.HasBugs : u != VaporUpgrade.Trends || s.HasTrends;
        void Badge(int i, int count) { var a = activities[i]; if (a.Shown == count) return; a.Shown = count; a.Badge.gameObject.SetActive(count > 0); a.Count.text = count > 99 ? "99+" : count.ToString(); }

        void Status(VaporState s)
        {
            status.color = s.Full ? Orange : s.OnSale ? Purple : Blue;
            statusLeft.text = $"{F("branch: {0}", s.Data.Following ? Slug(s) : "main")}      {Bugs(s)} {Count(Bugs(s), "problem", "problems")}      {(s.Data.Rewrites > 0 ? F("written in {0}", Language(s.Data.Rewrites - 1)) : T("TypeScript, probably"))}";
            statusRight.text = $"{(s.Data.Goose > 0 ? F("goose: {0}", VaporGoose.Mood(s.Data.Goose - 1)) + "      " : "")}{F("{0} waiting for you", Short(s.Drafts))}      UTF-32      {F("{0} games per second", Short(s.GamesPerSecond))}";
        }

        static string Slug(VaporState s) => (VaporGame.Noun(s.Data.TrendNoun) + "-" + VaporGame.Genre(s.Data.TrendGenre)).ToLowerInvariant();
        public string TrendBranch => Slug(vapor.State);

        static int Bugs(VaporState s) => (int)System.Math.Ceiling(s.Data.Bugs);
        static string Language(int i) => T(Languages[i % Languages.Length]);

        void Stats(VaporState s)
        {
            double played = s.Data.PlayedByHumans + s.Data.PlayedByBots; string N(string c, double v) => $"<color=#{c}>{Short(v)}</color>";
            stats.text = string.Join("\n", F("Agents  {0}", N("C4A5FF", s.Agents)), F("Code  {0} {1} per second", N("9CDCFE", s.LinesPerSecond), Count(s.LinesPerSecond, "line", "lines")),
                F("One game  {0} {1}, sells for <color=#89D185>${2}</color>", N("89D185", VaporState.LinesPerGame), Count(VaporState.LinesPerGame, "line", "lines"), Short(s.Price)), F("New games  {0} per second", N("FFD866", s.GamesPerSecond)),
                F("Played by humans  {0}", N("FFA94D", System.Math.Floor(s.Data.PlayedByHumans))), F("Played by agents  {0}", N("FF8AC9", System.Math.Floor(s.Data.PlayedByBots))), F("Played by nobody  {0}", N("F48771", System.Math.Max(0, System.Math.Floor(s.Published - played))))) +
                (s.Data.Overflows + s.Data.Rewrites > 0 ? "\n" + F("Stores filled  {0}, rewritten  {1}", N("4EC9B0", s.Data.Overflows), N("4EC9B0", s.Data.Rewrites)) : "");
        }

        void Problems(VaporState s)
        {
            int bugs = Bugs(s); problems.text = T("PROBLEMS") + (bugs > 0 ? $"   <color=#FFD866>{(bugs > 99 ? "99+" : bugs.ToString())}</color>" : "");
            Action(0, s.HasBugs, bugs > 0 && !s.Full, T("Quick Fix  (F)"), !s.HasBugs ? F("Bugs start at {0} games. Until then they are features.", VaporState.BugsFrom) : bugs == 0 ? T("No problems have been detected. Suspicious.") : F("<color=#FFD866>{0} {1}</color>: all games sell for {2}% less", bugs, Count(bugs, "bug", "bugs"), ((1 - s.BugFactor) * 100).ToString("0")));
            string trend = $"<color=#C586C0>{VaporGame.Noun(s.Data.TrendNoun)} {VaporGame.Genre(s.Data.TrendGenre)}</color>";
            Action(1, s.HasTrends, s.CanFollow, s.Data.Following ? T("Following") : T("Follow  (T)"), !s.HasTrends ? F("The first trend comes at {0} games.", VaporState.TrendsFrom) : s.Data.Following ? F("Everybody makes {0}: price x{1}, falling", trend, s.Hype.ToString("0.0", Us)) : F("Trending: {0}\nprice x{1}, new trend in {2} s", trend, s.Hype.ToString("0.0", Us), (VaporState.TrendSeconds - s.Data.TrendAge).ToString("0")));
            Action(2, s.HasSales, s.CanSell, s.OnSale ? F("{0} s left", s.Data.SaleLeft.ToString("0")) : s.Data.SaleWait > 0 ? F("in {0} s", s.Data.SaleWait.ToString("0")) : T("Start  (S)"), !s.HasSales ? F("Sales open at {0} games.", Short(VaporState.SaleFrom)) : s.OnSale ? T("<color=#89D185>SALE!</color> Half price, 4 times the players") : T("Seasonal sale: half price, 4 times the players for 12 seconds"));
            warning.text = s.TooFewPlayers && !s.Full ? F("Too few players! Only {0} of {1} new games get played.", Short(s.GamesPlayedPerSecond), Short(s.GamesPerSecond)) : "";
        }

        void Action(int i, bool open, bool can, string label, string info)
        {
            var a = actions[i]; a.Info.text = info; a.Info.color = open ? Words1 : Dim; a.Button.gameObject.SetActive(open);
            a.Button.color = can ? i == 0 ? Accents[6] : i == 1 ? Accents[4] : Accents[3] : Off; a.Do.text = label; a.Do.color = can ? Color.white : Dim;
        }

        void Tip(VaporState s, VaporInput input)
        {
            bool over = page.Pointed >= 0;
            tip.gameObject.SetActive(over);
            if (!over) return;
            var id = (uint)page.Pointed; bool there = s.Has(id);
            if (tipFor != id || tipThere != there) { tipFor = id; tipThere = there; Describe(id, there); }
            tipCover.Show(id, there);
            var r = tip.rectTransform; float scale = r.lossyScale.x; var p = input.Pointer / scale + new Vector2(22, -168);
            if (p.x + TipWide > UnityEngine.Screen.width / scale - 8) p.x -= TipWide + 44;
            r.anchoredPosition = new Vector2(p.x, Mathf.Max(8, p.y));
        }

        void Describe(uint id, bool there)
        {
            var g = new VaporGame(id); var d = new VaporDesign(id);
            string reuse = id == 0 || id == 1 || id == uint.MaxValue ? T("An original design") : F("Design {0}, {1} ({2} of 16)", d.Number.ToString("N0", Us), d.Variation == 0 ? T("original") : d.Variation == 8 ? T("flipped") : d.Variation < 8 ? T("new colours") : T("new colours, flipped"), d.Variation + 1);
            tipText.text = there ? $"<color=#4EC9B0><b>{g.Title}</b></color>\nID {id.ToString("N0", Us)}   ·   {g.Hours}\n<color=#DCDCAA>{reuse}</color>\n<color=#9CDCFE>{g.Tags}</color>\n<color=#CE9178>{g.Review}</color>" : $"<color=#FFFFFF><b>{T("Nothing here yet")}</b></color>\n{F("ID {0} is still free.\nEnjoy the silence.", id.ToString("N0", Us))}";
        }

        void Cards(VaporState s, VaporInput input, bool words)
        {
            for (int i = 0; i < cards.Length; i++)
            {
                var u = (VaporUpgrade)i; var c = cards[i]; var d = VaporUpgradeDef.All[i]; int level = s.Level(u); double cost = s.Cost(u); bool shown = Shown(i), best = double.IsInfinity(cost), can = shown && s.CanBuy(u);
                Paint(c, input, shown, can, best, Accents[CardAccents[i]]); if (!words) continue;
                c.Title.text = shown ? $"{i + 1}.  {T(d.Name)}" : T("Not published yet");
                c.Tier.text = !shown ? "" : d.Tiers != null ? (best ? T(d.Tiers[level]) : $"{T(d.Tiers[level])}  >  <color=#FFFFFF>{T(d.Tiers[level + 1])}</color>")
                    : (u == VaporUpgrade.Agents ? s.Agents : level) < 1 ? $"{T("None")}  >  <color=#FFFFFF>{F("{0} at work", 1)}</color>" : u == VaporUpgrade.Agents ? F("{0} at work, the next hire brings {1}", Short(s.Agents), Short(s.AgentsPerHire)) : F("{0} at work, each hires {1}", level, Short(System.Math.Round(s.HiresPerManager, 1)));
                c.Effect.text = !shown ? "" : u == VaporUpgrade.Model ? $"{T(d.Effect)}: {Percent(level)}{(best ? "" : " > " + Percent(level + 1))}" : u == VaporUpgrade.Completion ? $"{T(d.Effect)}: {VaporState.LinesAt(level)}{(best ? "" : " > " + VaporState.LinesAt(level + 1))}" : u == VaporUpgrade.Wins ? $"{T(d.Effect)}: x{VaporState.WinBonusAt(level)}{(best ? "" : " > x" + VaporState.WinBonusAt(level + 1))}" : u == VaporUpgrade.Templates ? $"{T(d.Effect)}: x{VaporState.CopiesAt(level)}{(best ? "" : " > x" + VaporState.CopiesAt(level + 1))}" : T(d.Effect);
                c.Price.text = best ? T("Latest version") : T("Install") + "  $" + Short(cost);
            }
        }

        static string Percent(int model) => VaporSlots.Good(model) * 100 / VaporSlots.Of + "%";

        static void Paint(Card c, VaporInput input, bool shown, bool can, bool best, Color accent)
        {
            c.Punch = Mathf.MoveTowards(c.Punch, 0, Time.deltaTime * 5);
            c.Back.color = Color.Lerp(shown && Over(c.Back, input.Pointer) ? Hover : Side, accent, .5f * c.Punch);
            c.Icon.color = shown ? Color.white : new Color(0, 0, 0, .35f); c.Title.color = shown ? Color.white : Dim;
            c.Button.gameObject.SetActive(shown); c.Button.color = can ? accent : best ? Color.Lerp(Side, accent, .4f) : Off; c.Price.color = can || best ? Color.white : Dim;
        }

        void Rewriting(VaporState s, VaporInput input)
        {
            int gain = s.RewriteGain; bool can = gain > 0 && !s.Full, sure = Time.time < rewriteUntil; string next = Language(s.Data.Rewrites);
            rewriteInfo.text = F("The code is a mess. What if you wrote all of it again, in <color=#4EC9B0>{0}</color>?", next) + "\n\n" + T("You lose every game, every agent and all the money. You keep the experience, and the perks you buy with it, forever.") + "\n\n" +
                $"{T("Experience")}  <color=#FFD866>{s.Data.Experience}</color>\n{T("A rewrite now brings")}  <color=#FFD866>{gain}</color>\n<color=#858585>{(gain == 0 ? T("It takes 1,000,000 games to learn something.") : T("More games bring more experience."))}</color>";
            rewrite.color = !can ? Off : sure ? Hex(0xC72E3F) : ButtonBlue; rewriteText.color = can ? Color.white : Dim;
            rewriteText.text = sure && can ? T("Click again to delete everything") : F("Rewrite everything in {0}", next);
            if (input.Pressed && Over(rewrite, input.Pointer))
            {
                if (!can) vapor.Sounds.No(); else if (!sure) { rewriteUntil = Time.time + 3; vapor.Sounds.Pick(); } else { rewriteUntil = 0; vapor.Rewrite(next); return; }
            }
            for (int i = 0; i < perks.Length; i++)
            {
                var p = (VaporPerk)i; var c = perks[i]; var d = VaporPerkDef.All[i]; bool pay = s.Data.Experience >= s.PerkCost(p);
                Paint(c, input, true, pay, false, Accents[i * 2]);
                c.Title.text = T(d.Name); c.Tier.text = F("Level {0}", s.Perk(p)); c.Effect.text = T(d.Effect); c.Price.text = F("Learn  {0} XP", s.PerkCost(p));
                if (input.Pressed && Over(c.Back, input.Pointer)) { if (vapor.BuyPerk(p)) c.Punch = 1; }
            }
        }

    }
}
