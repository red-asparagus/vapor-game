using VaporStore.Core;
using UnityEngine;
using UnityEngine.UI;
using static VaporStore.Core.VaporWords;

namespace VaporStore
{
    /// The slot machine that makes the games. The reels stop one after the other when it is done.
    public sealed class VaporReels : MonoBehaviour
    {
        sealed class Reel { public RawImage[] Cells = new RawImage[4]; public int[] Strip = new int[40]; public float At, From, Time; public int To, Passed; public bool Stops, Stands = true; }

        public const float High = 130, Wide = 294;
        const float CellHigh = 88, CellWide = 88, StopSeconds = .4f;
        /// Pictures of the faces: unicorn, rocket, toaster, pill, terminal, a bug with wings, bomb.
        public static readonly int[] FaceIcons = { 65, 85, 48, 107, 105, 67, 125 };
        public static readonly Color[] PrizeColors = { Hex(0xFF8AC9), Hex(0xFFD866), Hex(0x4EC9B0), Hex(0x9CDCFE), Hex(0x89D185) };
        static readonly Color Line = Hex(0x454545), Red = Hex(0xF48771), Dim = Hex(0x9A9A9A), Violet = Hex(0x8E5BF0), Pink = Hex(0xD93A86);

        /// The worse the result, the happier the agent.
        static readonly string[] Praise =
        {
            "Great idea! Everything is on fire.", "Perfect! It does not start, so nobody can hack it.", "Excellent prompt. I deleted the folder to keep it clean.", "All tests pass! I removed the tests.",
            "Beautiful. The error message has colours now.", "I love this direction! It is down.", "Done! The game is empty, so it has no bugs.", "Wonderful! I fixed it. It was not broken before.", "You have a gift. The game does not.",
        };
        static readonly string[] Almost = { "So close! Only one bug left. It is the whole game.", "Two of three parts work! The third one is the game.", "Almost! One more prompt. I say this to everybody." };
        static readonly string[] Doubts = { "It works. I do not know why.", "Oh. It runs. I will look into it.", "Fine. I would not have done it like this.", "That was luck. I mean skill.", "Please do not ask me to do it again." };

        readonly Reel[] reels = new Reel[3];
        Vapor vapor; Image frame; Text result, comment; long shown; bool turning; float flash; int prize = -1;
        /// Losses in a row.
        public int Lost { get; private set; }
        public int Prize => turning ? -1 : prize;
        public float Flash => flash;

        static Color Hex(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
        public static string Tokens(double n) => VaporScreen.Short(n) + " " + Count(n, "token", "tokens");

        static T At<T>(T g, float x, float y, float wide, float high) where T : Graphic
        {
            var r = g.rectTransform; r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 1); r.anchoredPosition = new Vector2(x, y); r.sizeDelta = new Vector2(wide, high); return g;
        }

        public void Init(Vapor v, Texture icons, Text resultText, Text commentText)
        {
            vapor = v; result = resultText; comment = commentText;
            frame = Ui.Round(At(Ui.Panel(transform, Line, Vector2.zero, Vector2.zero), 0, 0, Wide, High));
            for (int i = 0; i < reels.Length; i++)
            {
                var w = At(Ui.Panel(frame.transform, Hex(0x17171B), Vector2.zero, Vector2.zero), 8 + i * (CellWide + 7), -8, CellWide, High - 16); w.gameObject.AddComponent<RectMask2D>();
                var r = reels[i] = new Reel();
                for (int k = 0; k < r.Strip.Length; k++) r.Strip[k] = (k * 3 + i * 2) % VaporSlots.Faces;
                for (int k = 0; k < r.Cells.Length; k++) r.Cells[k] = Ui.Icon(w.transform, icons, 0, new Vector2(.5f, .5f), Vector2.zero, 74);
            }
            // The line that counts
            for (int side = 0; side < 2; side++) At(Ui.Panel(frame.transform, Red, Vector2.zero, Vector2.zero), side * (Wide - 6), -High / 2 + 11, 6, 22);
            Clear();
        }

        /// A new store, or one that was just loaded.
        public void Clear()
        {
            var d = vapor.State.Data; shown = d.Reeling ? d.Spins - 1 : d.Spins; turning = false; Lost = 0; flash = 0; prize = -1;
            foreach (var r in reels) { r.At = Mathf.Round(r.At); r.Stands = true; Draw(r); }
            result.text = T("No game yet"); result.color = Color.white; comment.text = T("I have a very good feeling about this one.");
        }

