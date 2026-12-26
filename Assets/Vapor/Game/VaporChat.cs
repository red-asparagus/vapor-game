using System.Collections.Generic;
using VaporStore.Core;
using UnityEngine;
using UnityEngine.UI;

namespace VaporStore
{
    /// The chat with your agent: it makes a game, shows it, and waits for you to click Publish.
    public sealed class VaporChat : MonoBehaviour
    {
        sealed class Message { public bool You; public string Text; public long Cover = -1; }
        sealed class Row { public Image Back; public RawImage Face; public VaporCover Cover; public Text Words; }

        const int Most = 6, Robot = 42, Kept = 300;
        const float RowHigh = 66, CardHigh = 226, InputHigh = 50, Gap = 14;
        static readonly Color Card = Hex(0x2D2D2D), You = Hex(0x0B5A8E), Border = Hex(0x454545), Dim = Hex(0x9A9A9A), Green = Hex(0x2EA043), Off = Hex(0x3A3D41);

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

        readonly List<Message> messages = new List<Message>();
        Row[] rows; RectTransform list;
        /// How many messages below the lowest visible one; 0 shows the newest.
        int back, unread; float wheel, nextStep; bool drags; Image track, thumb, newest; Text newestText;
        const float Bottom = InputHigh + CardHigh + 3 * Gap;
        VaporCover cover; Image publish, fill, hurry; Text title, about, pitch, publishText, prompt, hurryText, state;
        long shown = -1, told = -1, quiet; float nextGame, nextSay, nextReady, nextPrompt, pressed, hurried, nextGoose; int talk;

        static Color Hex(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);

        static T Stretch<T>(T g, float left, float right, float y, float high, bool fromTop) where T : Graphic
        {
            var r = g.rectTransform; float side = fromTop ? 1 : 0;
            r.anchorMin = new Vector2(0, side); r.anchorMax = new Vector2(1, side); r.pivot = new Vector2(.5f, side);
            r.offsetMin = new Vector2(left, fromTop ? -y - high : y); r.offsetMax = new Vector2(-right, fromTop ? -y : y + high); return g;
        }
        static Image Box(Transform p, Color c, float left, float right, float y, float high, bool top) => Stretch(Ui.Panel(p, c, Vector2.zero, Vector2.zero), left, right, y, high, top);
        static Text Words(Transform p, int size, Color c, TextAnchor align, float left, float right, float y, float high, bool top, int least = 0)
        {
            var t = Stretch(Ui.Label(p, size, align), left, right, y, high, top); t.color = c; t.fontStyle = FontStyle.Normal;
            if (least > 0) { t.resizeTextForBestFit = true; t.resizeTextMinSize = least; t.resizeTextMaxSize = size; }
            return t;
        }

        public RectTransform PublishButton => publish.rectTransform;
        public bool OverPublish(Vector2 p) => RectTransformUtility.RectangleContainsScreenPoint(publish.rectTransform, p);
        public bool OverHurry(Vector2 p) => RectTransformUtility.RectangleContainsScreenPoint(hurry.rectTransform, p);
        public Vector2 PublishCentre => publish.rectTransform.TransformPoint(publish.rectTransform.rect.center);
        public Vector2 HurryCentre => hurry.rectTransform.TransformPoint(hurry.rectTransform.rect.center);

