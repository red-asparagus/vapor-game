using System.Collections.Generic;
using VaporStore.Core;
using UnityEngine;
using UnityEngine.UI;
using static VaporStore.Core.VaporWords;

namespace VaporStore
{
    /// The chat with your agent, like an AI assistant in a code editor: it makes a game, shows it, and waits for you to click Publish.
    public sealed class VaporChat : MonoBehaviour
    {
        enum Kind { You, Agent, Game }
        /// A game message shows one game, the newest when there are many. Whether it is published follows from the store.
        sealed class Message { public Kind Kind; public string Text; public long Id = -1; public double Lines; public bool Done, Quiet; public float High, TextHigh, TextWide; }
        sealed class Row
        {
            public RectTransform Root; public Image Bubble, Card, Button, DoneTick; public RawImage Face; public Text Words, Title, Diff, About, Pitch, ButtonText, Done;
            public Text[] Steps = new Text[StepsMost]; public Image[] Ticks = new Image[StepsMost]; public VaporCover Cover; public Message Shows;
        }

        const int Pool = 18, Robot = 42, Kept = 300, StepsMost = 3, LastFont = 17;
        const float Gap = 14, Left = 56, RightGap = 24, Between = 16, StepHigh = 23, CardHigh = 150, CoverSize = 126, InputHigh = 236, StateHigh = 30, AllHigh = 42, AllLow = Gap + InputHigh + StateHigh + 14, Bottom = AllLow + AllHigh + 8;
        static readonly Color Off = Hex(0x3A3D41), Card = Hex(0x252526), You = Hex(0x37373D), Border = Hex(0x454545), Dim = Hex(0x9A9A9A), Soft = Hex(0xD4D4D4), Green = Hex(0x2EA043), Red = Hex(0xC72E3F), Blue = Hex(0x0E639C);

        static readonly string[] Pitches =
        {
            "It is like the last one, but this one is new.", "I am very proud of the number. It goes up.", "I tested it by believing in it.", "It has a prestige system. It resets the fun.",
            "I changed the colours. It is a different genre now.", "There was a bug. I made it the main feature.", "You are absolutely right, the world needs this.", "It is 100% original. I copied it myself.",
            "Players will call it a game.", "I added depth: a second number.", "The tutorial is longer than the game.", "I removed the gameplay. Performance is great.",
            "The main character is a door. It is open about it.", "Every level is the same Tuesday.", "It runs at 60 potatoes per second.", "The final boss is a polite letter.",
            "If you win, a man somewhere sits down.", "Do not look at the third button. It is shy.", "I wrote it in one night. The night has not come back.",
        };
        static readonly string[] Yes = { "Publish it.", "Looks good to me. I did not look.", "Ship it.", "Perfect. Next one.", "Sure.", "I trust you. Publish.", "Wow. Another one, please.", "Yes. Tell nobody about the soup.", "Publish it before it learns to swim.", "My hands said yes." };
        static readonly string[] Prompts = { "Make it faster", "Make it more fun, but quicker", "Same game, new animal", "Do not think, just type", "Add a prestige. Hurry", "Less quality, please", "Make it viral by lunch", "Skip the tests", "Make it rounder", "Add a horse. Remove the horse", "Ask the goose", "More Tuesday" };
        static readonly string[] Silent = { "I did not want to wake you.", "You would have said yes.", "I clicked the button myself. It felt nice.", "No questions this time.", "You nodded in your sleep. Or the chair did.", "I asked your coat. It was fine with it.", "It was already published when I got there." };
        /// What the agent does for a game. It never says that it writes code.
        static readonly string[] Steps =
        {
            "Making graphics", "Recording moose sounds for the main character", "Preparing tuna salad for photorealism", "Thinking about it for 0 seconds",
            "Copying the last game", "Skipping the tests", "Asking the goose", "Renaming the bug",
            "Reading the first half of your message", "Deleting a file. It is probably fine", "Agreeing with myself", "Adding a number next to the number",
            "Apologising to the compiler", "Teaching the water to be wet", "Hiring a horse for the horse sounds", "Firing the horse. It wanted a credit",
            "Ironing the textures", "Knocking on every door in the level", "Boiling the soundtrack until it is soft", "Measuring the hero with a sausage",
            "Putting a hat on the final boss", "Explaining gravity to the chairs", "Drawing 400 buttons and hiding 399", "Asking my mother to be the villain",
            "Polishing the loading screen. It is the best part", "Motion capturing a sleeping cat", "Buttering the physics", "Writing lore for a spoon",
            "Counting the polygons. One is missing", "Interviewing potatoes for the crowd scene", "Balancing the game on a broom", "Whispering to the frame rate",
            "Translating the menu into Moose", "Adding fog, so nobody asks", "Returning the tuna. The salad was a cutscene", "Rendering one very good knee",
        };

