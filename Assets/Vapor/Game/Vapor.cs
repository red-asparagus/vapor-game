using System.Collections.Generic;
using VaporStore.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using static VaporStore.Core.VaporWords;

namespace VaporStore
{
    public struct VaporInput { public Vector2 Pointer; public bool Pressed, Held, Space, Back, Fix, Follow, Sale, Escape; public float Scroll; public int Number; }

    /// Starts the Vapor scene: a game about making games about making games.
    public sealed class Vapor : MonoBehaviour
    {
        public Material Map;

        public VaporState State { get; private set; }
        public VaporScreen Screen { get; private set; }
        public Sounds Sounds { get; private set; }
        public VaporInput Input;
        public bool ReadDevices = true;
        public float Speed = 1; // only tests change it
        public int Clicks { get; private set; }
        public int Publishes { get; private set; }

        const string SaveKey = "vapor-save-tokens", // TEST BRANCH: a new store of its own. Before a merge, use "vapor-save" again; old stores open too
             MuteKey = "vapor-mute", LanguageKey = "vapor-language";
        bool keep = true;
        float nextSave = 5, nextCode, nextPop, nextBuy;
        VaporUpgrade buying; bool holdsCard, holdsHurry, spaceBefore;

        void Awake()
        {
            Application.runInBackground = true;
            QualitySettings.vSyncCount = 1;
#if UNITY_WEBGL && !UNITY_EDITOR
            const bool auto = false;
#else
            bool auto = new List<string>(System.Environment.GetCommandLineArgs()).Contains("-autoplay");
#endif
            keep = !auto; // a test never touches the player's store
            Ukrainian = keep ? PlayerPrefs.GetString(LanguageKey, "en") == "uk" : string.Join(" ", System.Environment.GetCommandLineArgs()).Contains("-lang uk");
            State = new VaporState(keep ? Load() : null);
            var cam = new GameObject("Camera") { tag = "MainCamera" }.AddComponent<Camera>();
            cam.gameObject.AddComponent<AudioListener>(); cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.118f, .118f, .118f); cam.cullingMask = 0;
            Sounds = gameObject.AddComponent<Sounds>();
            Screen = gameObject.AddComponent<VaporScreen>(); Screen.Init(this);
            SetMuted(keep && PlayerPrefs.GetInt(MuteKey, 0) == 1);
            Cursor.lockState = CursorLockMode.None;
            Screen.News(State.Full ? T("Every ID is used. There is no room for another game.") : State.Published > 0 ? T("Welcome back. Nobody made any games while you were away. It was nice.") : T("Vapor is open. It is empty. You have $10 and no tokens. The token shop would love to help."));
#if !UNITY_WEBGL || UNITY_EDITOR
            if (auto) gameObject.AddComponent<VaporAutoPlayer>().Init(this);
#endif
        }

        static VaporSave Load()
        {
            var s = PlayerPrefs.HasKey(SaveKey) ? JsonUtility.FromJson<VaporSave>(PlayerPrefs.GetString(SaveKey)) : null;
            return s != null && s.Levels != null && s.Levels.Length >= 6 ? s.Repair() : null;
        }

        public void Save() { if (!keep || State == null) return; PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(State.Data)); PlayerPrefs.Save(); }
        void OnDisable() => Save();
#if UNITY_WEBGL && !UNITY_EDITOR
        /// A tab closes without warning; leaving it is the last chance to save.
        void OnApplicationFocus(bool on) { if (!on) Save(); }

        /// Browsers stop drawing a hidden tab. On the desktop the agents work on in the background, so here they catch up.
        void CatchUp()
        {
            double missed = System.Math.Min(Time.unscaledDeltaTime - Time.deltaTime, 24 * 3600); if (missed < 1 || Time.frameCount < 10) return; // loading is not absence
            for (double step = System.Math.Max(.25, missed / 20000); missed > 0; missed -= step) State.Tick(System.Math.Min(step, missed));
        }
