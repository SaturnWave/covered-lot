using System.Linq;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Session;
using CoveredLot.Core.Tests.Support;
using PuzzleMeta;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The greybox's test gold (P12 item 5; design.md decision 6): 10 for a plain level won and 20 for a covered one, 5 for
    /// each star, the spare bay sold for 150 and a rewind for 50, as the numbers themselves.
    /// </summary>
    public sealed class TestGoldTests
    {
        [Theory]
        [InlineData(false, StarRating.One, 15)]
        [InlineData(false, StarRating.Three, 25)]
        [InlineData(true, StarRating.One, 25)]
        [InlineData(true, StarRating.Two, 30)]
        [InlineData(true, StarRating.Three, 35)]
        public void A_win_pays_its_kind_s_reward_and_5_a_star(bool covered, StarRating stars, int gold)
        {
            CatalogueEntry entry = ShippedCatalogue.Entries().Skip(1).First(entry => entry.Level.Vehicles.Any(vehicle => vehicle.StartsCovered) == covered);

            Assert.Equal(new Gold(gold), TestGold.ForWin(entry, stars));
        }

        [Fact]
        public void The_fail_screen_sells_the_spare_for_150_and_a_rewind_for_50()
        {
            Assert.Equal(new Gold(150), TestGold.SparePrice);
            Assert.Equal(new Gold(50), TestGold.RewindPrice);
        }
    }
}