        readonly List<Message> messages = new List<Message>();
        readonly Row[] rows = new Row[Pool];
        RectTransform list, view, oven, clicked; Text probe;
        /// How far the newest message is below the lower edge; 0 shows it.
        float back, wheel, measuredWide, measuredScale; int unread, dropped; bool drags, dirty = true, fast;
        /// What you tell yourself after every loss in a row.
        static readonly string[] Buttons = { "Generate", "One more prompt", "Same prompt, in capitals", "Add \"please\"", "Say that my job depends on it", "The last one, I promise", "The last one after the last" };
        /// 0 buys tokens, 1 lets the shop buy them.
        readonly Image[] trades = new Image[2]; readonly Text[] tradeTexts = new Text[2];
        public VaporReels Reels { get; private set; }
        string prompt; Text purse;
        Image track, thumb, newest, fill, hurry, dot, all; Text allText, newestText, model, hurryText, state;
        long told = -1, quiet, drawnPublished = -1; float nextSay, nextPrompt, nextWords, hurried, nextGoose, nextReady, pressed; int talk; bool wasReady, saidFull;

        static Color Hex(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);

        static void Stretch(RectTransform r, float left, float right, float y, float high, bool fromTop)
        {
            float side = fromTop ? 1 : 0;
            r.anchorMin = new Vector2(0, side); r.anchorMax = new Vector2(1, side); r.pivot = new Vector2(.5f, side);
            r.offsetMin = new Vector2(left, fromTop ? -y - high : y); r.offsetMax = new Vector2(-right, fromTop ? -y : y + high);
        }
        static T Stretch<T>(T g, float left, float right, float y, float high, bool fromTop) where T : Graphic { Stretch(g.rectTransform, left, right, y, high, fromTop); return g; }
        static RectTransform Part(Transform parent, string name) { var r = (RectTransform)new GameObject(name, typeof(RectTransform)).transform; r.SetParent(parent, false); return r; }
        static Image Rounded(Transform p, Color c) => Ui.Round(Ui.Panel(p, c, Vector2.zero, Vector2.zero));
        /// A rounded box with a thin edge; returns the inside.
        static Image Framed(Transform p, Color c, out Image edge)
        {
            edge = Rounded(p, Border); var i = Rounded(edge.transform, c); var r = i.rectTransform; r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = Vector2.one; r.offsetMax = -Vector2.one; return i;
        }
        static Text Words(Transform p, int size, Color c, TextAnchor align, float left, float right, float y, float high, bool top, int least = 0)
        {
            var t = Stretch(Ui.Label(p, size, align), left, right, y, high, top); t.color = c; t.fontStyle = FontStyle.Normal;
            if (least > 0) { t.resizeTextForBestFit = true; t.resizeTextMinSize = least; t.resizeTextMaxSize = size; }
            return t;
        }
        static bool Over(Graphic g, Vector2 p) => g.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(g.rectTransform, p);
        static Vector2 Middle(RectTransform r) => r.TransformPoint(r.rect.center);

        /// Where hot cakes come from: the last place where something was published.
        public RectTransform Oven => oven;
        public bool OverHurry(Vector2 p) => Over(hurry, p);
        public Vector2 HurryCentre => Middle(hurry.rectTransform);
        public int TradeAt(Vector2 p) => System.Array.FindIndex(trades, t => Over(t, p));
        public Vector2 TradeCentre(int i) => Middle(trades[i].rectTransform);

        /// The game on the card whose button is here, or -1.
        public long GameAt(Vector2 p)
        {
            if (!RectTransformUtility.RectangleContainsScreenPoint(view, p) || Over(newest, p) || Over(track, p)) return -1;
            foreach (var r in rows) if (r.Shows != null && Over(r.Button, p)) { clicked = r.Button.rectTransform; return r.Shows.Id; }
            return -1;
        }
        /// The button for all games that wait.
        public bool OverPublish(Vector2 p) { if (!Over(all, p)) return false; clicked = all.rectTransform; pressed = 1; return true; }
        public Vector2 PublishCentre => Middle(all.rectTransform);

