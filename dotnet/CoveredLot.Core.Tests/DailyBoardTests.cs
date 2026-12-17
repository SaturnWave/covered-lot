using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using CoveredLot.Core.Tests.Support;
using CoveredLotCloud;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using PuzzleCore.Packs;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// A board of the Daily Lot's pool (Q99): a level's canonical text and its par, stored as the version, the text, its
    /// fingerprint and the par; a stored board reads back to the same board; a text that is not a level's canonical text, a
    /// par over the level's bays, and a stored value of another shape do not read; and no message quotes a line of a board.
    /// </summary>
    public sealed class DailyBoardTests
    {
        /// <summary>The ways a stored value can be of another shape, each made from a good one.</summary>
        private static readonly IReadOnlyDictionary<string, Func<JObject, JToken>> StoredCases = new Dictionary<string, Func<JObject, JToken>>
        {
            ["an array"] = _ => new JArray(),
            ["a string"] = good => new JValue(good.ToString(Formatting.None)),
            ["no version"] = good => Without(good, "v"),
            ["version 2"] = good => With(good, "v", 2),
            ["the version as text"] = good => With(good, "v", "1"),
            ["no text"] = good => Without(good, "text"),
            ["the text as a number"] = good => With(good, "text", 1),
            ["another level's text"] = good => With(good, "text", DailyBoards.Board(1).Text),
            ["no fingerprint"] = good => Without(good, "fingerprint"),
            ["the fingerprint in capitals"] = good => With(good, "fingerprint", ((string)good["fingerprint"]!).ToUpperInvariant()),
            ["another level's fingerprint"] = good => With(good, "fingerprint", DailyBoards.Board(1).Fingerprint.Hex),
            ["no par"] = good => Without(good, "par"),
            ["a negative par"] = good => With(good, "par", -1),
            ["a fractional par"] = good => With(good, "par", 2.5),
            ["the par as text"] = good => With(good, "par", "3"),
            ["a par over the level's bays"] = good => With(good, "par", 99),
            ["a par over the largest int"] = good => With(good, "par", (long)int.MaxValue + 1),
            ["an extra field"] = good => With(good, "day", "2026-12-17"),
        };

        public static TheoryData<string> StoredCaseNames => new(StoredCases.Keys.OrderBy(name => name, StringComparer.Ordinal));

        public static TheoryData<string> BrokenTextNames => BrokenLevelTexts.CaseNames;

        [Fact]
        public void The_stored_value_is_the_version_the_text_its_fingerprint_and_the_par_in_that_order()
        {
            (string text, PresentationLevel listed) = DailyBoards.Shipped(0);
            DailyBoard board = DailyBoard.Of(text, DailyBoards.ParOf(listed));

            string expected = "{\"v\":1,\"text\":" + JsonConvert.ToString(text) + ",\"fingerprint\":\"" + listed.Fingerprint.Hex
                + "\",\"par\":" + board.Par.Bays.Value.ToString(CultureInfo.InvariantCulture) + "}";
            Assert.Equal(expected, board.ToJson().ToString(Formatting.None));
        }

        [Fact]
        public void Every_shipped_level_is_a_board_with_the_fingerprint_its_presentation_lists()
        {
            foreach (PresentationLevel listed in ShippedLevels.ListedInEveryForm())
            {
                DailyBoard board = DailyBoard.Of(ShippedLevels.Text(listed.Level.Value), DailyBoards.ParOf(listed));

                Assert.Equal(listed.Fingerprint, board.Fingerprint);
            }
        }

        [Fact]
        public void A_stored_board_reads_back_to_the_same_board()
        {
            DailyBoard board = DailyBoards.Board(0);

            DailyBoard read = DailyBoard.FromJson(JToken.Parse(board.ToJson().ToString(Formatting.None)));

            Assert.Equal(board.Text, read.Text);
            Assert.Equal(board.Fingerprint, read.Fingerprint);
            Assert.Equal(board.Par.Bays, read.Par.Bays);
        }

        [Fact]
        public void A_par_up_to_the_level_s_bays_is_taken_and_one_bay_more_is_refused()
        {
            (string text, _) = DailyBoards.Shipped(0);
            int bays = DailyBoard.Of(text, DailyBoards.Par(0)).Level.Bays.Value;

            Assert.Equal(bays, DailyBoard.Of(text, DailyBoards.Par(bays)).Par.Bays.Value);
            AssertRefused(() => DailyBoard.Of(text, DailyBoards.Par(bays + 1)));
        }

        [Fact]
        public void A_shipped_text_changed_in_its_line_ends_is_refused()
        {
            (string text, PresentationLevel listed) = DailyBoards.Shipped(0);

            AssertRefused(() => DailyBoard.Of(text + "\n", DailyBoards.ParOf(listed)));
            AssertRefused(() => DailyBoard.Of(text.Replace("\n", "\r\n", StringComparison.Ordinal), DailyBoards.ParOf(listed)));
        }

        [Theory]
        [MemberData(nameof(BrokenTextNames))]
        public void A_text_the_engine_does_not_read_or_load_is_refused(string name) =>
            AssertRefused(() => DailyBoard.Of(BrokenLevelTexts.ByCase[name].Text, DailyBoards.Par(0)));

        [Theory]
        [MemberData(nameof(StoredCaseNames))]
        public void A_stored_value_of_another_shape_does_not_read(string name)
        {
            JToken stored = StoredCases[name](DailyBoards.Board(0).ToJson());

            AssertRefused(() => DailyBoard.FromJson(stored));
        }

        /// <summary>The read is refused, and its message quotes no line of a board: every line but the header holds a '='.</summary>
        private static void AssertRefused(Action read)
        {
            FormatException refused = Assert.Throws<FormatException>(read);
            Assert.DoesNotContain("=", refused.Message, StringComparison.Ordinal);
            Assert.DoesNotContain("pc-", refused.Message, StringComparison.Ordinal);
        }

        private static JObject With(JObject good, string field, JToken value)
        {
            var changed = (JObject)good.DeepClone();
            changed[field] = value;
            return changed;
        }

        private static JObject Without(JObject good, string field)
        {
            var changed = (JObject)good.DeepClone();
            changed.Remove(field);
            return changed;
        }
    }
}
