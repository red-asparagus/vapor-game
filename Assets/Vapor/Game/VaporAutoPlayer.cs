#if !UNITY_WEBGL || UNITY_EDITOR // it needs a command line and a folder
using System.Collections.Generic;
using System.IO;
using VaporStore.Core;
using UnityEngine;

namespace VaporStore
{
    /// Test player for `-autoplay`: fills the whole store in fast motion with the same inputs as a person, takes screenshots, reports and quits.
    [DefaultExecutionOrder(-100)]
    public sealed class VaporAutoPlayer : MonoBehaviour
    {
        Vapor vapor;
        string folder;
        int errors, buys, step, fixes, follows, sales, tour;
        int look; bool scrolled, scrollOk, storeOk, chatOk, olderOk; long early; bool perkOk, listOk, pageOk, slotsOk;
        float started = -1, wait, fullAt = -1;
        long mile = 1;
        bool overflowed, zoomOk;
        readonly List<string> report = new List<string>();
        readonly HashSet<string> shots = new HashSet<string>();

        public void Init(Vapor v)
        {
            vapor = v; v.ReadDevices = false;
            var a = System.Environment.GetCommandLineArgs(); int i = System.Array.IndexOf(a, "-out");
            folder = i >= 0 ? a[i + 1] : Application.persistentDataPath;
            Application.logMessageReceived += (m, st, t) => { if (t == LogType.Error || t == LogType.Exception) errors++; };
        }

        void Shot(string n) { if (shots.Add(n)) ScreenCapture.CaptureScreenshot(Path.Combine(folder, "vapor-" + n + ".png")); }

        void Finish()
        {
            var d = vapor.State.Data; bool ok = overflowed && zoomOk && storeOk && chatOk && olderOk && scrollOk && pageOk && vapor.Publishes > 20 && perkOk && listOk && slotsOk && teamOk && fixes > 0 && follows > 0 && sales > 0 && errors == 0;
            report.Insert(0, $"finished={ok} errors={errors} zoom={zoomOk} store={storeOk} chat={chatOk} one={olderOk} scroll={scrollOk} announced={vapor.Screen.Chatting.Announced} gameMinutes={d.Seconds / 60:F1} realSeconds={Time.time - started:F0} buys={buys} fixes={fixes} trends={follows} sales={sales} publishes={vapor.Publishes} help={pageOk} perk={perkOk} list={listOk} slots={slotsOk} team={teamOk} spins={d.Spins} clicks={vapor.Clicks} overflows={d.Overflows}");
            File.WriteAllLines(Path.Combine(folder, "vapor.txt"), report);
            Application.Quit(ok ? 0 : 1); enabled = false;
        }

