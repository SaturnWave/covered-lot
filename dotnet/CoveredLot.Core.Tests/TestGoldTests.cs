using System.Linq;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Session;
using CoveredLot.Core.Tests.Support;
using PuzzleCore;
using PuzzleMeta;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The greybox's test gold (P12 item 5; design.md decision 6): 10 for a plain level won and 20 for a covered one, 5 for
    /// each star, for a level won before only 5 for each star the win adds (Q125), the spare bay sold for 150 and a rewind
    /// for 50, as the numbers themselves.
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
            Assert.Equal(new Gold(gold), TestGold.ForWin(FirstLevel(covered), stars, Option.None<StarRating>()));
        }

        [Theory]
        [InlineData(StarRating.One, StarRating.One, 0)]
        [InlineData(StarRating.One, StarRating.Two, 5)]
        [InlineData(StarRating.One, StarRating.Three, 10)]
        [InlineData(StarRating.Two, StarRating.Three, 5)]
        [InlineData(StarRating.Three, StarRating.Three, 0)]
        [InlineData(StarRating.Three, StarRating.One, 0)]
        public void A_win_of_a_level_won_before_pays_only_5_for_each_star_it_adds(StarRating kept, StarRating stars, int gold)
        {
            Assert.Equal(new Gold(gold), TestGold.ForWin(FirstLevel(covered: false), stars, Option.Some(kept)));
            Assert.Equal(new Gold(gold), TestGold.ForWin(FirstLevel(covered: true), stars, Option.Some(kept)));
        }

        [Fact]
        public void The_fail_screen_sells_the_spare_for_150_and_a_rewind_for_50()
        {
            Assert.Equal(new Gold(150), TestGold.SparePrice);
            Assert.Equal(new Gold(50), TestGold.RewindPrice);
        }

        /// <summary>The first of the shipped levels that starts with a piece under a cover, or with none.</summary>
        private static CatalogueEntry FirstLevel(bool covered) =>
            ShippedCatalogue.Entries().Skip(1).First(entry => entry.Level.Vehicles.Any(vehicle => vehicle.StartsCovered) == covered);
    }
}
