namespace VaporStore.Core
{
    /// Reused code: 2^28 designs, and every design is sold 16 times. Together these are exactly all 32-bit IDs.
    /// VaporMap.shader does the same sums to draw the covers.
    public readonly struct VaporDesign
    {
        public const uint Count = 1u << 28, Variations = 16;
        public const uint Nouns = 64, Genres = 64, Patterns = 8, Frames = 3;
        /// 98,304 designs look different. The rest of the number is not drawn: the store says these are original too.
        public const uint Same = 2731;

        /// Variation 0 to 7 are new colours, 8 to 15 are the same ones flipped.
        public readonly uint Number, Variation;
        public readonly int Noun, Genre, Pattern, Frame, Copy;

        public VaporDesign(uint id)
        {
            // 16 different games come out first, then the same 16 again in new colours, and so on
            Number = (id >> 8) * 16 + (id & 15); Variation = (id >> 4) & 15;
            uint s = Shuffle(Number);
            Noun = (int)(s % Nouns); s /= Nouns;
            Genre = (int)(s % Genres); s /= Genres;
            Pattern = (int)(s % Patterns); s /= Patterns;
            Frame = (int)(s % Frames); Copy = (int)(s / Frames);
        }

        /// Puts all designs into another order; no two of them get the same number.
        public static uint Shuffle(uint n)
        {
            unchecked
            {
                const uint mask = Count - 1;
                n = (n + 0x5BD1E99) & mask; n = (n * 0x9E3779B1) & mask; n ^= n >> 14; n = (n * 0x846CA68B) & mask; return n ^ (n >> 13);
            }
        }
    }
}
