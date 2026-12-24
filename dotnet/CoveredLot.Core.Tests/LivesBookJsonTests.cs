using System.Linq;
using CoveredLot.Core.Lives;
using CoveredLot.Core.Online;
using PuzzleCore;
using PuzzleCore.Json;
using PuzzleCore.Play;
using PuzzleCore.Records;
using SharedClient;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// What the phone keeps of the player's lives (LivesBookJson), format 1: a book of each kind is written and read back to
    /// the same text, and a text with anything else in it is no book, at the path of its fault. A book never has a life on its
    /// way beside every life held, nor fewer with none on its way.
    /// </summary>
    public sealed class LivesBookJsonTests
    {
        private const string Head = "{\"format\":\"covered-lot-lives\",\"formatVersion\":1,";

        [Fact]
        public void A_new_player_s_book_holds_every_life_and_nothing_else()
        {
            string text = LivesBookJson.Write(LivesBook.Empty);

            Assert.Equal(Sorted(Head + "\"held\":6}"), Sorted(text));
        }

        [Theory]
        [InlineData("\"held\":6,\"begun\":\"greybox-jam-1-a-0020\"}")]
        [InlineData("\"held\":5,\"nextAt\":1798027200}")]
        [InlineData("\"held\":0,\"nextAt\":1798027200,\"begun\":\"campaign-jam-1042\",\"ads\":{\"day\":\"2026-12-23\",\"watched\":3}}")]
        [InlineData("\"held\":6,\"ads\":{\"day\":\"1970-01-01\",\"watched\":1}}")]
        public void A_kept_book_reads_back_to_the_same_text(string members)
        {
            LivesBook book = Assert.IsType<FileLoadResult<LivesBook>.Loaded>(LivesBookJson.Read(Head + members)).Value;

            string text = LivesBookJson.Write(book);

            Assert.Equal(Sorted(Head + members), Sorted(text));
            Assert.Equal(text, LivesBookJson.Write(Assert.IsType<FileLoadResult<LivesBook>.Loaded>(LivesBookJson.Read(text)).Value));
        }

        [Fact]
        public void A_read_book_holds_what_its_text_says()
        {
            const string Text = Head + "\"held\":2,\"nextAt\":1798027200,\"begun\":\"campaign-jam-0033\",\"ads\":{\"day\":\"2026-12-23\",\"watched\":3}}";

            LivesBook book = Assert.IsType<FileLoadResult<LivesBook>.Loaded>(LivesBookJson.Read(Text)).Value;

            Assert.Equal(2, book.Lives.Held);
            Assert.Equal(Option.Some(new UtcInstant(1_798_027_200)), book.Lives.NextAt);
            Assert.Equal("campaign-jam-0033", book.Begun.TryGet(out LevelId begun) ? begun.Value : "none");
            Assert.Equal(DailyLevel.DayOf("2026-12-23"), book.Ads.TryGet(out DayAdCount ads) ? Option.Some(ads.Day) : Option.None<UtcDay>());
            Assert.Equal(new AdCount(3), ads.Ads);
        }

        [Theory]
        [InlineData("?", "$")]
        [InlineData("[]", "$")]
        [InlineData("{\"format\":\"covered-lot-shop\",\"formatVersion\":1,\"held\":6}", "$.format")]
        [InlineData("{\"format\":\"covered-lot-lives\",\"formatVersion\":2,\"held\":6}", "$.formatVersion")]
        [InlineData("{\"format\":\"covered-lot-lives\",\"formatVersion\":1}", "$.held")]
        [InlineData(Head + "\"held\":7}", "$.held")]
        [InlineData(Head + "\"held\":-1,\"nextAt\":1798027200}", "$.held")]
        [InlineData(Head + "\"held\":\"4\",\"nextAt\":1798027200}", "$.held")]
        [InlineData(Head + "\"held\":4}", "$.nextAt")]
        [InlineData(Head + "\"held\":4,\"nextAt\":-1}", "$.nextAt")]
        [InlineData(Head + "\"held\":6,\"nextAt\":1798027200}", "$.nextAt")]
        [InlineData(Head + "\"held\":6,\"begun\":34}", "$.begun")]
        [InlineData(Head + "\"held\":6,\"begun\":\"Level 34\"}", "$.begun")]
        [InlineData(Head + "\"held\":6,\"ads\":3}", "$.ads")]
        [InlineData(Head + "\"held\":6,\"ads\":{\"watched\":3}}", "$.ads.day")]
        [InlineData(Head + "\"held\":6,\"ads\":{\"day\":\"23.12.2026\",\"watched\":3}}", "$.ads.day")]
        [InlineData(Head + "\"held\":6,\"ads\":{\"day\":\"2026-02-30\",\"watched\":3}}", "$.ads.day")]
        [InlineData(Head + "\"held\":6,\"ads\":{\"day\":\"2026-12-23\"}}", "$.ads.watched")]
        [InlineData(Head + "\"held\":6,\"ads\":{\"day\":\"2026-12-23\",\"watched\":0}}", "$.ads.watched")]
        [InlineData(Head + "\"held\":6,\"ads\":{\"day\":\"2026-12-23\",\"watched\":3,\"left\":0}}", "$.ads.left")]
        [InlineData(Head + "\"held\":6,\"gold\":2100}", "$.gold")]
        public void A_text_with_a_fault_is_no_book_and_names_its_place(string text, string path)
        {
            FileLoadResult<LivesBook>.Invalid invalid = Assert.IsType<FileLoadResult<LivesBook>.Invalid>(LivesBookJson.Read(text));

            Assert.Contains(path, invalid.Problems.Select(problem => problem.Path));
        }

        /// <summary>The text's characters in order, which two texts of the same members in another order share.</summary>
        private static string Sorted(string text) => string.Concat(text.Order());
    }
}