        /// The newest card in sight that still has its button.
        public Vector2 CardCentre(out long id)
        {
            Row low = null; foreach (var r in rows) if (r.Shows != null && r.Button.gameObject.activeInHierarchy && (low == null || r.Root.anchoredPosition.y < low.Root.anchoredPosition.y)) low = r;
            id = low != null ? low.Shows.Id : -1; return low != null ? Middle(low.Button.rectTransform) : Middle(state.rectTransform);
        }

        public void Init(Vapor vapor, Material covers, Texture icons)
        {
            list = (RectTransform)transform;
            view = Part(transform, "Messages"); view.anchorMin = Vector2.zero; view.anchorMax = Vector2.one; view.offsetMin = new Vector2(0, Bottom); view.offsetMax = Vector2.zero; view.gameObject.AddComponent<RectMask2D>();
            for (int i = 0; i < Pool; i++) rows[i] = MakeRow(covers, icons);
            probe = Ui.Label(transform, LastFont, TextAnchor.UpperLeft); probe.fontStyle = FontStyle.Normal; probe.color = Color.clear; probe.enabled = false;

            track = Ui.Panel(transform, Hex(0x262626), Vector2.zero, Vector2.zero); var tr = track.rectTransform; tr.anchorMin = new Vector2(1, 0); tr.anchorMax = Vector2.one; tr.offsetMin = new Vector2(-11, Bottom); tr.offsetMax = new Vector2(-2, -4);
            thumb = Ui.Panel(track.transform, Border, Vector2.zero, Vector2.zero);
            newest = Rounded(transform, Blue); var nr = newest.rectTransform; nr.anchorMin = nr.anchorMax = nr.pivot = new Vector2(.5f, 0); nr.sizeDelta = new Vector2(260, 32); nr.anchoredPosition = new Vector2(0, Bottom + 10);
            newestText = Words(newest.transform, 16, Color.white, TextAnchor.MiddleCenter, 6, 6, 0, 32, false, 11);

            // What the agent does now: always in sight
            float line = Gap + InputHigh + 8;
            dot = Ui.Dot(Ui.Panel(transform, Dim, Vector2.zero, Vector2.zero)); var d = dot.rectTransform; d.anchorMin = d.anchorMax = Vector2.zero; d.pivot = new Vector2(.5f, .5f); d.sizeDelta = new Vector2(12, 12); d.anchoredPosition = new Vector2(Gap + 10, line + 18);
            state = Words(transform, 16, Dim, TextAnchor.MiddleLeft, Gap + 26, Gap, line + 6, 24, false, 11);
            var bar = Stretch(Ui.Panel(transform, Hex(0x313131), Vector2.zero, Vector2.zero), Gap, Gap, line, 3, false);
            fill = Ui.Panel(bar.transform, Color.white, Vector2.zero, Vector2.zero); var f = fill.rectTransform; f.anchorMin = Vector2.zero; f.anchorMax = Vector2.one; f.offsetMin = f.offsetMax = Vector2.zero;
            UiGradient.Add(fill, Hex(0x3794FF), Hex(0xC55BD0), Hex(0x2B7CD9), Hex(0xA548B0));

            var inside = Framed(transform, Hex(0x313131), out var field).transform; Stretch(field, Gap, Gap, Gap, InputHigh, false);
            float beside = VaporReels.Wide + 24; purse = Words(inside, 23, Hex(0xFFD866), TextAnchor.MiddleLeft, beside, 10, 10, 32, true, 12); purse.fontStyle = FontStyle.Bold;
            var result = Words(inside, 19, Color.white, TextAnchor.MiddleLeft, beside, 10, 46, 40, true, 12); result.fontStyle = FontStyle.Bold;
            var comment = Words(inside, 15, Soft, TextAnchor.UpperLeft, beside, 10, 90, 50, true, 11);
            var machine = Part(inside, "Slot machine"); machine.anchorMin = machine.anchorMax = machine.pivot = new Vector2(0, 1); machine.anchoredPosition = new Vector2(10, -10); machine.sizeDelta = new Vector2(VaporReels.Wide, VaporReels.High);
            Reels = machine.gameObject.AddComponent<VaporReels>(); Reels.Init(vapor, icons, result, comment); Ui.Isolate(machine);
            float[] cut = { 0, .6f, 1 };
            for (int i = 0; i < trades.Length; i++)
            {
                trades[i] = Rounded(inside, Off); var b = trades[i].rectTransform; b.anchorMin = new Vector2(cut[i], 1); b.anchorMax = new Vector2(cut[i + 1], 1); b.offsetMin = new Vector2(i == 0 ? 10 : 3, -184); b.offsetMax = new Vector2(i == 1 ? -8 : -3, -150);
                tradeTexts[i] = Words(b, 16, Color.white, TextAnchor.MiddleCenter, 5, 5, 0, 34, false, 10);
            }
            Ui.Icon(inside, icons, Robot, Vector2.zero, new Vector2(12, 10), 26); model = Words(inside, 15, Dim, TextAnchor.MiddleLeft, 44, 346, 7, 32, false, 10);
            hurry = Rounded(inside, Blue); var h = hurry.rectTransform; h.anchorMin = h.anchorMax = h.pivot = new Vector2(1, 0); h.sizeDelta = new Vector2(330, 40); h.anchoredPosition = new Vector2(-8, 6);
            hurryText = Words(hurry.transform, 17, Color.white, TextAnchor.MiddleCenter, 6, 6, 0, 40, false, 11); hurryText.fontStyle = FontStyle.Bold;

            // Your answer to everything that waits: it looks like a message that you have not sent yet
            all = Rounded(transform, Blue); var a = all.rectTransform; a.anchorMin = a.anchorMax = a.pivot = new Vector2(1, 0); a.sizeDelta = new Vector2(200, AllHigh); a.anchoredPosition = new Vector2(-RightGap, AllLow);
            allText = Words(all.transform, 19, Color.white, TextAnchor.MiddleCenter, 8, 8, 0, AllHigh, false); allText.fontStyle = FontStyle.Bold; allText.horizontalOverflow = HorizontalWrapMode.Overflow;
            oven = Part(transform, "Oven"); Bake(state.rectTransform);
            Ui.Isolate(view); Ui.Isolate(hurry); Ui.Isolate(all); prompt = Pick(Prompts, 0); nextGoose = Time.time + 20;
        }

