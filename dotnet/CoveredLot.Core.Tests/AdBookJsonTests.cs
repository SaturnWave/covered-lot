using System.Linq;
using CoveredLot.Core.Ads;
using CoveredLot.Core.Tests.Support;
using PuzzleClient;
using PuzzleCore;
using PuzzleCore.Json;
using SharedClient;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// What the phone keeps for the ads between levels (AdBookJson), format 1: a book of each kind is written and read back to
    /// the same text, and a text with anything else in it is no book, at the path of its fault.
    /// </summary>
    public sealed class AdBookJsonTests
    {
        private const string Head = "{\"format\":\"covered-lot-ads\",\"formatVersion\":1,";

        [Fact]
        public void The_book_of_a_first_start_holds_its_time_and_nothing_else()
        {
            var books = new MemoryAdBooks();
            _ = new AdDesk(books, new ScriptedAds(), new NoAdConsent(), () => new UtcInstant(1_798_027_200));

            Assert.Equal(Sorted(Head + "\"firstLaunch\":1798027200}"), Sorted(AdBookJson.Write(Assert.Single(books.Written))));
        }

        [Theory]
        [InlineData("\"firstLaunch\":0}")]
        [InlineData("\"firstLaunch\":1797768000,\"lastRewardedAd\":1798020000}")]
        [InlineData("\"firstLaunch\":1797768000,\"lastAd\":{\"openedAt\":1798022400,\"wonSince\":0,\"thatDay\":1}}")]
        [InlineData("\"firstLaunch\":1797768000,\"lastAd\":{\"openedAt\":1798022400,\"wonSince\":12,\"thatDay\":6},\"lastRewardedAd\":1798020000}")]
        public void A_kept_book_reads_back_to_the_same_text(string members)
        {
            AdBook book = Assert.IsType<FileLoadResult<AdBook>.Loaded>(AdBookJson.Read(Head + members)).Value;

            string text = AdBookJson.Write(book);

            Assert.Equal(Sorted(Head + members), Sorted(text));
            Assert.Equal(text, AdBookJson.Write(Assert.IsType<FileLoadResult<AdBook>.Loaded>(AdBookJson.Read(text)).Value));
        }

        [Fact]
        public void A_read_book_holds_what_its_text_says()
        {
            const string Text = Head + "\"firstLaunch\":1797768000,\"lastAd\":{\"openedAt\":1798022400,\"wonSince\":2,\"thatDay\":3},\"lastRewardedAd\":1798020000}";

            AdBook book = Assert.IsType<FileLoadResult<AdBook>.Loaded>(AdBookJson.Read(Text)).Value;

            Assert.Equal(new UtcInstant(1_797_768_000), book.FirstLaunch);
            Assert.Equal(Option.Some(new UtcInstant(1_798_020_000)), book.LastRewarded);
            Assert.True(book.Last.TryGet(out LastAd? last));
            Assert.Equal((new UtcInstant(1_798_022_400), new WonLevelCount(2), new InterstitialCount(3)), (last.OpenedAt, last.LevelsWonSince, last.ThatDay));
        }

        [Theory]
        [InlineData("?", "$")]
        [InlineData("[]", "$")]
        [InlineData("{\"format\":\"covered-lot-lives\",\"formatVersion\":1,\"firstLaunch\":1797768000}", "$.format")]
        [InlineData("{\"format\":\"covered-lot-ads\",\"formatVersion\":2,\"firstLaunch\":1797768000}", "$.formatVersion")]
        [InlineData("{\"format\":\"covered-lot-ads\",\"formatVersion\":1}", "$.firstLaunch")]
        [InlineData(Head + "\"firstLaunch\":-1}", "$.firstLaunch")]
        [InlineData(Head + "\"firstLaunch\":\"1797768000\"}", "$.firstLaunch")]
        [InlineData(Head + "\"firstLaunch\":1797768000,\"lastAd\":1798022400}", "$.lastAd")]
        [InlineData(Head + "\"firstLaunch\":1797768000,\"lastAd\":{\"wonSince\":2,\"thatDay\":3}}", "$.lastAd.openedAt")]
        [InlineData(Head + "\"firstLaunch\":1797768000,\"lastAd\":{\"openedAt\":-1,\"wonSince\":2,\"thatDay\":3}}", "$.lastAd.openedAt")]
        [InlineData(Head + "\"firstLaunch\":1797768000,\"lastAd\":{\"openedAt\":1798022400,\"thatDay\":3}}", "$.lastAd.wonSince")]
        [InlineData(Head + "\"firstLaunch\":1797768000,\"lastAd\":{\"openedAt\":1798022400,\"wonSince\":-1,\"thatDay\":3}}", "$.lastAd.wonSince")]
        [InlineData(Head + "\"firstLaunch\":1797768000,\"lastAd\":{\"openedAt\":1798022400,\"wonSince\":2}}", "$.lastAd.thatDay")]
        [InlineData(Head + "\"firstLaunch\":1797768000,\"lastAd\":{\"openedAt\":1798022400,\"wonSince\":2,\"thatDay\":0}}", "$.lastAd.thatDay")]
        [InlineData(Head + "\"firstLaunch\":1797768000,\"lastAd\":{\"openedAt\":1798022400,\"wonSince\":2,\"thatDay\":3,\"day\":\"2026-12-23\"}}", "$.lastAd.day")]
        [InlineData(Head + "\"firstLaunch\":1797768000,\"lastRewardedAd\":-1}", "$.lastRewardedAd")]
        [InlineData(Head + "\"firstLaunch\":1797768000,\"lastRewardedAd\":\"1798020000\"}", "$.lastRewardedAd")]
        [InlineData(Head + "\"firstLaunch\":1797768000,\"seen\":4}", "$.seen")]
        public void A_text_with_a_fault_is_no_book_and_names_its_place(string text, string path)
        {
            FileLoadResult<AdBook>.Invalid invalid = Assert.IsType<FileLoadResult<AdBook>.Invalid>(AdBookJson.Read(text));

            Assert.Contains(path, invalid.Problems.Select(problem => problem.Path));
        }

        /// <summary>The text's characters in order, which two texts of the same members in another order share.</summary>
        private static string Sorted(string text) => string.Concat(text.Order());
    }
}