        void Update()
        {
            var s = vapor.State; vapor.Input = default;
            if (Time.realtimeSinceStartup < 8) return; // the logo has to fade first
            if (started < 0) started = Time.time;
            if (s.Published != lastCount) { lastCount = s.Published; moved = Time.time; }
            if (Time.time - started > 240 || !s.Full && !overflowed && Time.time - moved > 40) { Shot("stuck"); report.Add($"too slow: drafts {s.Drafts} tour {tour} look {look} pointer {vapor.Input.Pointer} {JsonUtility.ToJson(s.Data)}"); Finish(); return; }
            bool press = Time.frameCount % 2 == 0;
            if (overflowed) { if (Time.time > fullAt + .4f) Shot("9-overflow"); if (Time.time > fullAt + 1) Learn(press); return; }
            if (s.Full)
            {
                if (fullAt < 0) fullAt = Time.time;
                if (Time.time < fullAt + 1.5f) return;
                Shot("8-full");
                if (Time.time < fullAt + 2) return;
                vapor.Input.Pointer = vapor.Screen.Chatting.PublishCentre; vapor.Input.Pressed = press;
                if (press) { overflowed = true; fullAt = Time.time; }
                return;
            }
            // Without money and tokens, games that wait have to be sold first
            if (s.Stopped && tour != 1) { var c = vapor.Screen.Chatting; Click(s.CanBuyPack || s.CanTry ? c.TradeCentre(0) : c.PublishCentre, press); return; }
            if (s.Data.Prize >= 0 && !s.Reeling && s.Data.Spins > 0 && s.Data.SpinRest < .6 && s.Data.SpinRest > 0) Shot(s.HasAgents ? s.GamesPerAgent > 1 ? "4-reuse" : "4-agents" : "1-win");
            // Every good prompt of the slow first minute gets its own message, also when it makes many games
            if (s.Published >= 3 && s.Drafts == 0 && !olderOk && early == 0) chatOk = vapor.Screen.Chatting.Announced == vapor.Publishes;
            // Lets two games wait, publishes only the newer one, and looks for it among all games
            if (s.Published >= 3 && !olderOk)
            {
                vapor.Speed = 1; var c = vapor.Screen.Chatting; var g = vapor.Screen.Store; float t = Time.time - wait;
                if (early == 0)
                {
                    if (s.Drafts < 2) { Click(Work(s), press); wait = Time.time; return; }
                    if (t > .4f) Shot("2-waiting"); if (t < .8f) return;
                    var at = c.CardCentre(out long id); Click(at, press); if (press) { early = id; wait = Time.time; } return;
                }
                if (t < .5f) return;
                if (t < 2) { if (t > 1.2f) Shot("2-one"); return; }
                if (t < 3.5f) { Click(g.AllCentre, press && !g.ShowsAll); if (t > 3) Shot("2-map"); return; }
                Click(g.StoreCentre, press && g.ShowsAll); if (t < 3.8f) return;
                olderOk = s.Has(early) && !s.Has(early - 1) && s.Unbroken < early - 1; if (!olderOk) { report.Add("one game: wrong"); Finish(); } wait = 0; return;
            }
            // Puts five agents on a prompt, then everybody, and lets them spin
            if (s.Agents >= 5 && !teamOk)
            {
                vapor.Speed = 1; var c = vapor.Screen.Chatting;
                if (s.Data.Team != 5) { Click(c.TeamCentre(1), press); teamSpins = s.Data.Spins; return; }
                if (s.Data.Spins == teamSpins) { if (s.Purse < 5) Click(s.CanBuyPack || s.CanTry ? c.TradeCentre(0) : s.Drafts > 0 ? c.PublishCentre : c.HurryCentre, press); else Click(c.LeverCentre, press); return; }
                Shot("4-team"); teamOk = s.Data.SpinBet == 5 && s.Data.Tokens >= 5; if (!teamOk) { report.Add($"team: bet {s.Data.SpinBet}"); Finish(); } return;
            }
            if (teamOk && s.HasAgents && s.Data.Team != 0) { Click(vapor.Screen.Chatting.TeamCentre(VaporState.Teams), press); return; }
            if (teamOk && s.HasAgents && !s.Data.AutoSpin) { Click(vapor.Screen.Chatting.TeamCentre(VaporState.Teams + 1), press); return; }
            if (s.Published > 300 && look < 5) { Front(press); return; }
            if (s.Published >= mile) { report.Add($"{s.Data.Seconds / 60,6:F1} min  {s.Published,13:N0} games  levels {string.Join(",", s.Data.Levels)}"); if (mile >= 10) Shot("at-" + mile); mile *= 10; }
            if (s.Published > 3000000 && step < 100) { Look(); return; }
            if (step == 100 && tour < 3) { Tour(press); return; }
            vapor.Speed = s.Level(VaporUpgrade.Agents) == 0 ? 1 : s.Published < 100 ? 20 : 90;
            var next = VaporPlan.Next(s);
            int act = s.Data.Bugs >= 15 ? 0 : s.CanFollow && s.Hype > 1.5 ? 1 : s.CanSell && s.GamesPerSecond > s.GamesPlayedPerSecond * 3 ? 2 : -1;
            if (s.Drafts > 0 && Time.frameCount % 6 < 2) { vapor.Input.Pointer = vapor.Screen.Chatting.PublishCentre; vapor.Input.Pressed = press; }
            else if (act >= 0 && Time.frameCount % 4 < 2)
            {
                vapor.Input.Pointer = vapor.Screen.ActionCentre(act); vapor.Input.Pressed = press;
                if (press) { if (act == 0) fixes++; else if (act == 1) follows++; else sales++; }
            }
            else if (s.CanBuy(next) && vapor.Screen.Shown((int)next)) { vapor.Input.Pointer = vapor.Screen.Centre(next); vapor.Input.Pressed = press; if (press) buys++; }
            else { vapor.Input.Pointer = Work(s); vapor.Input.Held = true; vapor.Input.Pressed = press && !s.Auto; }
        }

