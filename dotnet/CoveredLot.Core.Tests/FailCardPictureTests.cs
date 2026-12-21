using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Session;
using PuzzleCore;
using PuzzleCore.Play;
using PuzzleCore.Records;
using PuzzleMeta;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The fail card's gold line (P12 item 5): a fail screen that sells something shows the player's gold under its rows;
    /// one that sells nothing, a hopeless fail from Level 12, shows none, so the gold never stands alone on the card.
    /// </summary>
    public sealed class FailCardPictureTests
    {
        private static readonly OfferFacts NearMissAndRewind = new(new NearMiss.Yes(new MoveCount(3)), RewindReach.Winnable, new MoveCount(4));

        private static readonly OfferFacts Hopeless = new(new NearMiss.No(), RewindReach.NotWinnable, new MoveCount(4));

        private static readonly RewardedAdCapState AdsOpen = new(FirstGame.Completed, new AdCount(0), new AdCount(0), new AdCount(0));

        [Fact]
        public void A_fail_screen_that_sells_something_shows_the_player_s_gold()
        {
            FailCardPicture card = CardOf(NearMissAndRewind);

            Assert.Equal(3, card.Rows.Count);
            Assert.True(card.GoldLine.TryGet(out string? line), "whether the card shows the player's gold");
            Assert.Equal("Your gold: 230", line);
        }

        [Fact]
        public void A_fail_screen_that_sells_nothing_shows_no_gold()
        {
            FailCardPicture card = CardOf(Hopeless);

            Assert.Empty(card.Rows);
            Assert.False(card.GoldLine.HasValue, "whether the card shows the player's gold with nothing to spend it on");
        }

        private static FailCardPicture CardOf(OfferFacts facts) =>
            FailCardPicture.Of(
                FailChoices.For(Option.Some(new LevelNumber(40)), facts, 2, spareUsed: false, new OfferCount(0), AdsOpen, RewardedAds.Simulated),
                new Gold(230),
                _ => true);
    }
}