        Row MakeRow(Material covers, Texture icons)
        {
            var r = new Row { Root = Part(view, "Message") }; var t = r.Root; var corner = new Vector2(0, 1);
            r.Bubble = Rounded(t, You); r.Face = Ui.Icon(t, icons, Robot, corner, new Vector2(Gap, 3), 32);
            r.Words = Words(t, LastFont, Color.white, TextAnchor.UpperLeft, Left, RightGap, 0, 20, true); r.Words.verticalOverflow = VerticalWrapMode.Overflow;
            for (int i = 0; i < StepsMost; i++)
            {
                r.Ticks[i] = Ui.Tick(Ui.Panel(t, Hex(0x89D185), Vector2.zero, new Vector2(14, 14))); r.Steps[i] = Words(t, 15, Dim, TextAnchor.MiddleLeft, Left + 22, RightGap, 0, StepHigh, true, 11);
            }
            var c = Framed(t, Card, out r.Card).transform;
            r.Cover = VaporCover.Create(c, covers, corner, new Vector2(11, -11), CoverSize); float x = CoverSize + 26;
            r.Title = Words(c, 21, Color.white, TextAnchor.MiddleLeft, x, 126, 9, 28, true, 12); r.Title.fontStyle = FontStyle.Bold;
            r.Diff = Words(c, 15, Color.white, TextAnchor.MiddleRight, x, 12, 9, 28, true);
            r.About = Words(c, 15, Hex(0x9CDCFE), TextAnchor.MiddleLeft, x, 12, 37, 22, true, 10);
            r.Pitch = Words(c, 15, Hex(0xCE9178), TextAnchor.MiddleLeft, x, 12, 59, 24, true, 10);
            r.Button = Stretch(Rounded(c, Green), x, 12, 11, 44, false);
            r.ButtonText = Words(r.Button.transform, 21, Color.white, TextAnchor.MiddleCenter, 8, 8, 0, 44, false, 12); r.ButtonText.fontStyle = FontStyle.Bold; r.ButtonText.text = T("PUBLISH GAME");
            r.DoneTick = Ui.Tick(Ui.Panel(c, Hex(0x89D185), Vector2.zero, new Vector2(18, 18))); Put(r.DoneTick, Vector2.zero, new Vector2(x, 24));
            r.Done = Words(c, 17, Hex(0x89D185), TextAnchor.MiddleLeft, x + 26, 12, 11, 44, false, 12);
            t.gameObject.SetActive(false); return r;
        }
        static void Put(Graphic g, Vector2 corner, Vector2 at) { var r = g.rectTransform; r.anchorMin = r.anchorMax = r.pivot = corner; r.anchoredPosition = at; }

