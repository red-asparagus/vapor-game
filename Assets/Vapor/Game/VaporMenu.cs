using System;
using VaporStore.Core;
using UnityEngine;
using UnityEngine.UI;
using static VaporStore.Core.VaporWords;

namespace VaporStore
{
    /// The menus at the top. They get the mouse before anything else does.
    public sealed class VaporMenu : MonoBehaviour
    {
        sealed class Item { public Func<string> Name; public string Key; public Func<bool> Can; public Action Do; public bool Stay; public Image Back; public Text Left, Right; }
        sealed class Menu { public Image Head, List; public Item[] Items; }

        static readonly Color Bar = Hex(0x3C3C3C), Open = Hex(0x505050), Back = Hex(0x252526), Hover = Hex(0x094771), Line = Hex(0x454545), Bright = Hex(0xE4E4E4), Dim = Hex(0x858585);
        const float ItemHigh = 32, Wide = 330;
        Menu[] menus; int open = -1; float eraseUntil;
        Image page; Text pageText;
        static Color Hex(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);

        static string Heading(string text) => "<size=30><b>" + T(text) + "</b></size>\n\n";
        static string HowTo => Heading("How to get rich with games nobody asked for") +
            "<color=#89D185>1.</color>  " + T("Buy tokens and click <b>Generate</b>. A good prompt makes a game, a bad one makes nothing. No tokens, no money? <b>write code. lol</b> always works: it is free, but slow. Then click <b>Publish</b>.") + "\n\n" +
            "<color=#89D185>2.</color>  " + T("Published games are sold for dollars. Dollars buy tokens, tokens buy prompts. Choose how many <b>agents</b> go on a prompt: each costs 1 token, and each makes games when the prompt is good. Agents make coding faster, better models make good prompts more likely, magic words make wins bigger.") + "\n\n" +
            "<color=#89D185>3.</color>  " + T("Players wait 15 seconds for something new. Finished games that wait longer earn less.") + "\n\n" +
            "<color=#89D185>4.</color>  " + T("<b>Bugs</b> make every game cheaper: fix them. A <b>trend</b> pays up to 3 times more: follow it early. A <b>sale</b> helps when there are too few players.") + "\n\n" +
            "<color=#89D185>5.</color>  " + T("<b>Auto-approve</b> publishes without asking you.") + "\n\n" +
            "<color=#89D185>6.</color>  " + T("After 1,000,000 games you can rewrite everything and keep the experience.") + "\n\n" + T("The store is full at 4,294,967,295 games. Then publish one more.");
        static string Keys => Heading("Keys") + T("<b>Space</b>      publish; while nothing is ready, write code\n<b>G</b>              generate\n<b>F</b>              fix bugs\n<b>T</b>              follow the trend\n<b>S</b>              start a sale\n<b>1 to 9, 0, -</b>  install an upgrade\n<b>Esc</b>          close a menu or this page\n\n<b>Mouse wheel</b>     scroll the chat, zoom into All Games\n<b>Right button</b>    show all games again");
        static string About => Heading("Vapor") + T("An incremental game about making incremental games.\n\nMade by a person and an agent. The agent asked whether it could publish it.");

        public bool PageOpen => page.gameObject.activeSelf;
        public bool IsOpen => open >= 0 || page.gameObject.activeSelf;
        public Vector2 HeadCentre(int menu) => Middle(menus[menu].Head);
        public Vector2 ItemCentre(int menu, int item) => Middle(menus[menu].Items[item].Back);
        static Vector2 Middle(Graphic g) => g.rectTransform.TransformPoint(g.rectTransform.rect.center);
        static bool Over(Graphic g, Vector2 p) => g.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(g.rectTransform, p);

        static Image Box(Transform p, Color c, float x, float y, float wide, float high)
        {
            var i = Ui.Panel(p, c, Vector2.zero, new Vector2(wide, high)); var r = i.rectTransform; r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 1); r.anchoredPosition = new Vector2(x, y); return i;
        }
        static Text Words(Transform p, int size, TextAnchor align, float x, float y, float wide, float high)
        {
            var t = Ui.Place(Ui.Label(p, size, align), new Vector2(0, 1), new Vector2(x, y), new Vector2(wide, high)); t.fontStyle = FontStyle.Normal; t.color = Bright; return t;
        }

        static Item I(string name, string key, Action act, Func<bool> can = null) => new Item { Name = () => T(name), Key = key, Do = act, Can = can };
        static Item I(Func<string> name, string key, Action act, Func<bool> can = null, bool stay = false) => new Item { Name = name, Key = key, Do = act, Can = can, Stay = stay };

