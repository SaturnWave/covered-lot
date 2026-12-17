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
    /// The figures of one day of the Daily Lot: a new day's are all zero; stored figures read back to the same figures, with
    /// the wins at each peak in the order of their bays; and stored figures of another shape, or whose counts do not add up,
    /// do not read. An opened attempt adds one to opened only; a counted result adds one to its end, and a win one to its
    /// peak, leaving the figures it starts from as they were; and a result when every opened attempt has ended throws.
    /// </summary>
    public sealed class DailyFiguresTests
    {
        [Fact]
        public void A_new_day_s_figures_are_all_zero()
        {
            DailyFigures zero = DailyFigures.Zero;

            Assert.Equal("{\"v\":1,\"opened\":0,\"won\":0,\"failed\":0,\"conceded\":0,\"peaks\":{}}", Text(zero));
            Assert.Equal(0, zero.Opened + zero.Won + zero.Failed + zero.Conceded);
            Assert.Empty(zero.WinsByPeak);
        }

        [Fact]
        public void Stored_figures_read_back_to_the_same_figures_with_the_peaks_in_the_order_of_their_bays()
        {
            DailyFigures read = DailyFigures.FromJson(
                JToken.Parse("{\"v\":1,\"opened\":12,\"won\":6,\"failed\":3,\"conceded\":2,\"peaks\":{\"10\":1,\"3\":2,\"4\":3}}"));

            Assert.Equal(12, read.Opened);
            Assert.Equal(6, read.Won);
            Assert.Equal(3, read.Failed);
            Assert.Equal(2, read.Conceded);
            Assert.Equal(new[] { (3, 2), (4, 3), (10, 1) }, read.WinsByPeak.Select(peak => (peak.Key.Value, peak.Value)));
            Assert.Equal("{\"v\":1,\"opened\":12,\"won\":6,\"failed\":3,\"conceded\":2,\"peaks\":{\"3\":2,\"4\":3,\"10\":1}}", Text(read));
        }

        [Fact]
        public void The_zero_figures_read_back_as_zero()
        {
            Assert.Equal(Text(DailyFigures.Zero), Text(DailyFigures.FromJson(JToken.Parse(Text(DailyFigures.Zero)))));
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
        [InlineData("{\"v\":1,\"opened\":1,\"won\":1,\"failed\":1,\"conceded\":0,\"peaks\":{\"4\":1}}")]
        [InlineData("{\"v\":1,\"opened\":3,\"won\":2,\"failed\":0,\"conceded\":0,\"peaks\":{\"4\":1}}")]
        [InlineData("{\"v\":1,\"opened\":3,\"won\":0,\"failed\":0,\"conceded\":0,\"peaks\":{\"4\":1}}")]
        public void Stored_figures_of_another_shape_or_that_do_not_add_up_do_not_read(string stored) =>
            Assert.Throws<FormatException>(() => DailyFigures.FromJson(JToken.Parse(stored)));

        [Fact]
        public void An_opened_attempt_adds_one_to_opened_only()
        {
            DailyFigures figures = Read("{\"v\":1,\"opened\":5,\"won\":2,\"failed\":1,\"conceded\":1,\"peaks\":{\"4\":2}}");

            Assert.Equal("{\"v\":1,\"opened\":6,\"won\":2,\"failed\":1,\"conceded\":1,\"peaks\":{\"4\":2}}", Text(figures.WithOneMoreOpened()));
        }

        [Fact]
        public void A_counted_result_adds_one_to_its_end_and_a_win_one_to_its_peak()
        {
            string stored = "{\"v\":1,\"opened\":5,\"won\":1,\"failed\":0,\"conceded\":0,\"peaks\":{\"4\":1}}";
            DailyFigures figures = Read(stored);

            Assert.Equal("{\"v\":1,\"opened\":5,\"won\":2,\"failed\":0,\"conceded\":0,\"peaks\":{\"4\":2}}", Text(figures.With(Result(DailyEnd.Won, 4))));
            Assert.Equal("{\"v\":1,\"opened\":5,\"won\":2,\"failed\":0,\"conceded\":0,\"peaks\":{\"4\":1,\"10\":1}}", Text(figures.With(Result(DailyEnd.Won, 10))));
            Assert.Equal("{\"v\":1,\"opened\":5,\"won\":1,\"failed\":1,\"conceded\":0,\"peaks\":{\"4\":1}}", Text(figures.With(Result(DailyEnd.Failed, 6))));
            Assert.Equal("{\"v\":1,\"opened\":5,\"won\":1,\"failed\":0,\"conceded\":1,\"peaks\":{\"4\":1}}", Text(figures.With(Result(DailyEnd.Conceded, 2))));
            Assert.Equal(stored, Text(figures));
        }

        [Fact]
        public void A_result_when_every_opened_attempt_has_ended_throws()
        {
            DailyFigures ended = Read("{\"v\":1,\"opened\":3,\"won\":1,\"failed\":1,\"conceded\":1,\"peaks\":{\"4\":1}}");

            Assert.Throws<InvalidOperationException>(() => ended.With(Result(DailyEnd.Won, 4)));
            Assert.Throws<InvalidOperationException>(() => DailyFigures.Zero.With(Result(DailyEnd.Failed, 6)));
        }

        private static DailyFigures Read(string stored) => DailyFigures.FromJson(JToken.Parse(stored));

        /// <summary>A result on a board whose par is 4 bays, at the peak.</summary>
        private static DailyResult Result(DailyEnd end, int peak) => new(end, new Peak(new CapacityCount(peak)), new PeakPar(new CapacityCount(4)));

        private static string Text(DailyFigures figures) => figures.ToJson().ToString(Formatting.None);
    }
}