        public void Init(Material covers, Texture icons)
        {
            list = (RectTransform)transform;
            rows = new Row[Most];
            for (int i = 0; i < Most; i++)
            {
                var r = rows[i] = new Row { Back = Box(transform, Card, 0, 0, 0, RowHigh - 8, false) }; var t = r.Back.transform; var left = new Vector2(0, .5f);
                r.Face = Ui.Icon(t, icons, Robot, left, new Vector2(8, 0), 46); r.Cover = VaporCover.Create(t, covers, left, new Vector2(60, 0), 46);
                r.Words = Words(t, 17, Color.white, TextAnchor.MiddleLeft, 0, 12, 4, RowHigh - 16, true, 12);
            }
            track = Ui.Panel(transform, Hex(0x262626), Vector2.zero, Vector2.zero); var tr = track.rectTransform; tr.anchorMin = new Vector2(1, 0); tr.anchorMax = Vector2.one; tr.offsetMin = new Vector2(-11, Bottom); tr.offsetMax = new Vector2(-2, -4);
            thumb = Ui.Panel(track.transform, Off, Vector2.zero, Vector2.zero);
            newest = Ui.Panel(transform, Hex(0x0E639C), Vector2.zero, new Vector2(250, 30)); var nr = newest.rectTransform; nr.anchorMin = nr.anchorMax = nr.pivot = new Vector2(.5f, 1); nr.anchoredPosition = new Vector2(0, -10);
            newestText = Words(newest.transform, 16, Color.white, TextAnchor.MiddleCenter, 4, 4, 0, 30, false, 11);
            var edge = Box(transform, Border, Gap, Gap, InputHigh + 2 * Gap, CardHigh, false); var card = Box(edge.transform, Card, 1, 1, 1, CardHigh - 2, false).transform;
            state = Words(card, 15, Dim, TextAnchor.MiddleLeft, 14, 14, 6, 24, true, 11);
            cover = VaporCover.Create(card, covers, new Vector2(0, 1), new Vector2(14, -34), 122);
            title = Words(card, 24, Color.white, TextAnchor.MiddleLeft, 150, 14, 32, 40, true, 14); title.fontStyle = FontStyle.Bold;
            about = Words(card, 16, Hex(0x9CDCFE), TextAnchor.MiddleLeft, 150, 14, 72, 24, true, 11);
            pitch = Words(card, 18, Hex(0xCE9178), TextAnchor.UpperLeft, 150, 14, 100, 54, true, 13);
            publish = Box(card, Off, 14, 14, 12, 50, false);
            fill = Ui.Panel(publish.transform, Color.white, Vector2.zero, Vector2.zero); var f = fill.rectTransform; f.anchorMin = Vector2.zero; f.anchorMax = Vector2.one; f.offsetMin = f.offsetMax = Vector2.zero;
            UiGradient.Add(fill, Hex(0x1C6FB0), Hex(0x8E3C80), Hex(0x155A92), Hex(0x74307F));
            publishText = Words(publish.transform, 24, Color.white, TextAnchor.MiddleCenter, 6, 6, 0, 50, false, 14); publishText.fontStyle = FontStyle.Bold;

            var field = Box(transform, Border, Gap, Gap, Gap, InputHigh, false); var inside = Box(field.transform, Hex(0x313131), 1, 1, 1, InputHigh - 2, false).transform;
            prompt = Words(inside, 17, Dim, TextAnchor.MiddleLeft, 14, 220, 0, InputHigh - 2, false, 12);
            hurry = Ui.Panel(inside, Hex(0x0E639C), Vector2.zero, new Vector2(206, InputHigh - 12)); var h = hurry.rectTransform; h.anchorMin = h.anchorMax = h.pivot = new Vector2(1, .5f); h.anchoredPosition = new Vector2(-5, 0);
            hurryText = Words(hurry.transform, 17, Color.white, TextAnchor.MiddleCenter, 4, 4, 0, InputHigh - 12, false, 11);
            prompt.text = Prompts[0]; nextGoose = Time.time + 20;
        }

        static string Pick(string[] from, long n) => from[(int)(n % from.Length)];
        static string Games(long n) => n == 1 ? "1 game" : VaporScreen.Short(n) + " games";

        void Add(bool you, string text, long id = -1) { messages.Add(new Message { You = you, Text = text, Cover = id }); if (messages.Count > Kept) messages.RemoveAt(0); if (back > 0) { back++; unread++; } Redraw(); }
        public void Say(string text) => Add(false, text);
        public void Clear() { messages.Clear(); back = unread = 0; drags = false; shown = told = -1; quiet = 0; nextReady = 0; Redraw(); }

        public int Announced { get; private set; }