        /// Clicks through the front page: a list, a game in it, its place among all games, and back.
        void Front(bool press)
        {
            var g = vapor.Screen.Store; vapor.Speed = 0;
            if (look == 0) { wait = Time.time; look = -1; }
            if (look == -1)
            {
                // Reads old messages, then goes back to the newest one
                var c = vapor.Screen.Chatting; float since = Time.time - wait;
                if (since < .3f) { vapor.Input.Pointer = c.ListCentre; vapor.Input.Scroll = 1; return; }
                if (since < .7f) { scrolled = c.Back > 60; Shot("3-chat"); return; }
                Click(c.NewestCentre, press && c.Back > 0); if (since < 1) return;
                scrollOk = scrolled && c.Back == 0; wait = Time.time; look = 1; return;
            }
            float t = Time.time - wait;
            if (look == 1) { if (t > 1.5f) Shot("3-front"); if (t < 1.8f) return; Click(g.TabCentre(1), press); if (g.List == 1) { look = 2; wait = Time.time; } }
            else if (look == 2) { Click(g.RowCentre(2), press && t > .3f && t < .4f); if (t > .6f) Shot("3-tip"); if (t > .9f) { look = 3; } }
            else if (look == 3) { Click(g.FeaturedCentre, press); if (g.ShowsAll) { look = 4; wait = Time.time; } }
            else { if (t > .3f) Shot("3-found"); if (t < .6f) return; bool near = g.Zoomed && g.MapSide < 6; Click(g.StoreCentre, press); if (!g.ShowsAll) { storeOk = wasNear; look = 5; } else wasNear = near; }
        }
        bool wasNear;

        /// Uses the menus: opens the help, the list of new games, and goes back to the upgrades.
        void Tour(bool press)
        {
            var m = vapor.Screen.Menu; vapor.Speed = 1; float t = Time.time - wait;
            if (tour == 0) { tour = 1; wait = Time.time; return; }
            if (t < .3f) Click(m.HeadCentre(4), press && !m.IsOpen);
            else if (t < .6f) Click(m.ItemCentre(4, 0), press && !m.PageOpen);
            else if (t < 1) { pageOk |= m.PageOpen; Shot("7-help"); }
            else if (t < 1.3f) Click(vapor.Screen.Store.MapPoint(.9f, .9f), press && m.PageOpen);
            else if (t < 1.6f) Click(m.HeadCentre(1), press && !m.IsOpen);
            else if (t < 2) { Click(m.ItemCentre(1, 2), false); Shot("7-menu"); }
            else if (t < 2.3f) Click(m.ItemCentre(1, 2), press && m.IsOpen);
            else if (t < 3.5f) { if (t > 3) { listOk = vapor.Screen.View == 2; Shot("7-list"); } }
            else Slots(press, t);
        }

