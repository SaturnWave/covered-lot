using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Session;
using PuzzleCore;
using PuzzleCore.Play;
using PuzzleCore.Records;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// What a fail shows (P12 item 5): P10's onboarding first, no screen before Level 5 and on the Example, the free spare on
    /// a near miss of Levels 5 to 11 until the player has had two and while the attempt's spare is unused; from Level 12
    /// the one fail offer, with the rewind's limit beside its options, and no screen once the game session has shown four.
    /// </summary>
    public sealed class FailChoicesTests
    {
        private static readonly OfferFacts NearMissAndRewind = new(new NearMiss.Yes(new MoveCount(3)), RewindReach.Winnable, new MoveCount(4));

        private static readonly OfferFacts Hopeless = new(new NearMiss.No(), RewindReach.NotWinnable, new MoveCount(4));

        private static readonly RewardedAdCapState AdsOpen = new(FirstGame.Completed, new AdCount(0), new AdCount(0), new AdCount(0));

        [Theory]
        [InlineData(1)]
        [InlineData(4)]
        public void No_level_before_Level_5_shows_a_screen(int level) =>
            Assert.IsType<FailChoices.RetryOnly>(Choose(Option.Some(new LevelNumber(level)), NearMissAndRewind, freeSparesHad: 0, spareUsed: false, screens: 0));

        [Fact]
        public void The_Example_shows_no_screen() =>
            Assert.IsType<FailChoices.RetryOnly>(Choose(Option.None<LevelNumber>(), NearMissAndRewind, freeSparesHad: 0, spareUsed: false, screens: 0));

        [Theory]
        [InlineData(5, 0)]
        [InlineData(11, 1)]
        public void A_near_miss_of_Levels_5_to_11_shows_the_free_spare_until_two_are_had(int level, int had)
        {
            LevelNumber number = new(level);

            Assert.IsType<FailChoices.FreeSpare>(Choose(Option.Some(number), NearMissAndRewind, had, spareUsed: false, screens: 0));
            Assert.IsType<FailChoices.RetryOnly>(Choose(Option.Some(number), NearMissAndRewind, freeSparesHad: 2, spareUsed: false, screens: 0));
            Assert.IsType<FailChoices.RetryOnly>(Choose(Option.Some(number), NearMissAndRewind, had, spareUsed: true, screens: 0));
            Assert.IsType<FailChoices.RetryOnly>(Choose(Option.Some(number), Hopeless, had, spareUsed: false, screens: 0));
        }

        [Fact]
        public void From_Level_12_the_fail_offer_shows_its_options_and_the_rewind_s_limit()
        {
            var screen = Assert.IsType<FailChoices.Screen>(Choose(Option.Some(new LevelNumber(12)), NearMissAndRewind, freeSparesHad: 2, spareUsed: false, screens: 0));

            Assert.Equal(new[] { PaidOption.SpareForGold, PaidOption.RewindForGold, PaidOption.AdForSpare }, screen.Paid);
            Assert.True(screen.OffersAnAd);
            Assert.Equal(4, screen.RewindLimit.Value);
        }

        [Fact]
        public void While_no_ad_is_loaded_the_same_screen_comes_without_one()
        {
            var screen = Assert.IsType<FailChoices.Screen>(
                FailChoices.For(Option.Some(new LevelNumber(12)), NearMissAndRewind, 2, spareUsed: false, new OfferCount(0), AdsOpen, adIsLoaded: false));

            Assert.Equal(new[] { PaidOption.SpareForGold, PaidOption.RewindForGold }, screen.Paid);
            Assert.False(screen.OffersAnAd);
            Assert.Equal(4, screen.RewindLimit.Value);
        }

        [Fact]
        public void A_hopeless_fail_from_Level_12_still_shows_its_screen_with_no_option()
        {
            var screen = Assert.IsType<FailChoices.Screen>(Choose(Option.Some(new LevelNumber(40)), Hopeless, freeSparesHad: 0, spareUsed: false, screens: 0));

            Assert.Empty(screen.Paid);
        }

        [Fact]
        public void The_game_session_shows_no_fifth_screen() =>
            Assert.IsType<FailChoices.RetryOnly>(Choose(Option.Some(new LevelNumber(12)), NearMissAndRewind, freeSparesHad: 0, spareUsed: false, screens: FailOffer.ScreensPerSession));

        private static FailChoices Choose(Option<LevelNumber> level, OfferFacts facts, int freeSparesHad, bool spareUsed, int screens) =>
            FailChoices.For(level, facts, freeSparesHad, spareUsed, new OfferCount(screens), AdsOpen, adIsLoaded: true);
    }
}
