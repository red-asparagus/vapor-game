using System;
using System.Globalization;

namespace VaporStore.Core
{
    /// The language of the game. The code says everything in English; VaporUkrainian.cs knows the same in Ukrainian.
    public static class VaporWords
    {
        /// Set once at the start: what is already on the screen does not change.
        public static bool Ukrainian;

        static readonly CultureInfo English = CultureInfo.InvariantCulture, Local = MakeLocal();
        static CultureInfo MakeLocal()
        {
            var c = (CultureInfo)CultureInfo.InvariantCulture.Clone(); c.NumberFormat.NumberGroupSeparator = "\u00A0"; c.NumberFormat.NumberDecimalSeparator = ","; return c;
        }
        /// 1,234.5 or 1 234,5
        public static CultureInfo Numbers => Ukrainian ? Local : English;

        public static string T(string english) => Ukrainian && VaporUkrainian.Words.TryGetValue(english, out var t) ? t : english;
        /// The same with values for {0}, {1} and so on.
        public static string F(string english, params object[] values) => string.Format(Numbers, T(english), values);

        /// The word that belongs to a number, as VaporScreen.Short writes it: 1 гра, 2 гри, 5 ігор, 1,5 гри.
        public static string Count(double n, string one, string many)
        {
            if (!Ukrainian || !VaporUkrainian.Words.TryGetValue(many, out var all)) return n == 1 ? one : many;
            var forms = all.Split('|'); if (n >= 100000) return forms[2]; // "100 тис. ігор"
            n = Math.Round(n, n < 10 ? 2 : n < 100 ? 1 : 0); if (n != Math.Floor(n)) return forms[forms.Length - 1];
            int last = (int)(n % 10), two = (int)(n % 100);
            return two >= 11 && two <= 14 ? forms[2] : last == 1 ? forms[0] : last >= 2 && last <= 4 ? forms[1] : forms[2];
        }
    }
}