        static int Wrap(int i, int n) => (i % n + n) % n;
        static void Draw(Reel r)
        {
            int first = Mathf.FloorToInt(r.At) - 1;
            for (int k = 0; k < r.Cells.Length; k++)
            {
                Ui.Picture(r.Cells[k], FaceIcons[r.Strip[Wrap(first + k, r.Strip.Length)]]); r.Cells[k].rectTransform.anchoredPosition = new Vector2(0, (first + k - r.At) * CellHigh);
            }
        }

        public void Show(VaporState s)
        {
            var d = s.Data;
            if (shown != d.Spins)
            {
                shown = d.Spins; turning = true; flash = 0; result.text = T("Thinking..."); result.color = Dim;
                foreach (var r in reels) { r.At %= r.Strip.Length; r.Passed = (int)r.At; r.Stops = r.Stands = false; }
            }
            if (turning) Turn(s);
            flash = Mathf.MoveTowards(flash, 0, Time.deltaTime * .8f); float beat = .5f + .5f * Mathf.Sin(Time.time * 22);
            frame.color = turning ? Color.Lerp(Violet, Pink, .5f + .5f * Mathf.Sin(Time.time * 6)) : prize < 0 ? Line : Color.Lerp(Line, PrizeColors[prize], flash > 0 ? .4f + .6f * beat : .5f);
        }

        void Turn(VaporState s)
        {
            var d = s.Data; bool all = true, loud = !s.Auto;
            for (int i = 0; i < reels.Length; i++)
            {
                var r = reels[i]; if (r.Stands) continue;
                if (!r.Stops && (!s.Reeling || s.SpinProgress > .34 + .18 * i))
                {
                    // The last one stands just before the spin is over: nobody sees the result earlier. Its last face comes from where nobody can see it yet
                    r.Stops = true; r.From = r.At; r.Time = 0; r.To = (int)r.At + 4; r.Strip[Wrap(r.To, r.Strip.Length)] = i == 0 ? d.FaceA : i == 1 ? d.FaceB : d.FaceC;
                }
                if (r.Stops) { r.Time += Time.deltaTime; float t = Mathf.Clamp01(r.Time / StopSeconds); r.At = Mathf.Lerp(r.From, r.To, 1 - Mathf.Pow(1 - t, 1.7f)); if (t >= 1) { r.At = r.To; r.Stands = true; if (loud) vapor.Sounds.Pop(i * .3f, false); } }
                else r.At += Time.deltaTime * (13 + i * 2);
                if ((int)r.At > r.Passed) { r.Passed = (int)r.At; if (loud && i == 2) vapor.Sounds.ReelTick((float)s.SpinProgress); }
                if (!r.Stands) all = false; Draw(r);
            }
            if (all) Land(s, loud);
        }

        static string Times(VaporState s) => s.SpinTimes > 0 ? $"  x{s.SpinTimes}  +{VaporScreen.Short(s.SpinGames)} {Count(s.SpinGames, "game", "games")}" : "";

        /// Why a win is as large as it is: agents, prize, bonus.
        static string Sum(VaporState s)
        {
            double team = s.Data.SpinBet, bonus = s.GamesPerAgent; string who = s.HasAgents ? VaporScreen.Short(team) + " " + Count(team, "agent", "agents") : T("You");
            string more = bonus > 1 ? $" × {VaporScreen.Short(bonus)} ({T(s.HasSkill ? "bonuses" : "Reuse")})" : "";
            return $"<color=#FFFFFF>{who} × {s.SpinTimes}{more} = {VaporScreen.Short(s.SpinGames)} {Count(s.SpinGames, "game", "games")}</color>\n";
        }

        void Land(VaporState s, bool loud)
        {
            var d = s.Data; turning = false; prize = d.Prize; bool won = prize >= 0; string name = VaporSlots.Result(prize); long n = d.Spins;
            Lost = won ? 0 : Lost + 1; flash = won ? 1 : 0;
            result.text = won ? $"{name}  x{s.SpinTimes}" : name; result.color = won ? PrizeColors[prize] : Red;
            var from = won ? Doubts : d.FaceA == d.FaceB ? Almost : Praise; comment.text = (won ? Sum(s) : "") + T(from[(int)(n % from.Length)]);
            if (!won) return;
            if (loud || prize <= 2) vapor.Screen.Log($"<color=#FFD866>{name}</color>{Times(s)}");
            if (prize <= 1) { vapor.Sounds.SectionDone(); vapor.Screen.News(F("{0}! {1} times more games from one prompt. It cannot happen twice. One more?", name, s.SpinTimes)); vapor.Save(); }
            else if (prize == 2) vapor.Sounds.BoardDone(); else if (loud) vapor.Sounds.Buy();
        }
    }
}