        /// Tells about every finished game; when they come too fast to read, about all new ones together.
        public void Announce(VaporState s)
        {
            long made = s.Published + s.Drafts;
            if (told < 0 || told > made) told = s.Published;
            if (s.Drafts == 0) { told = made; return; }
            if (made <= told || Time.time < nextReady) return;
            long fresh = System.Math.Min(made - told, s.Drafts); told = made; Announced++; nextReady = Time.time + (s.GamesPerSecond > 1 ? 2.5f : .5f);
            string title = $"<color=#4EC9B0>{new VaporGame((uint)made).Title}</color>";
            Add(false, fresh == 1 ? $"{title} is ready. Can I publish it?" : $"{Games(fresh)} are ready. The newest is {title}. Can I publish them?", made);
        }

        /// You clicked Publish.
        public void Published(long made)
        {
            pressed = 1; if (Time.time < nextSay) return;
            nextSay = Time.time + .8f; talk++; Add(true, made > 1 ? $"Publish all {VaporScreen.Short(made)}. {Pick(Yes, talk + 3)}" : Pick(Yes, talk));
        }

        /// The agent did not ask.
        public void Approved(long made, long id)
        {
            quiet += made; if (Time.time < nextSay) return;
            nextSay = Time.time + 2.5f; talk++; Add(false, $"I published {Games(quiet)}. {Pick(Silent, talk)}", id); quiet = 0;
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
            nextPrompt = Time.time + 5; talk++; Add(true, prompt.text + "."); prompt.text = Pick(Prompts, talk);
        }

        int Oldest => Mathf.Max(0, messages.Count - Most);
        public int Back => back;
        public Vector2 ListCentre => list.TransformPoint(new Vector2(list.rect.center.x, (list.rect.yMin + Bottom + list.rect.yMax) / 2));
        public Vector2 NewestCentre => newest.rectTransform.TransformPoint(newest.rectTransform.rect.center);
        static bool Over(Graphic g, Vector2 p) => g.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(g.rectTransform, p);

        /// The mouse wheel, the bar on the right and the button for the newest messages. New messages do not move what you read.
        void Scroll(VaporInput input)
        {
            var p = input.Pointer; int before = back;
            if (input.Scroll != 0 && RectTransformUtility.RectangleContainsScreenPoint(list, p)) wheel = Mathf.Clamp(wheel + input.Scroll, -2, 2); else wheel = Mathf.MoveTowards(wheel, 0, Time.deltaTime * 2);
            // Whole messages, and not more than 25 of them per second
            if (Mathf.Abs(wheel) >= 1 && Time.time > nextStep) { int by = wheel > 0 ? 1 : -1; back += by; wheel -= by; nextStep = Time.time + .04f; }
            var t = track.rectTransform; float high = t.rect.height, size = Mathf.Max(36, high * Most / Mathf.Max(Most, messages.Count));
            if (input.Pressed && Over(track, p)) drags = true;
            if (!input.Held && !input.Pressed) drags = false;
            if (drags && RectTransformUtility.ScreenPointToLocalPointInRectangle(t, p, null, out var at)) back = Mathf.RoundToInt(Mathf.Clamp01((at.y - t.rect.yMin - size / 2) / Mathf.Max(1, high - size)) * Oldest);
            if (input.Pressed && Over(newest, p)) back = 0;
            back = Mathf.Clamp(back, 0, Oldest); if (back != before) Redraw();
            track.gameObject.SetActive(Oldest > 0); newest.gameObject.SetActive(back > 0);
            newestText.text = unread == 0 ? "Go to the newest message" : unread == 1 ? "1 new message" : $"{unread} new messages";
            newest.color = Over(newest, p) ? Hex(0x1177BB) : Hex(0x0E639C); thumb.color = drags ? Hex(0x9A9A9A) : Over(track, p) ? Hex(0x6E6E6E) : Hex(0x4F4F4F);
            float low = Oldest > 0 ? (high - size) * back / Oldest : 0; Stretch(thumb, 0, 0, low, size, false);
        }

