using System.Linq;
using CoveredLot.Core.Leagues;
using CoveredLot.Core.Online;
using CoveredLot.Core.Tests.Support;
using PuzzleCore;
using PuzzleCore.Json;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The player's league as the phone keeps it (LeagueBookJson), format 1: a book of each membership and with everything in
    /// it is written and read back to the same text, the text's members are the ones the class names, and a text with
    /// anything else in it is no book, at the path of its fault.
    /// </summary>
    public sealed class LeagueBookJsonTests
    {
        private const string Head = "{\"format\":\"covered-lot-league\",\"formatVersion\":1,";
        private const string Nothing = "\"results\":[]";
        private const string You = "{\"name\":[1,2],\"place\":1,\"points\":3,\"you\":true}";
        private const string LastWeek = "{\"band\":\"first\",\"kind\":\"weekly\",\"period\":\"2026-12-07\",\"place\":1,\"points\":15,\"size\":30}";
        private const string LastMonth = "{\"band\":\"second\",\"kind\":\"monthly\",\"period\":\"2026-11\",\"place\":2,\"points\":60,\"size\":100}";

        [Fact]
        public void A_new_player_s_book_holds_only_that_they_were_not_asked()
        {
            string text = LeagueBookJson.Write(LeagueBook.Empty);

            Assert.Equal(Sorted("{\"format\":\"covered-lot-league\",\"formatVersion\":1,\"membership\":\"not-asked\",\"results\":[]}"), Sorted(text));
        }

        [Theory]
        [InlineData("\"membership\":\"not-asked\"," + Nothing + "}")]
        [InlineData("\"membership\":\"in\"," + Nothing + "}")]
        [InlineData("\"membership\":\"leaving\"," + Nothing + "}")]
        [InlineData("\"membership\":\"out\"," + Nothing + "}")]
        [InlineData("\"membership\":\"in\"," + Nothing + ",\"signToSend\":\"none\"}")]
        [InlineData("\"membership\":\"in\",\"results\":[" + LastWeek + "," + LastMonth + "],\"signToSend\":\"snail\","
            + "\"week\":{\"days-left\":3,\"period\":\"2026-12-14\",\"rows\":[" + You + ",{\"name\":[3,4],\"place\":2,\"points\":2,\"sign\":\"cup\",\"tag\":\"third\"}]},"
            + "\"month\":{\"days-left\":15,\"period\":\"2026-12\",\"rows\":[" + You + "]}}")]
        public void A_kept_book_reads_back_to_the_same_text(string members)
        {
            LeagueBook book = Assert.IsType<FileLoadResult<LeagueBook>.Loaded>(LeagueBookJson.Read(Head + members)).Value;
            string text = LeagueBookJson.Write(book);

            Assert.Equal(Sorted(Head + members), Sorted(text));
            Assert.Equal(text, LeagueBookJson.Write(Assert.IsType<FileLoadResult<LeagueBook>.Loaded>(LeagueBookJson.Read(text)).Value));
        }

        [Fact]
        public void A_read_book_holds_what_its_text_says()
        {
            const string Text = Head + "\"membership\":\"in\",\"results\":[" + LastMonth + "],\"signToSend\":\"hat\","
                + "\"week\":{\"days-left\":3,\"period\":\"2026-12-14\",\"rows\":[{\"name\":[3,4],\"place\":1,\"points\":9,\"sign\":\"cup\",\"tag\":\"twenty-first-on\"},"
                + "{\"name\":[1,2],\"place\":2,\"points\":3,\"you\":true}]}}";

            LeagueBook book = Assert.IsType<FileLoadResult<LeagueBook>.Loaded>(LeagueBookJson.Read(Text)).Value;

            Assert.Equal(LeagueMembership.In, book.Membership);
            Assert.True(book.SignToSend.TryGet(out SignToSend? waiting));
            Assert.Equal(Option.Some(PlayerSign.Hat), waiting.Sign);
            LeagueResult result = Assert.Single(book.Results);
            Assert.Equal((LeagueKind.Monthly, "2026-11", 2, 100, 60, LeagueBand.Second), (result.Kind, result.Period, result.Place.Value, result.Size, result.Points.Value, result.Band));
            Assert.False(book.Month.HasValue);
            Assert.True(book.Week.TryGet(out LeagueTable.Standings? week));
            Assert.Equal(("2026-12-14", 3), (week.Period, week.DaysLeft));
            Assert.Equal(
                new[]
                {
                    (Badges.Of(3, 4, PlayerSign.Cup), Option.Some(LeagueBand.TwentyFirstOn), 9, 1, false),
                    (Badges.Of(1, 2), Option.None<LeagueBand>(), 3, 2, true),
                },
                week.Rows.Select(row => (row.Badge, row.Tag, row.Points.Value, row.Place.Value, row.IsYou)));
        }

        [Theory]
        [InlineData("?", "$")]
        [InlineData("[]", "$")]
        [InlineData("{\"formatVersion\":1,\"membership\":\"in\"," + Nothing + "}", "$.format")]
        [InlineData("{\"format\":\"covered-lot-daily\",\"formatVersion\":1,\"membership\":\"in\"," + Nothing + "}", "$.format")]
        [InlineData("{\"format\":\"covered-lot-league\",\"formatVersion\":2,\"membership\":\"in\"," + Nothing + "}", "$.formatVersion")]
        [InlineData(Head + Nothing + "}", "$.membership")]
        [InlineData(Head + "\"membership\":\"maybe\"," + Nothing + "}", "$.membership")]
        [InlineData(Head + "\"membership\":\"in\"}", "$.results")]
        [InlineData(Head + "\"membership\":\"in\"," + Nothing + ",\"more\":1}", "$.more")]
        [InlineData(Head + "\"membership\":\"in\"," + Nothing + ",\"signToSend\":\"dog\"}", "$.signToSend")]
        [InlineData(Head + "\"membership\":\"in\"," + Nothing + ",\"signToSend\":1}", "$.signToSend")]
        [InlineData(Head + "\"membership\":\"in\"," + Nothing + ",\"week\":1}", "$.week")]
        [InlineData(Head + "\"membership\":\"in\"," + Nothing + ",\"week\":{\"days-left\":3,\"period\":\"2026-12\",\"rows\":[" + You + "]}}", "$.week.period")]
        [InlineData(Head + "\"membership\":\"in\"," + Nothing + ",\"week\":{\"days-left\":3,\"period\":\"2026-12-14\",\"rows\":[]}}", "$.week.rows")]
        [InlineData(Head + "\"membership\":\"in\"," + Nothing + ",\"week\":{\"days-left\":3,\"period\":\"2026-12-14\",\"rows\":[" + You + "],\"state\":\"standings\"}}", "$.week.state")]
        [InlineData(Head + "\"membership\":\"in\"," + Nothing + ",\"month\":{\"days-left\":3,\"period\":\"2026-12-14\",\"rows\":[" + You + "]}}", "$.month.period")]
        [InlineData(Head + "\"membership\":\"in\",\"results\":[" + LastMonth + "," + LastWeek + "]}", "$.results")]
        [InlineData(Head + "\"membership\":\"in\",\"results\":[" + LastWeek + "," + LastWeek + "]}", "$.results")]
        [InlineData(Head + "\"membership\":\"out\",\"results\":[" + LastWeek + "]}", "$.membership")]
        [InlineData(Head + "\"membership\":\"not-asked\"," + Nothing + ",\"signToSend\":\"hat\"}", "$.membership")]
        [InlineData(Head + "\"membership\":\"leaving\"," + Nothing + ",\"week\":{\"days-left\":3,\"period\":\"2026-12-14\",\"rows\":[" + You + "]}}", "$.membership")]
        public void A_text_that_is_no_book_is_refused_at_the_path_of_its_fault(string text, string path) =>
            Assert.Contains(path, Assert.IsType<FileLoadResult<LeagueBook>.Invalid>(LeagueBookJson.Read(text)).Problems.Select(problem => problem.Path));

        /// <summary>The text's characters in order, which two texts of the same members in another order share.</summary>
        private static string Sorted(string text) => string.Concat(text.Order());
    }
}
