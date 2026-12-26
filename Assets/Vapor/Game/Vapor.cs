using System.Collections.Generic;
using VaporStore.Core;
using UnityEngine;
using UnityEngine.InputSystem;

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

        const string SaveKey = "vapor-save", MuteKey = "vapor-mute";
        bool keep = true;
        float nextSave = 5, nextCode, nextPop, nextBuy;
        VaporUpgrade buying; bool holdsCard, holdsHurry, spaceBefore;

        void Awake()
        {
            Application.runInBackground = true;
            QualitySettings.vSyncCount = 1;
            bool auto = new List<string>(System.Environment.GetCommandLineArgs()).Contains("-autoplay");
            keep = !auto; // a test never touches the player's store
            State = new VaporState(keep ? Load() : null);
            var cam = new GameObject("Camera") { tag = "MainCamera" }.AddComponent<Camera>();
            cam.gameObject.AddComponent<AudioListener>(); cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.118f, .118f, .118f); cam.cullingMask = 0;
            Sounds = gameObject.AddComponent<Sounds>();
            Screen = gameObject.AddComponent<VaporScreen>(); Screen.Init(this);
            SetMuted(keep && PlayerPrefs.GetInt(MuteKey, 0) == 1);
            Cursor.lockState = CursorLockMode.None;
            Screen.News(State.Full ? "Every ID is used. There is no room for another game." : State.Published > 0 ? "Welcome back. Nobody made any games while you were away. It was nice." : "Vapor is open. It is empty. Your agent is already making a game.");
            if (auto) gameObject.AddComponent<VaporAutoPlayer>().Init(this);
        }

        static VaporSave Load()
        {
            var s = PlayerPrefs.HasKey(SaveKey) ? JsonUtility.FromJson<VaporSave>(PlayerPrefs.GetString(SaveKey)) : null;
            return s != null && s.Levels != null && s.Levels.Length >= 6 ? s.Repair() : null;
        }

        public void Save() { if (!keep || State == null) return; PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(State.Data)); PlayerPrefs.Save(); }
        void OnDisable() => Save();

        public void Erase() { State = new VaporState(); Save(); Screen.Overflowed(); Screen.News("A new store. The old games are gone. Nobody noticed."); Sounds.Heavy(); }

        public void Rewrite(string language)
        {
            int gain = State.RewriteGain; if (!State.Rewrite()) return;
            Save(); Sounds.Heavy(); Sounds.SectionDone(); Screen.Overflowed(); Screen.News($"Everything is written in {language} now. It does the same, but you learned something. +{gain} experience.{(State.Data.Goose > 0 ? " The goose could not be rewritten." : "")}");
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
            if (State.Published > before) { Screen.Chatting.Approved(State.Published - before, State.Published); Celebrate(before); }
            Act();
            if (Time.time > nextSave) { nextSave = Time.time + 5; Save(); }
        }

        /// 0 fixes bugs, 1 follows the trend, 2 starts a sale.
        public void Do(int action)
        {
            if (action == 0) { if (State.Fix()) Sounds.Pick(); else Sounds.No(); }
            if (action == 1) { if (State.Follow()) { Sounds.Buy(); Screen.Log($"<color=#89D185>$</color> git checkout -b {Screen.TrendBranch}"); } else Sounds.No(); }
            if (action == 2) { if (State.StartSale()) { Sounds.BoardDone(); Screen.Log("<color=#89D185>$</color> npm run seasonal-sale  <color=#858585># what season? yes</color>"); } else Sounds.No(); }
        }

        public void Hurry() { State.Hurry(); Clicks++; Screen.Chatting.Hurried(); Sounds.ReelTick(Random.value * .5f); }

        public void Publish()
        {
            if (State.Full)
            {
                State.Overflow(); Save(); Sounds.Heavy(); Sounds.SectionDone(); Screen.Overflowed();
                Screen.News("4,294,967,296 does not fit into 32 bits. The store has 0 games again. Your agents remember everything and write 3 times faster. +12 experience." + (State.Data.Goose > 0 ? " The goose did not move." : ""));
                return;
            }
            Screen.Chatting.Announce(State);
            long before = State.Published, made = State.Publish(); if (made == 0) { Sounds.No(); return; }
            Publishes++; Sounds.Pick(); Screen.Chatting.Published(made); Celebrate(before);
        }

        /// New games are in the store.
        void Celebrate(long before)
        {
            Screen.Released(before, State.Published);
            if (Time.time > nextPop) { nextPop = Time.time + .12f; Sounds.Pop(Mathf.Repeat(State.Published * .381f, 1), State.GamesPerSecond > 3); }
            var news = VaporNews.Between(before, State.Published);
            if (news != null) { Screen.News(news); Sounds.BoardDone(); }
            if (State.Full) { Screen.News("4,294,967,295 games. Every ID is used. Nobody asked for one more. Publish one more."); Sounds.SectionDone(); Save(); }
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
            var full = UnityEngine.Screen.currentResolution;
            if (UnityEngine.Screen.fullScreen) UnityEngine.Screen.SetResolution(full.width * 3 / 4, full.height * 3 / 4, FullScreenMode.Windowed);
            else UnityEngine.Screen.SetResolution(full.width, full.height, FullScreenMode.FullScreenWindow);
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
            // A new press of Space empties a full store, holding it does not
            if (State.Full) { if (Input.Space && !spaceBefore) Publish(); spaceBefore = Input.Space; return; }
            spaceBefore = Input.Space;
            if (Input.Pressed && overHurry || (holdsHurry || Input.Space) && Time.time > nextCode)
            {
                nextCode = Time.time + .14f;
                if (Input.Space && State.Drafts > 0) Publish(); else Hurry();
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