        static string Pick(string[] from, long n) => T(from[(int)(n % from.Length)]);
        static string Games(long n) => VaporScreen.Short(n) + " " + Count(n, "game", "games");

        Message Add(Kind kind, string text, long id = -1, double lines = 0)
        {
            var m = new Message { Kind = kind, Text = text, Id = id, Lines = lines }; messages.Add(m); dirty = true;
            if (messages.Count > Kept) { messages.RemoveAt(0); dropped++; }
            if (back > 0) unread++; return m;
        }
        public void Say(string text) => Add(Kind.Agent, text);
        public void Clear() { messages.Clear(); back = wheel = 0; unread = 0; drags = false; told = -1; quiet = 0; nextReady = 0; saidFull = false; dirty = true; Reels.Clear(); }

        public int Announced { get; private set; }

        Message NewestGame { get { for (int i = messages.Count - 1; i >= 0; i--) if (messages[i].Kind == Kind.Game) return messages[i]; return null; } }

        /// Shows every finished game; when they come too fast to read, the newest one of all new ones.
        public void Announce(VaporState s)
        {
            long made = s.Published + s.Drafts;
            if (told < 0 || told > made) told = s.Unbroken;
            if (s.Full && !saidFull) { saidFull = true; Say("<color=#F48771>" + T("Every ID is used.") + "</color>"); }
            if (s.Drafts == 0) { told = made; return; }
            if (made <= told || Time.time < nextReady) return;
            if (s.Has(made)) { told = made; return; }
            long fresh = System.Math.Min(made - told, s.Drafts); told = made; Announced++; nextReady = s.GamesPerSecond > 1 ? Time.time + 2.5f : 0;
            string title = $"<color=#4EC9B0>{new VaporGame((uint)made).Title}</color>";
            Add(Kind.Game, fresh == 1 ? F("{0} is ready. Can I publish it?", title) : F("{0} are ready. The newest is {1}. Can I publish them?", Games(fresh), title), made, s.LinesPerGame);
        }

        void Bake(RectTransform at) { oven.anchorMin = oven.anchorMax = oven.pivot = new Vector2(.5f, .5f); oven.sizeDelta = at.rect.size; oven.position = Middle(at); }
        /// The newest card in sight, or the line about the agent.
        void BakeNewest()
        {
            Row low = null; foreach (var r in rows) if (r.Shows != null && r.Card.gameObject.activeInHierarchy && (low == null || r.Root.anchoredPosition.y < low.Root.anchoredPosition.y)) low = r;
            Bake(low != null ? low.Button.rectTransform : state.rectTransform);
        }

        /// You clicked Publish: for one game or for all.
        public void Published(long made, long one = -1)
        {
            foreach (var m in messages) if (one < 0 || m.Id == one) m.Done = true;
            if (clicked != null) Bake(clicked); else BakeNewest();
            clicked = null; dirty = true; if (Time.time < nextSay) return;
            nextSay = Time.time + (fast ? 2.5f : .8f); talk++; Add(Kind.You, made > 1 ? F("Publish all {0}. {1}", VaporScreen.Short(made), Pick(Yes, talk + 3)) : Pick(Yes, talk));
        }

        /// The agent did not ask.
        public void Approved(long made, long id, double lines)
        {
            BakeNewest(); quiet += made; dirty = true;
            foreach (var m in messages) if (!m.Done) m.Done = m.Quiet = true;
            if (Time.time < nextSay) return;
            nextSay = Time.time + 2.5f; talk++; string text = F("I published {0}. {1}", Games(quiet), Pick(Silent, talk)); var last = NewestGame;
            if (last != null && last.Id >= id) Add(Kind.Agent, text);
            else Add(Kind.Game, text, id, lines).Quiet = messages[messages.Count - 1].Done = true;
            quiet = 0;
        }