#endif

        public void Erase() { State = new VaporState(); Save(); Screen.Overflowed(); Screen.News(T("A new store. The old games are gone. Nobody noticed.")); Sounds.Heavy(); }

        public void Rewrite(string language)
        {
            int gain = State.RewriteGain; if (!State.Rewrite()) return;
            Save(); Sounds.Heavy(); Sounds.SectionDone(); Screen.Overflowed(); Screen.News(F("Everything is written in {0} now. It does the same, but you learned something. +{1} experience.", language, gain) + (State.Data.Goose > 0 ? " " + T("The goose could not be rewritten.") : ""));
        }

        public bool BuyPerk(VaporPerk p) { bool ok = State.BuyPerk(p); if (ok) { Sounds.Buy(); Save(); } else Sounds.No(); return ok; }

        void Read()
        {
            Input = default; var m = Mouse.current; var k = Keyboard.current;
            if (m != null)
            {
                Input.Pointer = m.position.ReadValue(); Input.Pressed = m.leftButton.wasPressedThisFrame; Input.Held = m.leftButton.isPressed;
                Input.Back = m.rightButton.wasPressedThisFrame; Input.Scroll = Mathf.Clamp(m.scroll.ReadValue().y, -1, 1);
            }
            if (k == null) return;
            Input.Space = k.spaceKey.isPressed; Input.Escape = k.escapeKey.wasPressedThisFrame; Input.Fix = k.fKey.wasPressedThisFrame; Input.Follow = k.tKey.wasPressedThisFrame; Input.Sale = k.sKey.wasPressedThisFrame;
            for (int i = 0; i < 9; i++) if (k[Key.Digit1 + i].wasPressedThisFrame) Input.Number = i + 1;
        }

        void Update()
        {
            if (ReadDevices) Read();
            Input = Screen.Menu.Use(Input);
            long before = State.Published;
            State.Tick(Time.deltaTime * Speed);
#if UNITY_WEBGL && !UNITY_EDITOR
            CatchUp();
#endif
            if (State.Published > before) { Screen.Chatting.Approved(State.Published - before, State.Published, State.LinesPerGame); Celebrate(before); }
            Act();
            if (Time.time > nextSave) { nextSave = Time.time + 5; Save(); }
        }

        /// 0 fixes bugs, 1 follows the trend, 2 starts a sale.
        public void Do(int action)
        {
            if (action == 0) { if (State.Fix()) Sounds.Pick(); else Sounds.No(); }
            if (action == 1) { if (State.Follow()) { Sounds.Buy(); Screen.Log($"<color=#89D185>$</color> git checkout -b {Screen.TrendBranch}"); } else Sounds.No(); }
            if (action == 2) { if (State.StartSale()) { Sounds.BoardDone(); Screen.Log("<color=#89D185>$</color> npm run seasonal-sale  <color=#858585># " + T("what season? yes") + "</color>"); } else Sounds.No(); }
        }

        /// Pulls the lever, or makes the agent write faster while the reels turn.
        public void Generate(bool pressed)
        {
            if (State.Reeling || State.Auto && !State.Stopped) { State.Hurry(); Clicks++; Sounds.ReelTick(Random.value * .5f); return; }
            if (!pressed && State.Data.SpinRest > 0) return; // whoever holds the button wants to see the result
            if (State.StartSpin()) { Clicks++; Sounds.Pick(); Screen.Chatting.Hurried(); } else if (pressed) Sounds.No();
        }

        /// 0 buys tokens or takes the free trial, 1 lets the shop decide.
        public void Trade(int i)
        {
            if (i == 0) { if (State.Try()) { Sounds.Buy(); Screen.Chatting.Say(F("Your free trial number {0} has started. No other trial was this free.", State.Data.Trials)); } else if (State.BuyPack()) Sounds.Buy(); else Sounds.No(); }
            if (i == 1) { if (State.HasTopUp) { State.Data.TopUp = !State.Data.TopUp; Sounds.Pick(); } else Sounds.No(); }
        }

        public void Publish()
        {
            if (State.Full)
            {
                State.Overflow(); Save(); Sounds.Heavy(); Sounds.SectionDone(); Screen.Overflowed();
                Screen.News(T("4,294,967,296 does not fit into 32 bits. The store has 0 games again. Your agents remember everything and write 3 times faster. +12 experience.") + (State.Data.Goose > 0 ? " " + T("The goose did not move.") : ""));
                return;
            }
            Screen.Chatting.Announce(State);
            long before = State.Published, made = State.Publish(); if (made == 0) { Sounds.No(); return; }
            Publishes++; Sounds.Pick(); Screen.Chatting.Published(made); Celebrate(before);
        }

        /// Only the game on this card.
        void PublishOne(long id)
        {
            long before = State.Published; if (!State.Publish(id)) { Sounds.No(); return; }
            Publishes++; Sounds.Pick(); Screen.Chatting.Published(1, id); Celebrate(before, id);
        }

        /// New games are in the store: one, or all up to the newest.
        void Celebrate(long before, long one = 0)
        {
            if (one > 0) Screen.Released(one - 1, one); else Screen.Released(before, State.Published);
            if (Time.time > nextPop) { nextPop = Time.time + .12f; Sounds.Pop(Mathf.Repeat(State.Published * .381f, 1), State.GamesPerSecond > 3); }
            if (before < VaporState.TopUpFrom && State.Published >= VaporState.TopUpFrom && State.ToppedUp) Screen.Chatting.Say(T("I turned on automatic top-up for tokens. You did not ask. You are welcome."));
            var news = VaporNews.Between(before, State.Published);
            if (news != null) { Screen.News(news); Sounds.BoardDone(); }
            if (State.Full) { Screen.News(T("4,294,967,295 games. Every ID is used. Nobody asked for one more. Publish one more.")); Sounds.SectionDone(); Save(); }
        }

        public void Install(VaporUpgrade u) { buying = u; if (Buy()) Sounds.Buy(); else Sounds.No(); }

        public void Quit()
        {
            Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        public void FullScreen()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            UnityEngine.Screen.fullScreen = !UnityEngine.Screen.fullScreen; // the page decides about the size
#else
            var full = UnityEngine.Screen.currentResolution;
            if (UnityEngine.Screen.fullScreen) UnityEngine.Screen.SetResolution(full.width * 3 / 4, full.height * 3 / 4, FullScreenMode.Windowed);
            else UnityEngine.Screen.SetResolution(full.width, full.height, FullScreenMode.FullScreenWindow);
#endif
        }

        /// The scene starts again, so that every word on the screen is written in the other language. The store stays.
        public void SwitchLanguage()
        {
            if (!keep) return;
            Save(); PlayerPrefs.SetString(LanguageKey, Ukrainian ? "en" : "uk"); PlayerPrefs.Save(); SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public bool Muted { get; private set; }
        public void Mute() => SetMuted(!Muted);
        void SetMuted(bool on) { Muted = on; AudioListener.volume = on ? 0 : 1; if (keep) PlayerPrefs.SetInt(MuteKey, on ? 1 : 0); }

        void Act()
        {
            var p = Input.Pointer; bool overHurry = Screen.Chatting.OverHurry(p);
            if (Input.Pressed) { holdsHurry = overHurry; holdsCard = false; }
            if (!Input.Held) holdsHurry = holdsCard = false;
            if (Input.Pressed && Screen.Chatting.OverPublish(p)) { Publish(); return; }
            long game = Input.Pressed ? Screen.Chatting.GameAt(p) : -1; if (game >= 0) { PublishOne(game); return; }
            // A new press of Space empties a full store, holding it does not
            if (State.Full) { if (Input.Space && !spaceBefore) Publish(); spaceBefore = Input.Space; return; }
            bool spaceHeld = spaceBefore; spaceBefore = Input.Space;
            int trade = Input.Pressed ? Screen.Chatting.TradeAt(p) : -1; if (trade >= 0) Trade(trade);
            if (Input.Pressed && overHurry || (holdsHurry || Input.Space) && Time.time > nextCode)
            {
                nextCode = Time.time + .14f;
                if (Input.Space && State.Drafts > 0) Publish(); else Generate(Input.Pressed || Input.Space && !spaceHeld);
            }
            int action = Input.Fix ? 0 : Input.Follow ? 1 : Input.Sale ? 2 : Input.Pressed ? Screen.ActionAt(p) : -1;
            if (action >= 0) Do(action);
            int card = Input.Number > 0 ? Input.Number - 1 : Input.Pressed ? Screen.CardAt(p) : -1;
            if (card >= 0 && Screen.Shown(card)) { holdsCard = Input.Number == 0; nextBuy = Time.time + .4f; Install((VaporUpgrade)card); }
            else if (holdsCard && buying == VaporUpgrade.Agents && Time.time > nextBuy) { nextBuy = Time.time + .1f; if (Buy()) Sounds.Pick(); }
        }

        bool Buy() { bool ok = State.TryBuy(buying); if (ok) Screen.Bought(buying); return ok; }
    }
}
