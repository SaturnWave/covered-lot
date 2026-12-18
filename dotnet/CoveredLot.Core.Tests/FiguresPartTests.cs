using System;
using System.Linq;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Online;
using CoveredLot.Core.Session;
using CoveredLotCloud;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using PuzzleCore;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// One part of a day's figures of the Daily Lot (Q185): a new part is all zero; a stored part reads back to the same
    /// part, with the wins at each peak in the order of their bays; a part may hold more results than opened attempts, since
    /// an attempt's opening and its result may go to different parts; and a stored part of another shape, or whose wins at
    /// the peaks do not add up to its wins, does not read. An opened attempt adds one to opened only; a result adds one to
    /// its end, and a win one to its peak, leaving the part it starts from as it was.
    /// </summary>
    public sealed class FiguresPartTests
    {
        [Fact]
        public void A_new_part_is_all_zero()
        {
            FiguresPart zero = FiguresPart.Zero;

            Assert.Equal("{\"v\":1,\"opened\":0,\"won\":0,\"failed\":0,\"conceded\":0,\"peaks\":{}}", Text(zero));
            Assert.Equal(0, zero.Opened + zero.Won + zero.Failed + zero.Conceded);
            Assert.Empty(zero.WinsByPeak);
        }

        [Fact]
        public void A_stored_part_reads_back_to_the_same_part_with_the_peaks_in_the_order_of_their_bays()
        {
            FiguresPart read = Read("{\"v\":1,\"opened\":12,\"won\":6,\"failed\":3,\"conceded\":2,\"peaks\":{\"10\":1,\"3\":2,\"4\":3}}");

            Assert.Equal(12, read.Opened);
            Assert.Equal(6, read.Won);
            Assert.Equal(3, read.Failed);
            Assert.Equal(2, read.Conceded);
            Assert.Equal(new[] { (3, 2), (4, 3), (10, 1) }, read.WinsByPeak.Select(peak => (peak.Key.Value, peak.Value)));
            Assert.Equal("{\"v\":1,\"opened\":12,\"won\":6,\"failed\":3,\"conceded\":2,\"peaks\":{\"3\":2,\"4\":3,\"10\":1}}", Text(read));
        }

        [Fact]
        public void The_zero_part_reads_back_as_zero()
        {
            Assert.Equal(Text(FiguresPart.Zero), Text(Read(Text(FiguresPart.Zero))));
        }

        [Fact]
        public void A_part_may_hold_more_results_than_opened_attempts()
        {
            string stored = "{\"v\":1,\"opened\":0,\"won\":1,\"failed\":1,\"conceded\":1,\"peaks\":{\"4\":1}}";

            Assert.Equal(stored, Text(Read(stored)));
        }

        [Theory]
        [InlineData("[]")]
        [InlineData("{}")]
        [InlineData("{\"v\":2,\"opened\":0,\"won\":0,\"failed\":0,\"conceded\":0,\"peaks\":{}}")]
        [InlineData("{\"v\":\"1\",\"opened\":0,\"won\":0,\"failed\":0,\"conceded\":0,\"peaks\":{}}")]
        [InlineData("{\"v\":1,\"opened\":0,\"won\":0,\"failed\":0,\"conceded\":0}")]
        [InlineData("{\"v\":1,\"opened\":0,\"won\":0,\"failed\":0,\"peaks\":{}}")]
        [InlineData("{\"v\":1,\"opened\":0,\"won\":0,\"failed\":0,\"conceded\":0,\"peaks\":{},\"day\":\"2026-12-17\"}")]
        [InlineData("{\"v\":1,\"opened\":-1,\"won\":0,\"failed\":0,\"conceded\":0,\"peaks\":{}}")]
        [InlineData("{\"v\":1,\"opened\":1.5,\"won\":0,\"failed\":0,\"conceded\":0,\"peaks\":{}}")]
        [InlineData("{\"v\":1,\"opened\":\"1\",\"won\":0,\"failed\":0,\"conceded\":0,\"peaks\":{}}")]
        [InlineData("{\"v\":1,\"opened\":null,\"won\":0,\"failed\":0,\"conceded\":0,\"peaks\":{}}")]
        [InlineData("{\"v\":1,\"opened\":2147483648,\"won\":0,\"failed\":0,\"conceded\":0,\"peaks\":{}}")]
        [InlineData("{\"v\":1,\"opened\":0,\"won\":0,\"failed\":0,\"conceded\":0,\"peaks\":[]}")]
        [InlineData("{\"v\":1,\"opened\":1,\"won\":1,\"failed\":0,\"conceded\":0,\"peaks\":{\"04\":1}}")]
        [InlineData("{\"v\":1,\"opened\":1,\"won\":1,\"failed\":0,\"conceded\":0,\"peaks\":{\"+4\":1}}")]
        [InlineData("{\"v\":1,\"opened\":1,\"won\":1,\"failed\":0,\"conceded\":0,\"peaks\":{\"-4\":1}}")]
        [InlineData("{\"v\":1,\"opened\":1,\"won\":1,\"failed\":0,\"conceded\":0,\"peaks\":{\" 4\":1}}")]
        [InlineData("{\"v\":1,\"opened\":1,\"won\":1,\"failed\":0,\"conceded\":0,\"peaks\":{\"four\":1}}")]
        [InlineData("{\"v\":1,\"opened\":1,\"won\":1,\"failed\":0,\"conceded\":0,\"peaks\":{\"\":1}}")]
        [InlineData("{\"v\":1,\"opened\":1,\"won\":0,\"failed\":0,\"conceded\":0,\"peaks\":{\"4\":0}}")]
        [InlineData("{\"v\":1,\"opened\":1,\"won\":1,\"failed\":0,\"conceded\":0,\"peaks\":{\"4\":-1}}")]
        [InlineData("{\"v\":1,\"opened\":3,\"won\":2,\"failed\":0,\"conceded\":0,\"peaks\":{\"4\":1}}")]
        [InlineData("{\"v\":1,\"opened\":3,\"won\":0,\"failed\":0,\"conceded\":0,\"peaks\":{\"4\":1}}")]
        public void Stored_parts_of_another_shape_or_whose_wins_at_the_peaks_do_not_add_up_do_not_read(string stored) =>
            Assert.Throws<FormatException>(() => Read(stored));

        [Fact]
        public void An_opened_attempt_adds_one_to_opened_only()
        {
            FiguresPart part = Read("{\"v\":1,\"opened\":5,\"won\":2,\"failed\":1,\"conceded\":1,\"peaks\":{\"4\":2}}");

            Assert.Equal("{\"v\":1,\"opened\":6,\"won\":2,\"failed\":1,\"conceded\":1,\"peaks\":{\"4\":2}}", Text(part.WithOneMoreOpened()));
        }

        [Fact]
        public void A_result_adds_one_to_its_end_and_a_win_one_to_its_peak()
        {
            string stored = "{\"v\":1,\"opened\":5,\"won\":1,\"failed\":0,\"conceded\":0,\"peaks\":{\"4\":1}}";
            FiguresPart part = Read(stored);

            Assert.Equal("{\"v\":1,\"opened\":5,\"won\":2,\"failed\":0,\"conceded\":0,\"peaks\":{\"4\":2}}", Text(part.With(Result(DailyEnd.Won, 4))));
            Assert.Equal("{\"v\":1,\"opened\":5,\"won\":2,\"failed\":0,\"conceded\":0,\"peaks\":{\"4\":1,\"10\":1}}", Text(part.With(Result(DailyEnd.Won, 10))));
            Assert.Equal("{\"v\":1,\"opened\":5,\"won\":1,\"failed\":1,\"conceded\":0,\"peaks\":{\"4\":1}}", Text(part.With(Result(DailyEnd.Failed, 6))));
            Assert.Equal("{\"v\":1,\"opened\":5,\"won\":1,\"failed\":0,\"conceded\":1,\"peaks\":{\"4\":1}}", Text(part.With(Result(DailyEnd.Conceded, 2))));
            Assert.Equal("{\"v\":1,\"opened\":0,\"won\":0,\"failed\":1,\"conceded\":0,\"peaks\":{}}", Text(FiguresPart.Zero.With(Result(DailyEnd.Failed, 6))));
            Assert.Equal(stored, Text(part));
        }

        private static FiguresPart Read(string stored) => FiguresPart.FromJson(JToken.Parse(stored));

        /// <summary>A result on a board whose par is 4 bays, at the peak.</summary>
        private static DailyResult Result(DailyEnd end, int peak) => new(end, new Peak(new CapacityCount(peak)), new PeakPar(new CapacityCount(4)));

        private static string Text(FiguresPart part) => part.ToJson().ToString(Formatting.None);
    }
}