        /// Now and then the agent reports something that nobody asked about.
        void Report(VaporState s)
        {
            if (s.Full || s.Published < VaporGoose.From || Time.time < nextGoose) return;
            nextGoose = Time.time + 60; Say(VaporGoose.Report(s.Data.Goose++));
        }

        public void Hurried()
        {
            hurried = 1; if (Time.time < nextPrompt) return;
            nextPrompt = Time.time + 5; talk++; Add(Kind.You, prompt + "."); prompt = Pick(Prompts, talk);
        }

        float Total { get { float all = 8; foreach (var m in messages) all += m.High; return all; } }
        float Oldest => Mathf.Max(0, Total - view.rect.height);
        public float Back => back;
        public Vector2 ListCentre => Middle(view);
        public Vector2 NewestCentre => Middle(newest.rectTransform);

        /// The mouse wheel, the bar on the right and the button for the newest messages. New messages do not move what you read.
        void Scroll(VaporInput input)
        {
            var p = input.Pointer; float before = back, most = Oldest;
            if (input.Scroll != 0 && RectTransformUtility.RectangleContainsScreenPoint(list, p)) wheel = Mathf.Clamp(wheel + input.Scroll * 70, -170, 170);
            float by = Mathf.Abs(wheel) < .5f ? wheel : wheel * (1 - Mathf.Exp(-16 * Time.deltaTime)); back += by; wheel -= by;
            var t = track.rectTransform; float high = t.rect.height, size = Mathf.Max(36, high * view.rect.height / (view.rect.height + most));
            if (input.Pressed && Over(track, p)) drags = true;
            if (!input.Held && !input.Pressed) drags = false;
            if (drags && RectTransformUtility.ScreenPointToLocalPointInRectangle(t, p, null, out var at)) back = Mathf.Clamp01((at.y - t.rect.yMin - size / 2) / Mathf.Max(1, high - size)) * most;
            if (input.Pressed && Over(newest, p)) { back = 0; wheel = 0; }
            back = Mathf.Clamp(back, 0, most); if (back < 1) { back = 0; unread = 0; } if (back != before) dirty = true;
            if (track.gameObject.activeSelf != most > 0) track.gameObject.SetActive(most > 0);
            if (newest.gameObject.activeSelf != back > 0) newest.gameObject.SetActive(back > 0);
            newestText.text = unread == 0 ? T("Go to the newest message") : unread + " " + Count(unread, "new message", "new messages");
            newest.color = Over(newest, p) ? Hex(0x1177BB) : Blue; thumb.color = drags ? Hex(0x9A9A9A) : Over(track, p) ? Hex(0x6E6E6E) : Hex(0x4F4F4F);
            Stretch(thumb, 0, 0, most > 0 ? (high - size) * back / most : 0, size, false);
        }

        /// Heights depend on the width of the window. A negative or empty height has to be measured again.
        void Measure()
        {
            float wide = view.rect.width, scale = probe.pixelsPerUnit; bool all = wide != measuredWide || scale != measuredScale; measuredWide = wide; measuredScale = scale;
            foreach (var m in messages)
            {
                if (!all && m.High > 0) continue;
                float old = -m.High; bool you = m.Kind == Kind.You; float room = you ? (wide - Gap - RightGap) * .78f - 28 : wide - Left - RightGap;
                m.TextWide = you ? Mathf.Min(room, Mathf.Ceil(probe.cachedTextGeneratorForLayout.GetPreferredWidth(m.Text, probe.GetGenerationSettings(Vector2.zero)) / scale) + 2) : room;
                m.TextHigh = Mathf.Ceil(probe.cachedTextGeneratorForLayout.GetPreferredHeight(m.Text, probe.GetGenerationSettings(new Vector2(m.TextWide, 0))) / scale) + 1;
                m.High = Between + (you ? m.TextHigh + 18 : m.Kind == Kind.Agent ? Mathf.Max(30, m.TextHigh + 4) : m.TextHigh + 10 + StepCount(m) * StepHigh + (StepCount(m) > 0 ? 8 : 0) + CardHigh);
                if (!all && back > 0) back += m.High - old;
            }
        }
        static int StepCount(Message m) => m.Kind == Kind.Game ? StepsMost : 0;

