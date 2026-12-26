using System.Collections.Generic;
using System.Globalization;
using VaporStore.Core;
using UnityEngine;
using UnityEngine.UI;

namespace VaporStore
{
    /// Everything on the screen, laid out like a code editor: upgrades are extensions, games are files, the store is a preview.
    public sealed class VaporScreen : MonoBehaviour
    {
        sealed class Card { public Image Back, Button; public RawImage Icon; public Text Title, Tier, Effect, Price; public float Punch; }
        sealed class Row { public Image Button; public Text Info, Do; }
        sealed class Activity { public Image Hit, Bar, Badge; public RawImage Icon; public Text Count; }

        Vapor vapor;
        Card[] cards, perks; Row[] actions; Activity[] activities; Transform[] views;
        VaporStorePage page; VaporCover tipCover; VaporCakes cakes; VaporChat chat;
        VaporCover[] covers; Text[] releases;
        Image tip, toast, status, rewrite;
        Text money, income, viewName, stats, terminal, problems, warning, tipText, toastText, statusLeft, statusRight, rewriteInfo, rewriteText;
        readonly long[] latest = new long[15];
        readonly List<string> log = new List<string>();
        float rewriteUntil, nextRelease, nextLog, toastUntil;
        double shownMoney; int view;

        // Sizes in units of a screen that is 1080 high
        const float TitleHigh = 36, StatusHigh = 26, ActivityWide = 56, SideWide = 400, PanelHigh = 214, TabHigh = 36, CrumbHigh = 24, StoreWide = VaporStorePage.Wide, TipWide = 560, CardHigh = 98, StatsWide = 370, ProblemsWide = 470;
        const int LogoIcon = 40, SteamIcon = 136, LogLines = 8;
        static readonly int[] UpgradeIcons = { 42, 43, 44, 45, 46, 47, 28, 37, 34 }, PerkIcons = { 11, 28, 37, 46 }, ViewIcons = { 42, 45, 27 };
        static readonly string[] ViewNames = { "EXTENSIONS: MARKETPLACE", "SOURCE CONTROL: REWRITE", "EXPLORER: JUST RELEASED" };
        static readonly string[] Languages = { "Rust", "Go", "Zig", "Rust again", "a language made by agents", "assembly, for the climate", "plain English", "interpretive dance", "soup" };
        static readonly CultureInfo Us = CultureInfo.InvariantCulture;