        void Redraw()
        {
            back = Mathf.Clamp(back, 0, Oldest); if (back == 0) unread = 0;
            for (int i = 0; i < Most; i++)
            {
                var r = rows[i]; int at = messages.Count - 1 - back - i; float y = Bottom + i * RowHigh; bool there = at >= 0 && y + RowHigh < list.rect.height;
                r.Back.gameObject.SetActive(there); if (!there) continue;
                var m = messages[at]; bool pic = m.Cover >= 0;
                float space = m.You ? Mathf.Max(60, list.rect.width - 50 - m.Text.Length * 8) : Gap;
                Stretch(r.Back, space, m.You ? Gap : 60, y, RowHigh - 8, false); r.Back.color = m.You ? You : Card;
                r.Face.gameObject.SetActive(!m.You); r.Cover.gameObject.SetActive(pic); if (pic) r.Cover.Show((uint)m.Cover, true);
                r.Words.rectTransform.offsetMin = new Vector2(m.You ? 14 : pic ? 116 : 64, r.Words.rectTransform.offsetMin.y); r.Words.text = m.Text;
            }
        }

        public void Show(VaporState s, VaporInput input)
        {
            Scroll(input);
            long id = System.Math.Min(s.Published + 1, VaporState.LastId); bool ready = s.Drafts > 0, fast = s.GamesPerSecond > 6;
            // Late in the game only every fifth of a second can be read
            if (id != shown && (!fast || Time.time > nextGame))
            {
                nextGame = Time.time + .2f; shown = id; var g = new VaporGame((uint)id);
                title.text = g.Title; about.text = $"ID {id.ToString("N0", System.Globalization.CultureInfo.InvariantCulture)}   ·   {g.Tags}"; pitch.text = "\"" + Pick(Pitches, id * 5 + id / 12) + "\"";
            }
            cover.Show((uint)shown, true);
            Announce(s); Report(s);
            string model = VaporUpgradeDef.All[(int)VaporUpgrade.Model].Tiers[s.Level(VaporUpgrade.Model)];
            string lines = fast ? $"{VaporScreen.Short(s.LinesPerSecond)} lines per second" : $"line {VaporScreen.Short(System.Math.Floor(s.Data.Lines * 10) / 10)} of {VaporScreen.Short(s.LinesPerGame)}";
            state.text = s.Full ? "<color=#F48771>Every ID is used.</color>" : s.Data.Pause > 0 ? $"{model} is switching to the new trend..." : s.PlayersWait ? "<color=#FFD866>Players have nothing new to play. They will not wait longer.</color>" : ready ? $"<color=#89D185>{Games(s.Drafts)} waiting for you.</color>  {model} already writes the next one: {lines}" : $"{model} is making this game: {lines}";

            pressed = Mathf.MoveTowards(pressed, 0, Time.deltaTime * 8); hurried = Mathf.MoveTowards(hurried, 0, Time.deltaTime * 9);
            publish.transform.localScale = Vector3.one * (1 - .025f * pressed + (ready ? .006f * Mathf.Sin(Time.time * 6) : 0)); hurry.transform.localScale = Vector3.one * (1 - .06f * hurried);
            publish.color = s.Full ? Hex(0xC72E3F) : ready ? Green : Off;
            fill.rectTransform.anchorMax = new Vector2(s.Full || ready ? 0 : fast ? 1 : (float)s.Progress, 1);
            publishText.text = s.Full ? "PUBLISH ONE MORE GAME" : ready ? s.Drafts == 1 ? "PUBLISH" : $"PUBLISH {VaporScreen.Short(s.Drafts)} GAMES" : s.Level(VaporUpgrade.Approval) == 4 && fast ? "PUBLISHING WITHOUT YOU" : "making a game...";
            publishText.color = ready || s.Full ? Color.white : new Color(1, 1, 1, .75f);
            hurryText.text = $"Hurry up  <color=#BFE3FF>+{VaporScreen.Short(s.LinesPerClick)} {(s.LinesPerClick == 1 ? "line" : "lines")}</color>";
        }
    }
}