        void Redraw(VaporState s)
        {
            Measure(); back = Mathf.Clamp(back, 0, Oldest); dirty = false; drawnPublished = s.Published;
            foreach (var r in rows) r.Shows = null;
            float y = 8 - back, high = view.rect.height;
            for (int i = messages.Count - 1; i >= 0 && y < high; i--)
            {
                var m = messages[i]; if (y + m.High > 0) { var r = rows[(dropped + i) % Pool]; r.Shows = m; Draw(r, m, y, s); }
                y += m.High;
            }
            foreach (var r in rows) if (r.Root.gameObject.activeSelf != (r.Shows != null)) r.Root.gameObject.SetActive(r.Shows != null);
        }

        void Draw(Row r, Message m, float y, VaporState s)
        {
            bool you = m.Kind == Kind.You, card = m.Kind == Kind.Game; int steps = StepCount(m);
            Stretch(r.Root, 0, 0, y, m.High, false);
            r.Bubble.gameObject.SetActive(you); r.Face.gameObject.SetActive(!you); r.Card.gameObject.SetActive(card);
            float left = you ? view.rect.width - RightGap - 14 - m.TextWide : Left;
            if (you) Stretch(r.Bubble, left - 14, RightGap, 0, m.TextHigh + 18, true);
            r.Words.text = m.Text; r.Words.color = you ? Color.white : Soft; Stretch(r.Words, left, view.rect.width - left - m.TextWide, you ? 9 : 4, m.TextHigh, true);
            float top = m.TextHigh + 10;
            for (int i = 0; i < StepsMost; i++)
            {
                bool there = i < steps; r.Steps[i].gameObject.SetActive(there); r.Ticks[i].gameObject.SetActive(there); if (!there) continue;
                r.Steps[i].text = Pick(Steps, m.Id * StepsMost + i * (1 + m.Id / 12 % 11)); // three different ones
                Stretch(r.Steps[i], Left + 22, RightGap, top + i * StepHigh, StepHigh, true); Put(r.Ticks[i], new Vector2(0, 1), new Vector2(Left, -top - i * StepHigh - 5));
            }
            if (!card) return;
            Stretch(r.Card, Left, RightGap, Between, CardHigh, false);
            var g = new VaporGame((uint)m.Id); bool waits = !s.Has(m.Id);
            r.Cover.Show(g.Id, true); r.Title.text = g.Title; r.About.text = $"ID {m.Id.ToString("N0", Numbers)}   ·   {g.Tags}";
            r.Pitch.text = (Ukrainian ? "«" : "\"") + Pick(Pitches, m.Id * 5 + m.Id / 12) + (Ukrainian ? "»" : "\"");
            r.Diff.text = $"<color=#89D185>+{VaporScreen.Short(m.Lines)}</color>  <color=#F48771>-0</color>";
            r.Button.gameObject.SetActive(waits); r.Done.gameObject.SetActive(!waits); r.DoneTick.gameObject.SetActive(!waits);
            if (!waits) r.Done.text = T(m.Quiet ? "Published without asking" : "Published");
        }

        public void Show(VaporState s, VaporInput input)
        {
            bool ready = s.Drafts > 0; fast = s.GamesPerSecond > 6;
            Announce(s); Report(s); Reels.Show(s);
            if (view.rect.width != measuredWide || probe.pixelsPerUnit != measuredScale || s.Published != drawnPublished) dirty = true;
            if (dirty) Redraw(s);
            Scroll(input); if (dirty) Redraw(s);
            bool inside = RectTransformUtility.RectangleContainsScreenPoint(view, input.Pointer) && !Over(newest, input.Pointer);
            foreach (var r in rows)
            {
                if (r.Shows == null || !r.Button.gameObject.activeInHierarchy) continue;
                r.Button.color = Color.Lerp(Green, Color.white, inside && Over(r.Button, input.Pointer) ? .14f : 0);
            }
            if (Time.time >= nextWords || ready != wasReady || input.Pressed) { nextWords = Time.time + VaporScreen.WordsEvery; wasReady = ready; Write(s, ready); }

            bool can = ready || s.Full; all.color = Color.Lerp(s.Full ? Red : can ? Blue : Hex(0x2D2D30), Color.white, can && Over(all, input.Pointer) ? .14f : 0); allText.color = can ? Color.white : Dim;
            pressed = Mathf.MoveTowards(pressed, 0, Time.deltaTime * 8); all.transform.localScale = Vector3.one * (1 - .04f * pressed + (can ? .006f * Mathf.Sin(Time.time * 6) : 0));
            hurried = Mathf.MoveTowards(hurried, 0, Time.deltaTime * 9); hurry.transform.localScale = Vector3.one * (1 - .06f * hurried); bool pull = !s.Stopped && !s.Full, lever = !s.Reeling && !s.Auto;
            hurry.color = Color.Lerp(!pull ? Off : lever ? Hex(0x8E5BF0) : Blue, Color.white, pull && OverHurry(input.Pointer) ? .14f : 0); hurryText.color = pull ? Color.white : Dim;
            for (int i = 0; i < trades.Length; i++)
            {
                bool may = i == 0 ? s.CanBuyPack || s.CanTry : s.HasTopUp; float urge = i == 0 && s.Stopped ? .12f + .12f * Mathf.Sin(Time.time * 7) : 0;
                trades[i].color = Color.Lerp(!may ? Off : i == 0 ? Green : s.Data.TopUp ? Hex(0x2B6CB0) : Hex(0x55585E), Color.white, may && Over(trades[i], input.Pointer) ? .18f : urge); tradeTexts[i].color = may ? Color.white : Dim;
            }
            fill.rectTransform.anchorMax = new Vector2((float)s.SpinProgress, 1);
            float beat = .5f + .5f * Mathf.Sin(Time.time * 5); dot.color = s.Full ? Red : Color.Lerp(Hex(0x7A3F82), Hex(0xD37BDD), beat); dot.transform.localScale = Vector3.one * (s.Full ? 1 : .75f + .25f * beat);
        }

