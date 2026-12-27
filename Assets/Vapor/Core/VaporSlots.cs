using System;

namespace VaporStore.Core
{
    /// One prompt: what the three reels show. Prize is -1 for garbage: then there is no game either.
    public readonly struct VaporSpin
    {
        public readonly int Prize, A, B, C;
        public VaporSpin(int prize, int a, int b, int c) { Prize = prize; A = a; B = b; C = c; }
        public bool Near => Prize < 0 && A == B;
    }

    /// Generating a game is a slot machine. The prize is drawn first; the reels only show it.
    public static class VaporSlots
    {
        /// How many times the games of one prompt come out when it is good. It never pays tokens: those come only from the shop.
        public static readonly int[] Times = { 50, 20, 5, 3, 1 };
        static readonly int[] Shares = { 5, 30, 200, 600, 2665 };
        const int AllShares = 3500;
        public const int Of = 10000;
        /// Good prompts of 10,000, for every level of the model.
        static readonly int[] Goods = { 3500, 4300, 5000, 5700, 6400, 7100, 7800, 8400, 9000, 9500 };
        public static int Good(int level) => Goods[Math.Max(0, Math.Min(level, Goods.Length - 1))];
        /// How many of 10,000 prompts end like this, when so many are good. Prize -1 is garbage. A better model makes every prize more common.
        public static int Chance(int prize, int good)
        {
            if (prize < 0) return Of - good; int last = Shares.Length - 1; if (prize < last) return Shares[prize] * good / AllShares;
            int rest = good; for (int i = 0; i < last; i++) rest -= Chance(i, good); return rest;
        }
        /// What a prompt makes on average, as a part of its games.
        public static double Average(int good) { double sum = 0; for (int i = 0; i < Times.Length; i++) sum += (double)Times[i] * Chance(i, good) / Of; return sum; }
        /// Faces 0 to 4 are the prizes in the same order. These two never win.
        public const int Bug = 5, Bomb = 6, Faces = 7;
        const int NearOf100 = 35;

        static readonly string[] Results = { "A whole startup in one day", "A game without bugs", "Works on my machine", "It works. Nobody touch it", "It compiles", "Garbage that does not start" };
        public static string Result(int prize) => VaporWords.T(Results[prize < 0 ? Results.Length - 1 : prize]);

        /// Bought with tokens. They change nothing, and say so.
        static readonly string[] Titles = { "Somebody who types", "Prompt engineer", "Senior prompt engineer", "Prompt architect", "Context sommelier", "Chief vibe officer" };
        public static int MostTitle => Titles.Length - 1;
        public static string Title(int level) => VaporWords.T(Titles[Math.Min(level, MostTitle)]);

        static uint Next(ref uint luck) { unchecked { luck += 0x9E3779B9; return VaporGame.Mix(luck); } }

        public static VaporSpin Draw(ref uint luck, int good)
        {
            int roll = (int)(Next(ref luck) % Of);
            for (int i = 0; i < Times.Length; i++) { int chance = Chance(i, good); if (roll < chance) return new VaporSpin(i, i, i, i); roll -= chance; }
            // Almost: two of a kind and a bug. It looks close, but it was garbage before the reels moved.
            if (Next(ref luck) % 100 < NearOf100) { int two = (int)(Next(ref luck) % (uint)Times.Length); return new VaporSpin(-1, two, two, Bug); }
            int a = (int)(Next(ref luck) % Faces), b = (a + 1 + (int)(Next(ref luck) % (Faces - 1))) % Faces, c;
            do c = (int)(Next(ref luck) % Faces); while (c == a || c == b);
            return new VaporSpin(-1, a, b, c);
        }
    }
}
