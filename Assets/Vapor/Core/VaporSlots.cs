using System;

namespace VaporStore.Core
{
    /// One prompt: what the three reels show and what it pays. Prize is -1 for garbage.
    public readonly struct VaporSpin
    {
        public readonly int Prize, A, B, C; public readonly double Bet, Win;
        public VaporSpin(int prize, int a, int b, int c, double bet, double win) { Prize = prize; A = a; B = b; C = c; Bet = bet; Win = win; }
        public bool Near => Prize < 0 && A == B;
    }

    /// Generating a game is a slot machine. The prize is drawn first; the reels only show it.
    public static class VaporSlots
    {
        /// Of 10,000 prompts. Pays counts the bet too: x2 wins one bet. All together they return 110% to the player.
        public static readonly int[] Pays = { 100, 50, 10, 5, 2 }, Chances = { 5, 30, 200, 600, 2000 };
        public const int Of = 10000;
        /// Faces 0 to 4 are the prizes in the same order. These two never pay.
        public const int Bug = 5, Bomb = 6, Faces = 7;
        const int NearOf100 = 35;

        static readonly string[] Results = { "A whole startup in one day", "A game without bugs", "Works on my machine", "It works. Nobody touch it", "It compiles", "Garbage that does not start" };
        public static string Result(int prize) => VaporWords.T(Results[prize < 0 ? Results.Length - 1 : prize]);

        /// Bought with tokens. They change nothing, and say so.
        static readonly string[] Titles = { "Somebody who types", "Prompt engineer", "Senior prompt engineer", "Prompt architect", "Context sommelier", "Chief vibe officer" };
        public static int MostTitle => Titles.Length - 1;
        public static string Title(int level) => VaporWords.T(Titles[Math.Min(level, MostTitle)]);

        static uint Next(ref uint luck) { unchecked { luck += 0x9E3779B9; return VaporGame.Mix(luck); } }

        public static VaporSpin Draw(ref uint luck, double bet)
        {
            int roll = (int)(Next(ref luck) % Of);
            for (int i = 0; i < Pays.Length; i++) { if (roll < Chances[i]) return new VaporSpin(i, i, i, i, bet, bet * Pays[i]); roll -= Chances[i]; }
            // Almost: two of a kind and a bug. It looks close, but it was garbage before the reels moved.
            if (Next(ref luck) % 100 < NearOf100) { int two = (int)(Next(ref luck) % (uint)Pays.Length); return new VaporSpin(-1, two, two, Bug, bet, 0); }
            int a = (int)(Next(ref luck) % Faces), b = (a + 1 + (int)(Next(ref luck) % (Faces - 1))) % Faces, c;
            do c = (int)(Next(ref luck) % Faces); while (c == a || c == b);
            return new VaporSpin(-1, a, b, c, bet, 0);
        }
    }
}
