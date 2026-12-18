using System;
using System.Linq;
using CoveredLotCloud;
using Newtonsoft.Json.Linq;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The figures of one day of the Daily Lot, its parts added up (Q185): a new day's eight parts add up to zero; the
    /// parts' counts add, and their wins at each peak add in the order of the bays; and parts whose results outnumber their
    /// opened attempts in all do not add up, as the phone would not read such figures.
    /// </summary>
    public sealed class DailyFiguresTests
    {
        [Fact]
        public void A_new_day_s_eight_parts_add_up_to_zero_figures_with_no_open_attempt()
        {
            DailyFigures zero = DailyFigures.Of(Enumerable.Repeat(FiguresPart.Zero, FiguresPartNumber.Count));

            Assert.Equal((0, 0, 0, 0), (zero.Opened, zero.Won, zero.Failed, zero.Conceded));
            Assert.Empty(zero.WinsByPeak);
            Assert.False(zero.HasAnOpenAttempt);
        }

        [Fact]
        public void The_parts_counts_add_and_their_wins_at_each_peak_add_in_the_order_of_the_bays()
        {
            DailyFigures figures = DailyFigures.Of(new[]
            {
                Part("{\"v\":1,\"opened\":7,\"won\":2,\"failed\":1,\"conceded\":0,\"peaks\":{\"4\":1,\"10\":1}}"),
                FiguresPart.Zero,
                Part("{\"v\":1,\"opened\":0,\"won\":3,\"failed\":1,\"conceded\":2,\"peaks\":{\"3\":2,\"4\":1}}"),
                Part("{\"v\":1,\"opened\":5,\"won\":0,\"failed\":0,\"conceded\":0,\"peaks\":{}}"),
            });

            Assert.Equal((12, 5, 2, 2), (figures.Opened, figures.Won, figures.Failed, figures.Conceded));
            Assert.Equal(new[] { (3, 2), (4, 2), (10, 1) }, figures.WinsByPeak.Select(peak => (peak.Key.Value, peak.Value)));
            Assert.True(figures.HasAnOpenAttempt);
        }

        [Fact]
        public void Figures_whose_every_opened_attempt_has_ended_have_no_open_attempt()
        {
            DailyFigures ended = DailyFigures.Of(new[]
            {
                Part("{\"v\":1,\"opened\":2,\"won\":0,\"failed\":0,\"conceded\":0,\"peaks\":{}}"),
                Part("{\"v\":1,\"opened\":0,\"won\":1,\"failed\":1,\"conceded\":0,\"peaks\":{\"4\":1}}"),
            });

            Assert.Equal((2, 1, 1, 0), (ended.Opened, ended.Won, ended.Failed, ended.Conceded));
            Assert.False(ended.HasAnOpenAttempt);
        }

        [Fact]
        public void Parts_with_more_results_than_opened_attempts_in_all_do_not_add_up()
        {
            FiguresPart[] parts =
            {
                Part("{\"v\":1,\"opened\":1,\"won\":0,\"failed\":0,\"conceded\":0,\"peaks\":{}}"),
                Part("{\"v\":1,\"opened\":0,\"won\":1,\"failed\":0,\"conceded\":1,\"peaks\":{\"4\":1}}"),
            };

            Assert.Throws<FormatException>(() => DailyFigures.Of(parts));
        }

        private static FiguresPart Part(string stored) => FiguresPart.FromJson(JToken.Parse(stored));
    }
}
