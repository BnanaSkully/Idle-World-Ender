using System;

namespace WorldEnder
{
    /// <summary>
    /// Formats big numbers the way idle games do: 999, 1.2K, 3.4M, 5.6B, 7.8T, then aa, ab ... zz.
    /// </summary>
    public static class BigNumberFormatter
    {
        static readonly string[] NamedSuffixes = { "", "K", "M", "B", "T" };

        public static string Format(double value)
        {
            if (double.IsNaN(value) || double.IsInfinity(value)) return "∞";
            if (value < 0) return "-" + Format(-value);
            if (value < 1000) return Math.Floor(value).ToString("0", System.Globalization.CultureInfo.InvariantCulture);

            int group = (int)Math.Floor(Math.Log10(value) / 3); // 1 = thousands, 2 = millions ...
            double scaled = value / Math.Pow(1000, group);
            if (scaled >= 999.995) { scaled /= 1000; group++; } // avoid "1000K" from rounding

            string number = scaled < 10 ? scaled.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) : scaled < 100 ? scaled.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) : scaled.ToString("0", System.Globalization.CultureInfo.InvariantCulture);
            return number + Suffix(group);
        }

        static string Suffix(int group)
        {
            if (group < NamedSuffixes.Length) return NamedSuffixes[group];
            int index = group - NamedSuffixes.Length; // 0 = "aa"
            int first = index / 26;
            int second = index % 26;
            if (first >= 26) return "e" + (group * 3); // beyond "zz": fall back to an exponent
            return ((char)('a' + first)).ToString() + (char)('a' + second);
        }
    }
}