        /// Sees a jackpot, runs out of tokens without the top-up, and is saved by it.
        void Slots(bool press, float t)
        {
            var s = vapor.State; var c = vapor.Screen.Chatting;
            if (t < 3.8f) { Click(vapor.Screen.ViewCentre(3), press && vapor.Screen.View != 3); return; }
            if (!lucky) { if (!s.Reeling) return; lucky = true; spins = s.Data.Spins; gamesBefore = s.Published + s.Drafts; Jackpot(s.Data); }
            if (s.Data.Spins == spins + 1 && s.Reeling) Shot("7-spinning");
            if (s.Data.Spins == spins + 1 && s.Data.Prize == 0 && !s.Reeling) { won |= s.Published + s.Drafts - gamesBefore > s.Data.SpinBet * s.GamesPerAgent * 40; if (s.Data.SpinRest < .15) Shot("7-jackpot"); }
            if (t < 9.5f) return;
            // The purse is emptied: only then does the shop have something to do
            if (!off) { Click(c.TradeCentre(1), press); off = !s.Data.TopUp; return; }
            if (t < 12.5f) { if (!s.Reeling) s.Data.Purse = 0; stopped |= s.Stopped;
                // Without tokens the player still makes games by hand
                if (s.Stopped) { if (handFrom < 0) handFrom = s.Published + s.Drafts; byHand |= s.Published + s.Drafts > handFrom; Click(c.HurryCentre, press); }
                if (t > 12) Shot("7-stopped"); return; }
            if (!s.Data.TopUp) { Click(c.TradeCentre(1), press); return; }
            if (t < 16) return;
            Shot("7-slots"); report.Add($"slots: won={won} byHand={byHand} off={off} stopped={stopped} purse={s.Purse} stoppedNow={s.Stopped}"); slotsOk = won && byHand && stopped && s.Purse > 0 && !s.Stopped; Click(vapor.Screen.ViewCentre(0), press); if (press) tour = 3;
        }
        long spins, gamesBefore, handFrom = -1; bool won, byHand, off, stopped;

        bool lucky, jackpot, teamOk; long teamSpins, lastCount = -1; float moved;
        /// The first prompt of the test wins everything, so that somebody sees it.
        void Jackpot(VaporSave d)
        {
            for (uint i = 1; i < 1000000 && !jackpot; i++) { uint luck = i; if (VaporSlots.Draw(ref luck, vapor.State.Good).Prize == 0) { d.Luck = i; jackpot = true; } }
        }

        /// The button that makes the next game: code after a bad prompt and together with agents, otherwise the lever.
        Vector2 Work(VaporState s) => s.Broken || s.Auto ? vapor.Screen.Chatting.HurryCentre : vapor.Screen.Chatting.LeverCentre;
        void Click(Vector2 at, bool press) { vapor.Input.Pointer = at; vapor.Input.Pressed = press; }

        /// Spends the experience of a full store.
        void Learn(bool press)
        {
            if (Time.time < fullAt + 1.5f) { vapor.Input.Pointer = vapor.Screen.ViewCentre(1); vapor.Input.Pressed = press && vapor.Screen.View != 1; return; }
            if (Time.time < fullAt + 2) { vapor.Input.Pointer = vapor.Screen.PerkCentre(0); vapor.Input.Pressed = press && vapor.State.Perk(VaporPerk.Practice) < 2; return; }
            Shot("10-rewrite"); if (Time.time < fullAt + 2.5f) return;
            perkOk = vapor.State.Perk(VaporPerk.Practice) == 2; Finish();
        }

        /// Zooms to a few covers, reads one, and goes back.
        void Look()
        {
            vapor.Speed = 0; if (!vapor.Screen.Store.ShowsAll) { Click(vapor.Screen.Store.AllCentre, Time.frameCount % 2 == 0); return; }
            vapor.Input.Pointer = vapor.Screen.Store.MapPoint(.4f, .3f);
            if (step == 0) wait = Time.time + .5f;
            if (step < 50) { if (step == 0 || Time.time > wait) { vapor.Input.Scroll = step == 0 ? 0 : 1; step++; } if (step == 8) Shot("5-half-zoom"); if (step == 50) wait = Time.time + .4f; return; }
            if (Time.time > wait) { Shot("6-zoom"); zoomOk = vapor.Screen.Store.MapSide < 6; }
            if (Time.time < wait + .4f) return;
            vapor.Input.Back = true; step = 100;
        }
    }
}
#endif
