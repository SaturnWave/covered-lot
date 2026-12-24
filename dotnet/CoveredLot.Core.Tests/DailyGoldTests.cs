using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Daily;
using CoveredLot.Core.Online;
using CoveredLot.Core.Session;
using PuzzleCore;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The gold of a day's lot (Q227): 30 for three stars, 20 for two and 10 for one, and nothing for a try that did not solve
    /// it. Of two results the one with more stars is the better, whatever bays the other used.
    /// </summary>
    public sealed class DailyGoldTests
    {
        [Theory]
        [InlineData(DailyEnd.Won, 3, 30)]
        [InlineData(DailyEnd.Won, 4, 20)]
        [InlineData(DailyEnd.Won, 5, 10)]
        [InlineData(DailyEnd.Won, 6, 10)]
        [InlineData(DailyEnd.Failed, 6, 0)]
        [InlineData(DailyEnd.Failed, 3, 0)]
        [InlineData(DailyEnd.Conceded, 2, 0)]
        public void A_day_pays_by_the_stars_of_its_best_try(DailyEnd end, int peak, int gold)
        {
            Assert.Equal(gold, DailyGold.Of(Result(end, peak)).Value);
        }

        [Fact]
        public void A_star_is_10_gold_and_a_day_30_at_the_most()
        {
            Assert.Equal((10, 30), (DailyGold.AStar.Value, DailyGold.ADay.Value));
        }

        [Theory]
        [InlineData(DailyEnd.Won, 3, StarRating.Three)]
        [InlineData(DailyEnd.Won, 4, StarRating.Two)]
        [InlineData(DailyEnd.Won, 6, StarRating.One)]
        public void Only_a_win_has_stars(DailyEnd end, int peak, StarRating stars)
        {
            Assert.Equal(Option.Some(stars), Result(end, peak).Stars);
            Assert.False(Result(DailyEnd.Failed, peak).Stars.HasValue);
            Assert.False(Result(DailyEnd.Conceded, peak).Stars.HasValue);
        }

        [Fact]
        public void The_result_with_more_stars_is_the_better_and_as_many_are_no_more()
        {
            DailyResult failed = Result(DailyEnd.Failed, 3);
            DailyResult one = Result(DailyEnd.Won, 6);
            DailyResult two = Result(DailyEnd.Won, 4);

            Assert.True(one.HasMoreStarsThan(failed));
            Assert.True(two.HasMoreStarsThan(one));
            Assert.False(one.HasMoreStarsThan(two));
            Assert.False(Result(DailyEnd.Won, 5).HasMoreStarsThan(one));
            Assert.False(failed.HasMoreStarsThan(failed));
            Assert.False(failed.HasMoreStarsThan(one));
        }

        /// <summary>A result at a lot whose par is 3.</summary>
        private static DailyResult Result(DailyEnd end, int peak) => new(end, new Peak(new CapacityCount(peak)), new PeakPar(new CapacityCount(3)));
    }
}
