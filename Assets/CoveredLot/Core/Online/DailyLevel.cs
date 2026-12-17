using System;
using PuzzleCore;
using PuzzleCore.Randomness;
using PuzzleCore.Records;

namespace CoveredLot.Core.Online
{
    /// <summary>
    /// The Daily Lot's level for a day (shared §8, Q183): the one-level pack <c>daily-jam-{yyyy-MM-dd}</c>, named by the
    /// day's UTC date, and its level, the pack's slot 0, <c>daily-jam-{yyyy-MM-dd}-0000</c>. A record of the day's board
    /// names it so, with the board's fingerprint. The board is not built from the name: the module serves it from the hidden
    /// pool, on its own day only. The day comes from the server's clock (E1); this class only joins and splits names.
    /// </summary>
    public static class DailyLevel
    {
        /// <summary>What a daily pack's id starts with; the day's key follows.</summary>
        public const string PackPrefix = "daily-jam-";

        /// <summary>A day's key is its date written <c>yyyy-MM-dd</c>: ten characters.</summary>
        private const int DayKeyLength = 10;

        private const int MonthsInYear = 12;

        private static readonly LevelIndex OnlySlot = new LevelIndex(0);

        /// <summary>
        /// Whether the text is a day's key: a date of the Gregorian calendar, of the years 1 to 9999, written <c>yyyy-MM-dd</c>
        /// in ASCII digits, as the module's <c>DailyDay</c> writes it. It is read digit by digit, since Core's platform
        /// allowlist holds no date type.
        /// </summary>
        public static bool IsDayKey(string text) =>
            text.Length == DayKeyLength && text[4] == '-' && text[7] == '-'
            && NumberAt(text, 0, 4).TryGet(out int year) && NumberAt(text, 5, 2).TryGet(out int month) && NumberAt(text, 8, 2).TryGet(out int day)
            && year >= 1 && month >= 1 && month <= MonthsInYear && day >= 1 && day <= DaysIn(year, month);

        /// <summary>The pack of the day the key names; None when the text is no day's key.</summary>
        public static Option<PackId> PackOf(string dayKey) =>
            IsDayKey(dayKey) ? PackId.Parse(PackPrefix + dayKey) : Option.None<PackId>();

        /// <summary>The level of a day's pack: its slot 0.</summary>
        public static Option<LevelId> LevelOf(PackId pack) => LevelId.For(pack, OnlySlot);

        /// <summary>
        /// The key of the day whose level the reference names: a pack <see cref="PackPrefix"/> and a day's key, and that
        /// pack's slot 0 as the level. None for any other level.
        /// </summary>
        public static Option<string> DayKeyOf(LevelRef level)
        {
            string pack = level.Pack.ToString();
            if (!pack.StartsWith(PackPrefix, StringComparison.Ordinal))
            {
                return Option.None<string>();
            }

            string dayKey = pack.Substring(PackPrefix.Length);
            return IsDayKey(dayKey) && LevelOf(level.Pack) == Option.Some(level.Level) ? Option.Some(dayKey) : Option.None<string>();
        }

        /// <summary>The number the text's ASCII digits write from the start, for the length; None when one is not a digit.</summary>
        private static Option<int> NumberAt(string text, int start, int length)
        {
            int number = 0;
            for (int index = start; index < start + length; index++)
            {
                char digit = text[index];
                if (digit < '0' || digit > '9')
                {
                    return Option.None<int>();
                }

                number = (number * 10) + (digit - '0');
            }

            return Option.Some(number);
        }

        /// <summary>The days of the month in the Gregorian calendar.</summary>
        private static int DaysIn(int year, int month) => month switch
        {
            2 => IsLeapYear(year) ? 29 : 28,
            4 or 6 or 9 or 11 => 30,
            _ => 31,
        };

        private static bool IsLeapYear(int year) => year % 4 == 0 && (year % 100 != 0 || year % 400 == 0);
    }
}