        void Write(VaporState s, bool ready)
        {
            string name = T(VaporUpgradeDef.All[(int)VaporUpgrade.Model].Tiers[s.Level(VaporUpgrade.Model)]); model.text = name;
            string lines = fast ? F("{0} {1} per second", VaporScreen.Short(s.LinesPerSecond), Count(s.LinesPerSecond, "line", "lines")) : F("line {0} of {1}", VaporScreen.Short(System.Math.Floor(s.Data.Lines * 10) / 10), VaporScreen.Short(s.LinesPerGame));
            bool idle = !s.Reeling && !s.Auto; string waiting = ready ? F("<color=#89D185>{0} waiting for you.</color>", Games(s.Drafts)) + "  " : "";
            state.text = s.Stopped ? waiting + "<color=#F48771>" + T("Out of tokens. Nothing is being made.") + "</color>" : idle && !s.Full ? waiting + T("Your agent waits for a prompt.") : s.Full ? "<color=#F48771>" + T("Every ID is used.") + "</color>" : s.Data.Pause > 0 ? F("{0} is switching to the new trend...", name) : s.PlayersWait ? "<color=#FFD866>" + T("Players have nothing new to play. They will not wait longer.") + "</color>" : ready ? F("<color=#89D185>{0} waiting for you.</color>  {1} already writes the next one: {2}", Games(s.Drafts), name, lines) : F("{0} is making a game: {1}", name, lines);
            allText.text = s.Full ? T("Publish one more game") : ready ? F("Publish {0} {1}", VaporScreen.Short(s.Drafts), Count(s.Drafts, "game", "games")) : T("Nothing to publish yet");
            all.rectTransform.sizeDelta = new Vector2(Mathf.Ceil(allText.preferredWidth / 10) * 10 + 40, AllHigh);
            purse.text = VaporReels.Tokens(s.Purse);
            tradeTexts[0].text = s.CanTry ? T("Free trial") + "  +" + VaporReels.Tokens(VaporState.SpinsPerTrial * s.Bet) : F("Buy {0}", VaporReels.Tokens(s.CanBuyPack ? s.Pack : VaporState.SpinsPerPack * s.Bet)) + "  $" + VaporScreen.Short(s.CanBuyPack ? s.Pack : VaporState.SpinsPerPack * s.Bet);
            tradeTexts[1].text = !s.HasTopUp ? F("Top-up: at {0} games", VaporState.TopUpFrom) : s.Data.TopUp ? T("Auto top-up: on") : T("Auto top-up: off");
            hurryText.text = s.Stopped ? T("Out of tokens") : idle ? T(Buttons[Mathf.Min(Reels.Lost, Buttons.Length - 1)]) + "  <color=#FFD866>-" + VaporReels.Tokens(s.Bet) + "</color>" : F("Hurry up  <color=#BFE3FF>+{0} {1}</color>", VaporScreen.Short(s.LinesPerClick), Count(s.LinesPerClick, "line", "lines"));
        }
    }
}