        static Color Hex(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
        static readonly Color Editor = Hex(0x1E1E1E), Side = Hex(0x252526), Bar = Hex(0x333333), TitleBar = Hex(0x3C3C3C), TabOff = Hex(0x2D2D2D), Line = Hex(0x454545), Hover = Hex(0x37373D), Off = Hex(0x3A3D41),
            Words1 = Hex(0xCCCCCC), Dim = Hex(0x858585), Blue = Hex(0x007ACC), ButtonBlue = Hex(0x0E639C), Green = Hex(0x89D185), Yellow = Hex(0xFFD866), Red = Hex(0xF48771), Purple = Hex(0x8A3FA8), Orange = Hex(0xCC6633);
        /// One colour for every upgrade.
        static readonly Color[] Accents = { Hex(0x8E5BF0), Hex(0xD9691A), Hex(0x0F9A9E), Hex(0x3F9E35), Hex(0xD93A86), Hex(0xB98200), Hex(0x2B7DE0), Hex(0xC2413B), Hex(0x2EA043) };

        static readonly string[] Units = { "", "K", "M", "B", "T", "Qa", "Qi" };
        public static string Short(double v)
        {
            if (v < 100) return v.ToString(v < 10 && v != System.Math.Floor(v) ? "0.##" : "0.#", Us);
            if (v < 100000) return v.ToString("N0", Us);
            int u = 0; while (v >= 999.5 && u < Units.Length - 1) { v /= 1000; u++; }
            return v.ToString(v < 10 ? "0.00" : v < 100 ? "0.0" : "0", Us) + Units[u];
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
            cakes = air.AddComponent<VaporCakes>(); cakes.Init(page, chat.PublishButton, v.Map, icons, SteamIcon);

            toast = Box(root, Line, LowRight, -ProblemsWide - 10, StatusHigh + 10, 416, 92); Area(toast.transform, Side, 1, 1, 1, 1);
            Ui.Icon(toast.transform, icons, LogoIcon, new Vector2(0, .5f), new Vector2(10, 0), 62);
            toastText = Fit(Words(toast.transform, 18, TextAnchor.MiddleLeft, Words1, TopLeft, 84, -8, 322, 76), 12);

            tip = Box(root, Line, Low, 0, 0, TipWide, 150); Area(tip.transform, Side, 1, 1, 1, 1);
            tipCover = VaporCover.Create(tip.transform, v.Map, TopLeft, new Vector2(10, -10), 130);
            tipText = Fit(Words(tip.transform, 18, TextAnchor.UpperLeft, Words1, TopLeft, 152, -10, TipWide - 162, 132), 12);
            var top = new GameObject("Menus", typeof(RectTransform)); top.transform.SetParent(root, false); var tr = (RectTransform)top.transform; tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one; tr.offsetMin = tr.offsetMax = Vector2.zero;
            Menu = top.AddComponent<VaporMenu>(); Menu.Init(v, this, TitleHigh);
            Show(0); chat.Say(v.State.Published > 0 ? "Welcome back. I kept your ideas. There was one." : "Hello! I am your agent. I make games, you click Publish. Neither of us plays them.");
        }

        void Chat(Transform main, Material covermat, Texture icons)
        {
            var bar = Area(main, Side, 0, 0, StoreWide + 1, 0); Top(bar, TabHigh);
            var active = Box(bar.transform, Editor, TopLeft, 0, 0, 170, TabHigh); Box(active.transform, Blue, TopLeft, 0, 0, 170, 2);
            Ui.Icon(active.transform, icons, 42, new Vector2(0, .5f), new Vector2(8, 0), 28);
            Words(active.transform, 16, TextAnchor.MiddleLeft, Color.white, TopLeft, 42, 0, 124, TabHigh).text = "Agent chat";
            var area = Area(main, Editor, 0, PanelHigh + 1, StoreWide + 1, TabHigh); area.gameObject.AddComponent<RectMask2D>();
            chat = area.gameObject.AddComponent<VaporChat>(); chat.Init(covermat, icons);
        }

        static void Top(Graphic g, float high) { var r = g.rectTransform; r.anchorMin = new Vector2(0, 1); r.offsetMin = new Vector2(r.offsetMin.x, r.offsetMax.y - high); }

        void StoreTab(Transform main, Material covermat, Texture icons)
        {
            Box(main, Line, TopRight, -StoreWide, 0, 1, 1080 - TitleHigh - StatusHigh - PanelHigh);
            var b = Box(main, Editor, TopRight, 0, 0, StoreWide, 1080 - TitleHigh - StatusHigh - PanelHigh).transform;
            Box(b, Side, TopLeft, 0, 0, StoreWide, TabHigh);
            var tab = Box(b, Editor, TopLeft, 0, 0, 170, TabHigh).transform; Box(tab, Purple, TopLeft, 0, 0, 170, 2);
            Ui.Icon(tab, icons, LogoIcon, new Vector2(0, .5f), new Vector2(8, 0), 28);
            Words(tab, 16, TextAnchor.MiddleLeft, Color.white, TopLeft, 42, 0, 124, TabHigh).text = "Vapor Store";
            var go = new GameObject("Store page", typeof(RectTransform)); go.transform.SetParent(b, false); var r = (RectTransform)go.transform;
            r.anchorMin = r.anchorMax = r.pivot = TopLeft; r.anchoredPosition = new Vector2(0, -TabHigh); r.sizeDelta = new Vector2(VaporStorePage.Wide, VaporStorePage.High);
            page = go.AddComponent<VaporStorePage>(); page.Init(covermat, icons, LogoIcon);
        }

        void Panel(Transform main)
        {
            var p = Area(main, Editor, 0, 0, 0, 0); p.rectTransform.anchorMax = new Vector2(1, 0); p.rectTransform.offsetMax = new Vector2(0, PanelHigh); var t = p.transform;
            var line = Area(t, Line, 0, 0, 0, 0); Top(line, 1);
            Words(t, 14, TextAnchor.MiddleLeft, Color.white, TopLeft, 16, -4, 300, 26).text = "OUTPUT";
            stats = Words(t, 16, TextAnchor.UpperLeft, Words1, TopLeft, 16, -34, StatsWide - 20, 176); stats.lineSpacing = 1.12f;
            var middle = Area(t, Editor, StatsWide, 0, ProblemsWide, 1); middle.gameObject.AddComponent<RectMask2D>();
            Words(middle.transform, 14, TextAnchor.MiddleLeft, Color.white, TopLeft, 12, -3, 300, 26).text = "TERMINAL";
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
            money = Words(side, 44, TextAnchor.MiddleLeft, Green, TopLeft, 16, -32, 230, 58, true); Fit(money, 24);
            income = Words(side, 18, TextAnchor.MiddleRight, Words1, TopRight, -14, -36, 160, 54);
            views = new Transform[3];
            for (int i = 0; i < 3; i++) views[i] = Box(side, Side, TopLeft, 0, -96, SideWide, high - 96).transform;

            cards = new Card[VaporUpgradeDef.All.Length];
            for (int i = 0; i < cards.Length; i++) cards[i] = MakeCard(views[0], icons, UpgradeIcons[i], -i * (CardHigh + 4), Accents[i]);

            rewriteInfo = Words(views[1], 17, TextAnchor.UpperLeft, Words1, TopLeft, 18, -4, 366, 270);
            rewrite = Box(views[1], ButtonBlue, TopLeft, 18, -282, 364, 46); rewriteText = Fit(Fill(Words(rewrite.transform, 18, TextAnchor.MiddleCenter, Color.white, Mid, 0, 0, 0, 0), 4, 0, 4, 0), 12);
            perks = new Card[VaporPerkDef.All.Length];
            for (int i = 0; i < perks.Length; i++) perks[i] = MakeCard(views[1], icons, PerkIcons[i], -350 - i * (CardHigh + 4), Accents[i * 2]);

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
            var c = new Card { Back = b, Icon = Ui.Icon(t, icons, icon, TopLeft, new Vector2(12, -12), 66) };
            c.Title = Words(t, 19, TextAnchor.MiddleLeft, Color.white, TopLeft, 90, -4, 300, 26, true);
            c.Tier = Fit(Words(t, 16, TextAnchor.MiddleLeft, Color.Lerp(accent, Color.white, .5f), TopLeft, 90, -29, 302, 36), 12);
            c.Effect = Fit(Words(t, 15, TextAnchor.MiddleLeft, Dim, TopLeft, 90, -63, 152, 32), 11);
            c.Button = Box(t, ButtonBlue, LowRight, -10, 6, 140, 27); c.Price = Fit(Fill(Words(c.Button.transform, 16, TextAnchor.MiddleCenter, Color.white, Mid, 0, 0, 0, 0), 3, 0, 3, 0), 10);
            return c;
        }

        void TitleAndStatus(Transform root, Texture icons)
        {
            var title = Area(root, TitleBar, 0, 0, 0, 0); Top(title, TitleHigh); var t = title.transform;
            Ui.Icon(t, icons, LogoIcon, new Vector2(0, .5f), new Vector2(12, 0), 32);
            var search = Box(t, Side, Mid, 0, 0, 480, 24); Fill(Words(search.transform, 15, TextAnchor.MiddleCenter, Words1, Mid, 0, 0, 0, 0), 0, 0, 0, 0).text = "<color=#FF6FB5>V</color><color=#FFA94D>a</color><color=#FFE066>p</color><color=#69DB7C>o</color><color=#5CC8FF>r</color>: the store that never runs out of games";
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
            Log($"<color=#89D185>$</color> install {d.Name.ToLowerInvariant().Replace(' ', '-')}@{level}{(d.Tiers != null ? $"  <color=#858585># {d.Tiers[level]}</color>" : "")}");
        }
        public void Overflowed() { cakes.Clear(); chat.Clear(); page.Clear(); page.Flash(); System.Array.Fill(latest, -1); Releases(); Show(view); }

        public void Show(int which)
        {
            view = which; viewName.text = ViewNames[view];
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
            nextLog = Time.time + 1.2f; var g = new VaporGame((uint)now); Log($"<color=#4EC9B0>published</color> {g.Title}");
        }

        void Releases()
        {
            if (view != 2) return;
            for (int i = 0; i < latest.Length; i++)
            {
                bool there = latest[i] >= 0; covers[i].gameObject.SetActive(there); releases[i].text = there ? "" : i == 0 ? "No games yet. A better time." : ""; if (!there) continue;
                var g = new VaporGame((uint)latest[i]); covers[i].Show(g.Id, true); releases[i].text = $"<color=#FFFFFF>{g.Title}</color>\n{g.Review}";
            }
        }

        void Update()
        {
            var s = vapor.State; var input = vapor.Input;
            for (int i = 0; i < cards.Length; i++) if (s.Level((VaporUpgrade)i) > 0 || Unlocked(s, (VaporUpgrade)i) && s.Money >= s.Cost((VaporUpgrade)i) * .3) s.Data.Seen |= 1 << i;
            if (input.Pressed) for (int i = 0; i < activities.Length; i++) if (Over(activities[i].Hit, input.Pointer)) { Show(i); vapor.Sounds.Pick(); }

            shownMoney += (s.Money - shownMoney) * (1 - System.Math.Exp(-14 * Time.deltaTime)); if (System.Math.Abs(s.Money - shownMoney) < .5) shownMoney = s.Money;
            money.text = "$" + Short(System.Math.Floor(shownMoney)); income.text = $"${Short(s.MoneyPerSecond)}\nper second";
            chat.Show(s, input); Status(s); Stats(s); Problems(s);

            if (page.Show(s, input)) vapor.Sounds.Pick();

            if (toast.gameObject.activeSelf != Time.time < toastUntil) toast.gameObject.SetActive(Time.time < toastUntil);
            Tip(s, input);
            if (view == 0) Cards(s, input); else if (view == 1) Rewriting(s, input);
            int can = 0; for (int i = 0; i < cards.Length; i++) if (Shown(i) && s.CanBuy((VaporUpgrade)i)) can++;
            Badge(0, can); Badge(1, s.Data.Experience > 0 ? s.Data.Experience : s.RewriteGain); Badge(2, 0);
        }

        static bool Unlocked(VaporState s, VaporUpgrade u) => u == VaporUpgrade.Testers ? s.HasBugs : u != VaporUpgrade.Trends || s.HasTrends;
        void Badge(int i, int count) { var a = activities[i]; a.Badge.gameObject.SetActive(count > 0); a.Count.text = count > 99 ? "99+" : count.ToString(); }

        void Status(VaporState s)
        {
            status.color = s.Full ? Orange : s.OnSale ? Purple : Blue;
            statusLeft.text = $"branch: {(s.Data.Following ? Slug(s) : "main")}      {Bugs(s)} {(Bugs(s) == 1 ? "problem" : "problems")}      {(s.Data.Rewrites > 0 ? $"written in {Language(s.Data.Rewrites - 1)}" : "TypeScript, probably")}";
            statusRight.text = $"{(s.Data.Goose > 0 ? $"goose: {VaporGoose.Mood(s.Data.Goose - 1)}      " : "")}{Short(s.Drafts)} waiting for you      UTF-32      {Short(s.GamesPerSecond)} games per second";
        }

        static string Slug(VaporState s) => (VaporGame.Noun(s.Data.TrendNoun) + "-" + VaporGame.Genre(s.Data.TrendGenre)).ToLowerInvariant();
        public string TrendBranch => Slug(vapor.State);

        static int Bugs(VaporState s) => (int)System.Math.Ceiling(s.Data.Bugs);
        static string Language(int i) => Languages[i % Languages.Length];

        void Stats(VaporState s)
        {
            double played = s.Data.PlayedByHumans + s.Data.PlayedByBots; string N(string c, double v) => $"<color=#{c}>{Short(v)}</color>";
            stats.text = $"Agents  {N("C4A5FF", s.Agents)}\nCode  {N("9CDCFE", s.LinesPerSecond)} lines per second\nOne game  {N("89D185", s.LinesPerGame)} lines, sells for <color=#89D185>${Short(s.Price)}</color>\nNew games  {N("FFD866", s.GamesPerSecond)} per second\n" +
                $"Played by humans  {N("FFA94D", System.Math.Floor(s.Data.PlayedByHumans))}\nPlayed by agents  {N("FF8AC9", System.Math.Floor(s.Data.PlayedByBots))}\nPlayed by nobody  {N("F48771", System.Math.Max(0, System.Math.Floor(s.Published - played)))}" +
                (s.Data.Overflows + s.Data.Rewrites > 0 ? $"\nStores filled  {N("4EC9B0", s.Data.Overflows)}, rewritten  {N("4EC9B0", s.Data.Rewrites)}" : "");
        }

        void Problems(VaporState s)
        {
            int bugs = Bugs(s); problems.text = bugs > 0 ? $"PROBLEMS   <color=#FFD866>{(bugs > 99 ? "99+" : bugs.ToString())}</color>" : "PROBLEMS";
            Action(0, s.HasBugs, bugs > 0 && !s.Full, "Quick Fix  (F)", !s.HasBugs ? $"Bugs start at {VaporState.BugsFrom} games. Until then they are features." : bugs == 0 ? "No problems have been detected. Suspicious." : $"<color=#FFD866>{bugs} {(bugs == 1 ? "bug" : "bugs")}</color>: all games sell for {(1 - s.BugFactor) * 100:0}% less");
            string trend = $"<color=#C586C0>{VaporGame.Noun(s.Data.TrendNoun)} {VaporGame.Genre(s.Data.TrendGenre)}</color>";
            Action(1, s.HasTrends, s.CanFollow, s.Data.Following ? "Following" : "Follow  (T)", !s.HasTrends ? $"The first trend comes at {VaporState.TrendsFrom} games." : s.Data.Following ? $"Everybody makes {trend}: price x{s.Hype.ToString("0.0", Us)}, falling" : $"Trending: {trend}\nprice x{s.Hype.ToString("0.0", Us)}, new trend in {VaporState.TrendSeconds - s.Data.TrendAge:0} s");
            Action(2, s.HasSales, s.CanSell, s.OnSale ? $"{s.Data.SaleLeft:0} s left" : s.Data.SaleWait > 0 ? $"in {s.Data.SaleWait:0} s" : "Start  (S)", !s.HasSales ? $"Sales open at {Short(VaporState.SaleFrom)} games." : s.OnSale ? "<color=#89D185>SALE!</color> Half price, 4 times the players" : "Seasonal sale: half price, 4 times the players for 12 seconds");
            warning.text = s.TooFewPlayers && !s.Full ? $"Too few players! Only {Short(s.GamesPlayedPerSecond)} of {Short(s.GamesPerSecond)} new games get played." : "";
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
            var id = (uint)page.Pointed; var g = new VaporGame(id); var d = new VaporDesign(id);
            string reuse = id == 0 || id == 1 || id == uint.MaxValue ? "An original design" : $"Design {d.Number.ToString("N0", Us)}, {(d.Variation == 0 ? "original" : d.Variation == 8 ? "flipped" : d.Variation < 8 ? "new colours" : "new colours, flipped")} ({d.Variation + 1} of 16)";
            tipText.text = id <= s.Published ? $"<color=#4EC9B0><b>{g.Title}</b></color>\nID {id.ToString("N0", Us)}   ·   {g.Hours}\n<color=#DCDCAA>{reuse}</color>\n<color=#9CDCFE>{g.Tags}</color>\n<color=#CE9178>{g.Review}</color>" : $"<color=#FFFFFF><b>Nothing here yet</b></color>\nID {id.ToString("N0", Us)} is still free.\nEnjoy the silence.";
            tipCover.Show(id, id <= s.Published);
            var r = tip.rectTransform; float scale = r.lossyScale.x; var p = input.Pointer / scale + new Vector2(22, -168);
            if (p.x + TipWide > UnityEngine.Screen.width / scale - 8) p.x -= TipWide + 44;
            r.anchoredPosition = new Vector2(p.x, Mathf.Max(8, p.y));
        }

        void Cards(VaporState s, VaporInput input)
        {
            for (int i = 0; i < cards.Length; i++)
            {
                var u = (VaporUpgrade)i; var c = cards[i]; var d = VaporUpgradeDef.All[i]; int level = s.Level(u); double cost = s.Cost(u); bool shown = Shown(i), best = double.IsInfinity(cost), can = shown && s.CanBuy(u);
                Paint(c, input, shown, can, best, Accents[i]);
                c.Title.text = shown ? $"{i + 1}.  {d.Name}" : "Not published yet";
                c.Tier.text = !shown ? "" : d.Tiers != null ? (best ? d.Tiers[level] : $"{d.Tiers[level]}  >  <color=#FFFFFF>{d.Tiers[level + 1]}</color>")
                    : u == VaporUpgrade.Agents ? $"{Short(s.Agents)} at work, the next hire brings {Short(s.AgentsPerHire)}" : $"{level} at work, each hires {Short(System.Math.Round(s.HiresPerManager, 1))}";
                c.Effect.text = shown ? d.Effect : "";
                c.Price.text = best ? "Latest version" : "Install  $" + Short(cost);
            }
        }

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
            rewriteInfo.text = $"The code is a mess. What if you wrote all of it again, in <color=#4EC9B0>{next}</color>?\n\nYou lose every game, every agent and all the money. You keep the experience, and the perks you buy with it, forever.\n\n" +
                $"Experience  <color=#FFD866>{s.Data.Experience}</color>\nA rewrite now brings  <color=#FFD866>{gain}</color>\n<color=#858585>{(gain == 0 ? "It takes 1,000,000 games to learn something." : "More games bring more experience.")}</color>";
            rewrite.color = !can ? Off : sure ? Hex(0xC72E3F) : ButtonBlue; rewriteText.color = can ? Color.white : Dim;
            rewriteText.text = sure && can ? "Click again to delete everything" : $"Rewrite everything in {next}";
            if (input.Pressed && Over(rewrite, input.Pointer))
            {
                if (!can) vapor.Sounds.No(); else if (!sure) { rewriteUntil = Time.time + 3; vapor.Sounds.Pick(); } else { rewriteUntil = 0; vapor.Rewrite(next); return; }
            }
            for (int i = 0; i < perks.Length; i++)
            {
                var p = (VaporPerk)i; var c = perks[i]; var d = VaporPerkDef.All[i]; bool pay = s.Data.Experience >= s.PerkCost(p);
                Paint(c, input, true, pay, false, Accents[i * 2]);
                c.Title.text = d.Name; c.Tier.text = $"Level {s.Perk(p)}"; c.Effect.text = d.Effect; c.Price.text = $"Learn  {s.PerkCost(p)} XP";
                if (input.Pressed && Over(c.Back, input.Pointer)) { if (vapor.BuyPerk(p)) c.Punch = 1; }
            }
        }

    }
}