        public void Init(Vapor v, VaporScreen s, float high)
        {
            string[] names = { T("File"), T("View"), T("Agent"), T("Publish"), T("Help") };
            var all = new[]
            {
                new[]
                {
                    I("Save", "", () => { v.Save(); s.News(T("Saved. The games are safe. Nobody was worried.")); }),
                    I(() => Time.time < eraseUntil ? "<color=#F48771>" + T("Click again to erase everything") + "</color>" : T("New store..."), "", () => { if (Time.time < eraseUntil) { eraseUntil = 0; v.Erase(); Close(); } else eraseUntil = Time.time + 3; }, null, true),
#if !UNITY_WEBGL || UNITY_EDITOR // a game cannot close its own tab
                    I("Quit", "", v.Quit),
#endif
                },
                new[]
                {
                    I("Upgrades", "", () => s.Show(0)), I("Rewrite and perks", "", () => s.Show(1)), I("Just released", "", () => s.Show(2)), I("The odds", "", () => s.Show(3)),
                    I("Store front page", "", () => s.Store.Open(false), () => s.Store.ShowsAll), I("All games", "", s.Store.WholeStore, () => !s.Store.ShowsAll || s.Store.Zoomed),
                    I(() => UnityEngine.Screen.fullScreen ? T("Leave full screen") : T("Full screen"), "", v.FullScreen), I(() => v.Muted ? T("Sound on") : T("Sound off"), "", v.Mute),
                    I(() => Ukrainian ? "Language: English" : "Мова: українська", "", v.SwitchLanguage), // for those who cannot read the rest
                },
                new[]
                {
                    I("Generate", "G", () => v.Generate(true), () => v.State.CanPrompt), I("write code. lol", "Space", () => v.Write(true), () => v.State.CanWrite), I("Fix bugs", "F", () => v.Do(0), () => v.State.Data.Bugs > 0 && !v.State.Full),
                    I(() => v.State.HasTrends ? F("Follow trend: {0}", VaporGame.Noun(v.State.Data.TrendNoun) + " " + VaporGame.Genre(v.State.Data.TrendGenre)) : T("Follow trend"), "T", () => v.Do(1), () => v.State.CanFollow),
                    I("Hire an agent", "2", () => v.Install(VaporUpgrade.Agents), () => s.Shown((int)VaporUpgrade.Agents) && v.State.CanBuy(VaporUpgrade.Agents)),
                },
                new[]
                {
                    I(() => v.State.Full ? T("Publish one more game") : v.State.Drafts > 1 ? F("Publish {0} {1}", VaporScreen.Short(v.State.Drafts), Count(v.State.Drafts, "game", "games")) : T("Publish"), "Space", v.Publish, () => v.State.Full || v.State.Drafts > 0),
                    I("Start a sale", "S", () => v.Do(2), () => v.State.CanSell),
                },
                new[] { I("How to play", "", () => Page(HowTo)), I("Keys", "", () => Page(Keys)), I("About Vapor", "", () => Page(About)) },
            };
            page = Box(transform, Line, 0, 0, 762, 562); var pr = page.rectTransform; pr.anchorMin = pr.anchorMax = pr.pivot = new Vector2(.5f, .5f); pr.anchoredPosition = Vector2.zero; Box(page.transform, Back, 1, -1, 760, 560);
            pageText = Words(page.transform, 20, TextAnchor.UpperLeft, 36, -30, 690, 470); pageText.resizeTextForBestFit = true; pageText.resizeTextMinSize = 13; pageText.resizeTextMaxSize = 20;
            var close = Words(page.transform, 16, TextAnchor.LowerRight, 36, -500, 690, 40); close.color = Dim; close.text = T("Click to close"); page.gameObject.SetActive(false);

            menus = new Menu[names.Length]; float x = 52;
            for (int i = 0; i < names.Length; i++)
            {
                float wide = names[i].Length * 9 + 26; var m = menus[i] = new Menu { Head = Box(transform, Bar, x, 0, wide, high), Items = all[i] };
                Words(m.Head.transform, 16, TextAnchor.MiddleCenter, 0, 0, wide, high).text = names[i];
                m.List = Box(transform, Line, x, -high, Wide + 2, all[i].Length * ItemHigh + 14); Box(m.List.transform, Back, 1, -1, Wide, all[i].Length * ItemHigh + 12);
                for (int k = 0; k < all[i].Length; k++)
                {
                    var it = all[i][k]; it.Back = Box(m.List.transform, Back, 5, -7 - k * ItemHigh, Wide - 8, ItemHigh);
                    it.Left = Words(it.Back.transform, 16, TextAnchor.MiddleLeft, 16, 0, Wide - 60, ItemHigh); it.Right = Words(it.Back.transform, 14, TextAnchor.MiddleRight, 16, 0, Wide - 40, ItemHigh); it.Right.text = it.Key; it.Right.color = Dim;
                }
                m.List.gameObject.SetActive(false); x += wide;
            }
        }

        void Page(string text) { pageText.text = text; page.gameObject.SetActive(true); }
        void Close() => Switch(-1);
        void Switch(int to) { open = to; eraseUntil = 0; for (int i = 0; i < menus.Length; i++) menus[i].List.gameObject.SetActive(i == open); }

        /// Returns the input that is left for the game.
        public VaporInput Use(VaporInput input)
        {
            var p = input.Pointer; bool was = IsOpen;
            if (input.Escape) { page.gameObject.SetActive(false); Close(); return Quiet(input); }
            if (page.gameObject.activeSelf) { if (input.Pressed) page.gameObject.SetActive(false); return Quiet(input); }
            for (int i = 0; i < menus.Length; i++)
            {
                bool over = Over(menus[i].Head, p); menus[i].Head.color = i == open || over ? Open : Bar;
                if (over && input.Pressed) { Switch(open == i ? -1 : i); return Quiet(input); }
                if (over && open >= 0 && open != i) Switch(i);
            }
            if (open < 0) return input;
            Item chosen = null;
            foreach (var it in menus[open].Items)
            {
                bool can = it.Can == null || it.Can(), over = Over(it.Back, p); it.Left.text = it.Name(); it.Left.color = can ? Bright : Dim; it.Back.color = over && can ? Hover : Back;
                if (over && can && input.Pressed) chosen = it;
            }
            if (chosen != null) { if (!chosen.Stay) Close(); chosen.Do(); }
            else if (input.Pressed && !Over(menus[open].List, p)) Close();
            return was ? Quiet(input) : input;
        }

        static VaporInput Quiet(VaporInput i) { i.Pressed = i.Held = i.Space = i.Back = i.Fix = i.Follow = i.Sale = false; i.Scroll = 0; i.Number = 0; return i; }
    }
}
