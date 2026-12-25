using System.Linq;
using CoveredLot.Core.Insights;
using PuzzleCore;
using PuzzleCore.Json;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// What the phone keeps of the player's Insight (InsightBookJson), format 1: a book of each kind is written and read back
    /// to the same text, and a text with anything else in it is no book, at the path of its fault. A book never has a cover
    /// lifted before the player was taught Insight, nor two on a level, nor one without the board it was lifted on.
    /// </summary>
    public sealed class InsightBookJsonTests
    {
        private const string Head = "{\"format\":\"covered-lot-insight\",\"formatVersion\":1,";
        private const string Taught = "\"stock\":{\"charges\":2,\"winsTowardNext\":1},";
        private const string Hex = "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef";
        private const string Board = "\"board\":\"" + Hex + "\",";

        [Fact]
        public void The_book_of_a_player_not_taught_Insight_has_no_stock_and_no_cover()
        {
            string text = InsightBookJson.Write(InsightBook.Empty);

            Assert.Equal(Sorted(Head + "\"covers\":[]}"), Sorted(text));
        }

        [Theory]
        [InlineData(Taught + "\"covers\":[]}")]
        [InlineData("\"stock\":{\"charges\":0,\"winsTowardNext\":2},\"covers\":[{\"level\":\"campaign-jam-0011\"," + Board + "\"vehicle\":0}]}")]
        [InlineData(Taught + "\"covers\":[{\"level\":\"campaign-jam-0011\"," + Board + "\"vehicle\":23,\"afterAWin\":true},{\"level\":\"greybox-jam-1-b-0011\"," + Board + "\"vehicle\":3}]}")]
        [InlineData(Taught + "\"covers\":[],\"told\":\"0021\"}")]
        [InlineData("\"covers\":[],\"told\":\"2\"}")]
        [InlineData("\"teachingDue\":true,\"covers\":[]}")]
        public void A_kept_book_reads_back_to_the_same_text(string members)
        {
            InsightBook book = Assert.IsType<FileLoadResult<InsightBook>.Loaded>(InsightBookJson.Read(Head + members)).Value;

            string text = InsightBookJson.Write(book);

            Assert.Equal(Sorted(Head + members), Sorted(text));
            Assert.Equal(text, InsightBookJson.Write(Assert.IsType<FileLoadResult<InsightBook>.Loaded>(InsightBookJson.Read(text)).Value));
        }

        [Fact]
        public void A_read_book_holds_what_its_text_says()
        {
            const string Text = Head + Taught + "\"covers\":[{\"level\":\"campaign-jam-0011\"," + Board + "\"vehicle\":7,\"afterAWin\":true},{\"level\":\"campaign-jam-0026\"," + Board + "\"vehicle\":3}]}";

            InsightBook book = Assert.IsType<FileLoadResult<InsightBook>.Loaded>(InsightBookJson.Read(Text)).Value;

            Assert.Equal((2, 1), book.Stock.TryGet(out InsightStock? stock) ? (stock.Charges, stock.WinsTowardNext) : (-1, -1));
            Assert.Equal(new[] { "campaign-jam-0011", "campaign-jam-0026" }, book.Covers.Select(cover => cover.Level.Value));
            Assert.All(book.Covers, cover => Assert.Equal(Hex, cover.Board.Hex));
            Assert.Equal(new[] { new PieceId(7), new PieceId(3) }, book.Covers.Select(cover => cover.Vehicle));
            Assert.Equal(new[] { true, false }, book.Covers.Select(cover => cover.AfterAWin));
        }

        [Theory]
        [InlineData("?", "$")]
        [InlineData("[]", "$")]
        [InlineData("{\"format\":\"covered-lot-lives\",\"formatVersion\":1,\"covers\":[]}", "$.format")]
        [InlineData("{\"format\":\"covered-lot-insight\",\"formatVersion\":2,\"covers\":[]}", "$.formatVersion")]
        [InlineData("{\"format\":\"covered-lot-insight\",\"formatVersion\":1}", "$.covers")]
        [InlineData(Head + "\"stock\":2,\"covers\":[]}", "$.stock")]
        [InlineData(Head + "\"stock\":{\"winsTowardNext\":0},\"covers\":[]}", "$.stock.charges")]
        [InlineData(Head + "\"stock\":{\"charges\":4,\"winsTowardNext\":0},\"covers\":[]}", "$.stock.charges")]
        [InlineData(Head + "\"stock\":{\"charges\":-1,\"winsTowardNext\":0},\"covers\":[]}", "$.stock.charges")]
        [InlineData(Head + "\"stock\":{\"charges\":3},\"covers\":[]}", "$.stock.winsTowardNext")]
        [InlineData(Head + "\"stock\":{\"charges\":3,\"winsTowardNext\":3},\"covers\":[]}", "$.stock.winsTowardNext")]
        [InlineData(Head + "\"stock\":{\"charges\":3,\"winsTowardNext\":0,\"ads\":1},\"covers\":[]}", "$.stock.ads")]
        [InlineData(Head + Taught + "\"covers\":{}}", "$.covers")]
        [InlineData(Head + Taught + "\"covers\":[3]}", "$.covers[0]")]
        [InlineData(Head + Taught + "\"covers\":[{" + Board + "\"vehicle\":3}]}", "$.covers[0].level")]
        [InlineData(Head + Taught + "\"covers\":[{\"level\":\"Level 11\"," + Board + "\"vehicle\":3}]}", "$.covers[0].level")]
        [InlineData(Head + Taught + "\"covers\":[{\"level\":\"b-0011\",\"vehicle\":3}]}", "$.covers[0].board")]
        [InlineData(Head + Taught + "\"covers\":[{\"level\":\"b-0011\",\"board\":\"0123\",\"vehicle\":3}]}", "$.covers[0].board")]
        [InlineData(Head + Taught + "\"covers\":[{\"level\":\"b-0011\"," + Board + "\"afterAWin\":true}]}", "$.covers[0].vehicle")]
        [InlineData(Head + Taught + "\"covers\":[{\"level\":\"b-0011\"," + Board + "\"vehicle\":24}]}", "$.covers[0].vehicle")]
        [InlineData(Head + Taught + "\"covers\":[{\"level\":\"b-0011\"," + Board + "\"vehicle\":3,\"afterAWin\":false}]}", "$.covers[0].afterAWin")]
        [InlineData(Head + Taught + "\"covers\":[{\"level\":\"b-0011\"," + Board + "\"vehicle\":3,\"stars\":3}]}", "$.covers[0].stars")]
        [InlineData(Head + Taught + "\"covers\":[{\"level\":\"b-0026\"," + Board + "\"vehicle\":3},{\"level\":\"b-0011\"," + Board + "\"vehicle\":3}]}", "$.covers")]
        [InlineData(Head + Taught + "\"covers\":[{\"level\":\"b-0011\"," + Board + "\"vehicle\":3},{\"level\":\"b-0011\"," + Board + "\"vehicle\":4}]}", "$.covers")]
        [InlineData(Head + "\"covers\":[{\"level\":\"b-0011\"," + Board + "\"vehicle\":3}]}", "$.covers")]
        [InlineData(Head + "\"covers\":[],\"gold\":2100}", "$.gold")]
        [InlineData(Head + "\"teachingDue\":false,\"covers\":[]}", "$.teachingDue")]
        [InlineData(Head + "\"teachingDue\":1,\"covers\":[]}", "$.teachingDue")]
        [InlineData(Head + "\"teachingDue\":true," + Taught + "\"covers\":[]}", "$.teachingDue")]
        [InlineData(Head + "\"covers\":[],\"told\":\"\"}", "$.told")]
        [InlineData(Head + "\"covers\":[],\"told\":\"0020\"}", "$.told")]
        [InlineData(Head + "\"covers\":[],\"told\":\"3\"}", "$.told")]
        [InlineData(Head + "\"covers\":[],\"told\":21}", "$.told")]
        public void A_text_with_a_fault_is_no_book_and_names_its_place(string text, string path)
        {
            FileLoadResult<InsightBook>.Invalid invalid = Assert.IsType<FileLoadResult<InsightBook>.Invalid>(InsightBookJson.Read(text));

            Assert.Contains(path, invalid.Problems.Select(problem => problem.Path));
        }

        /// <summary>The text's characters in order, which two texts of the same members in another order share.</summary>
        private static string Sorted(string text) => string.Concat(text.Order());
    }
}
