using System;
using System.Linq;
using CoveredLot.Core.Data;
using CoveredLot.Core.Tests.Support;
using PuzzleCore;
using PuzzleCore.Json;
using SharedClient.Analytics;
using Xunit;
using static CoveredLot.Core.Tests.Support.PlayDataSamples;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// What the phone notes of the play data it sends to the statistics (Q112): whose it is, how much of each session has
    /// arrived, of the last sessions only; and its text, which reads back as it was and is refused when it holds anything else.
    /// </summary>
    public sealed class StatisticsBookTests
    {
        private const string Begin = "{\"format\":\"covered-lot-statistics\",\"formatVersion\":1,";

        [Fact]
        public void It_counts_what_has_arrived_of_each_session()
        {
            StatisticsBook book = StatisticsBook.Of(Tester).With(new SentEvents("a", 3)).With(new SentEvents("b", 1)).With(new SentEvents("a", 5));

            Assert.Equal(new[] { 5, 1, 0 }, new[] { "a", "b", "c" }.Select(book.CountOf).ToArray());
            Assert.Equal(new[] { "b", "a" }, book.Sent.Select(sent => sent.Batch).ToArray());
            Assert.Equal(Option.Some(Tester), book.Player);
        }

        [Fact]
        public void It_keeps_the_last_sessions_only()
        {
            StatisticsBook book = StatisticsBook.Of(Tester);
            foreach (int session in Enumerable.Range(1, StatisticsBook.MostSessions + 2))
            {
                book = book.With(new SentEvents(Batch(session), session));
            }

            Assert.Equal(Enumerable.Range(3, StatisticsBook.MostSessions).Select(Batch).ToArray(), book.Sent.Select(sent => sent.Batch).ToArray());
        }

        [Fact]
        public void Its_text_reads_back_as_it_was()
        {
            AssertReadsBack(StatisticsBook.Empty, Begin + "\"sent\":[]}");
            AssertReadsBack(StatisticsBook.Of(Tester), Begin + "\"player\":\"K7Q2MU\",\"sent\":[]}");
            AssertReadsBack(
                StatisticsBook.Of(Tester).With(new SentEvents("a", 3)).With(new SentEvents("b", 1)),
                Begin + "\"player\":\"K7Q2MU\",\"sent\":[{\"batch\":\"a\",\"events\":3},{\"batch\":\"b\",\"events\":1}]}");
        }

        [Theory]
        [InlineData("\"player\":\"K7Q2MU\"}")]
        [InlineData("\"player\":\"K7 Q2MU\",\"sent\":[]}")]
        [InlineData("\"player\":7,\"sent\":[]}")]
        [InlineData("\"sent\":[{\"batch\":\"a\",\"events\":3}]}")]
        [InlineData("\"player\":\"K7Q2MU\",\"sent\":[{\"batch\":\"a\",\"events\":0}]}")]
        [InlineData("\"player\":\"K7Q2MU\",\"sent\":[{\"batch\":\"\",\"events\":1}]}")]
        [InlineData("\"player\":\"K7Q2MU\",\"sent\":[{\"events\":1}]}")]
        [InlineData("\"player\":\"K7Q2MU\",\"sent\":[{\"batch\":\"a\",\"events\":1,\"more\":1}]}")]
        [InlineData("\"player\":\"K7Q2MU\",\"sent\":[{\"batch\":\"a\",\"events\":1},{\"batch\":\"a\",\"events\":2}]}")]
        [InlineData("\"player\":\"K7Q2MU\",\"sent\":[7]}")]
        [InlineData("\"player\":\"K7Q2MU\",\"sent\":[],\"more\":1}")]
        public void A_text_that_holds_anything_else_is_no_book(string rest)
        {
            Assert.IsType<FileLoadResult<StatisticsBook>.Invalid>(StatisticsBookJson.Read(Begin + rest));
        }

        [Fact]
        public void A_text_of_more_sessions_than_it_keeps_is_no_book()
        {
            string sent = string.Join(",", Enumerable.Range(1, StatisticsBook.MostSessions + 1).Select(session => "{\"batch\":\"" + Batch(session) + "\",\"events\":1}"));

            Assert.IsType<FileLoadResult<StatisticsBook>.Invalid>(StatisticsBookJson.Read(Begin + "\"player\":\"K7Q2MU\",\"sent\":[" + sent + "]}"));
        }

        [Fact]
        public void What_has_arrived_is_somebodys_and_at_least_one_event()
        {
            Assert.Throws<ArgumentException>(() => new SentEvents("a", 0));
            Assert.Throws<ArgumentException>(() => new SentEvents(string.Empty, 1));
            Assert.Throws<ArgumentException>(() => new StatisticsBook(Option.None<TesterId>(), ReadOnlyArray.Of(new SentEvents("a", 1))));
        }

        private static string Batch(int session) => "session-" + session.ToString(System.Globalization.CultureInfo.InvariantCulture);

        private static void AssertReadsBack(StatisticsBook book, string text)
        {
            Assert.Equal(text, StatisticsBookJson.Write(book));
            StatisticsBook read = Assert.IsType<FileLoadResult<StatisticsBook>.Loaded>(StatisticsBookJson.Read(text)).Value;
            Assert.Equal(text, StatisticsBookJson.Write(read));
        }
    }
}
