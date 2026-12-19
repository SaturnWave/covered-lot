using System;
using CoveredLotCloud;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The rated duels' rating window (Q191): a waiting result is offered within 200 points either way, 100 points more for
    /// each whole hour it has waited, the same whichever of the two values is the waiting one; a clock behind the result's
    /// gives the window at its start.
    /// </summary>
    public sealed class DuelPairingTests
    {
        [Theory]
        [InlineData(1500, 1700, 0, true)]
        [InlineData(1500, 1300, 0, true)]
        [InlineData(1500, 1700.01, 0, false)]
        [InlineData(1500, 1800, 59, false)]
        [InlineData(1500, 1800, 60, true)]
        [InlineData(1500, 1800.01, 119, false)]
        [InlineData(1500, 2400, 7 * 60, true)]
        [InlineData(1500, 2400.01, 7 * 60, false)]
        public void A_result_is_offered_within_200_points_and_100_more_for_each_whole_hour_it_has_waited(
            double waiting, double asking, int minutesWaited, bool offered)
        {
            TimeSpan waited = TimeSpan.FromMinutes(minutesWaited);

            Assert.Equal(offered, DuelPairing.InWindow(new RatingValue(waiting), new RatingValue(asking), waited));
            Assert.Equal(offered, DuelPairing.InWindow(new RatingValue(asking), new RatingValue(waiting), waited));
        }

        [Fact]
        public void A_clock_behind_the_result_s_gives_the_window_at_its_start()
        {
            Assert.True(DuelPairing.InWindow(new RatingValue(1500), new RatingValue(1700), TimeSpan.FromHours(-3)));
            Assert.False(DuelPairing.InWindow(new RatingValue(1500), new RatingValue(1701), TimeSpan.FromHours(-3)));
        }
    }
}
