using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using CoveredLot.Core.Progress;
using PuzzleCore.Json;
using PuzzleCore.Randomness;
using Xunit;

namespace CoveredLot.Core.Tests.Support
{
    /// <summary>
    /// Copies of a player's progress for the tests, each read from its text: one with the parts a test names, and drawn ones,
    /// small enough that two of them often tell of the same levels, days and phones.
    /// </summary>
    internal static class SampleCopies
    {
        private static readonly string[] Skins = { "asphalt", "sandstone", "brick", "cobble", "timber", "marble", "brass" };

        private static readonly string[] Tags = { "not", "sameAsAhead", "differsFromAhead", "touches" };

        /// <summary>The name of the test's phone with this digit: the digit 32 times.</summary>
        public static string Phone(char digit) => new(digit, 32);

        /// <summary>The number as every text of the game's has it.</summary>
        public static string Number(long value) => value.ToString(CultureInfo.InvariantCulture);

        /// <summary>A phone's share as the text has it.</summary>
        public static string Share(char phone, int turn, long gold, long spentCents = 0, bool isFreeOfAds = false) =>
            "{" + (isFreeOfAds ? "\"adsRemovedBySpend\":true," : string.Empty)
            + "\"gold\":" + Number(gold) + ",\"id\":\"" + Phone(phone) + "\","
            + (spentCents > 0 ? "\"spentCents\":" + Number(spentCents) + "," : string.Empty)
            + "\"turn\":" + Number(turn) + "}";

        /// <summary>The days as the text has them.</summary>
        public static string Days(string first, string marks) => "{\"first\":\"" + first + "\",\"marks\":\"" + marks + "\"}";

        /// <summary>A copy's text, in the order in which the game writes it.</summary>
        public static string Text(
            int next = 0, string stars = "", string unaided = "", bool isFirstGameOver = false, int freeSpares = 0, string tags = "",
            bool isTaughtInsight = false, string days = "", string skins = "", string phones = "") =>
            "{" + (days.Length > 0 ? "\"days\":" + days + "," : string.Empty)
            + (isFirstGameOver ? "\"firstGameOver\":true," : string.Empty)
            + "\"format\":\"covered-lot-progress\",\"formatVersion\":1,\"freeSpares\":" + Number(freeSpares) + ","
            + (isTaughtInsight ? "\"insightTaught\":true," : string.Empty)
            + "\"next\":" + Number(next) + ",\"pack\":\"campaign-jam\",\"phones\":[" + phones + "],\"skins\":[" + skins + "],"
            + "\"stars\":\"" + stars + "\",\"tags\":[" + tags + "],\"unaided\":\"" + unaided + "\"}";

        public static ProgressCopy Read(string text) => Assert.IsType<FileLoadResult<ProgressCopy>.Loaded>(ProgressCopyJson.Read(text)).Value;

        /// <summary>A copy drawn from the source: up to eight levels, four days, and the shares of some of these phones.</summary>
        public static ProgressCopy Drawn(Pcg32 random, string phones = "1234")
        {
            int[] stars = Enumerable.Range(0, random.NextIndex(9)).Select(_ => random.NextIndex(4)).ToArray();
            int won = Array.FindLastIndex(stars, digit => digit > 0) + 1;
            string unaided = Digits(stars.Take(won).Select(digit => digit > 0 ? random.NextIndex(2) : 0));
            return Read(Text(
                next: won + random.NextIndex(3),
                stars: Digits(stars.Take(won)),
                unaided: unaided,
                isFirstGameOver: random.NextIndex(2) == 1,
                freeSpares: random.NextIndex(3),
                tags: Names(Tags, random),
                isTaughtInsight: random.NextIndex(2) == 1,
                days: DrawnDays(random),
                skins: Names(Skins, random),
                phones: string.Join(",", phones.Where(_ => random.NextIndex(2) == 1).Select(phone => DrawnShare(phone, random)))));
        }

        private static string DrawnDays(Pcg32 random)
        {
            int[] marks = Enumerable.Range(0, random.NextIndex(5)).Select(_ => random.NextIndex(6)).ToArray();
            string played = Digits(marks.SkipWhile(mark => mark == 0));
            return played.Length > 0 ? Days("2026-12-" + Number(17 + random.NextIndex(4)), played) : string.Empty;
        }

        private static string DrawnShare(char phone, Pcg32 random) =>
            Share(phone, 1 + random.NextIndex(3), random.NextIndex(5) - 2, random.NextIndex(3), isFreeOfAds: random.NextIndex(2) == 1);

        /// <summary>The digits, without the zeros at their end.</summary>
        private static string Digits(IEnumerable<int> digits) => string.Concat(digits.Select(digit => (char)('0' + digit))).TrimEnd('0');

        private static string Names(string[] all, Pcg32 random) =>
            string.Join(",", all.Where(_ => random.NextIndex(2) == 1).Select(name => "\"" + name + "\""));
    }
}
