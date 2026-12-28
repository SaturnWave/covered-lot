using System.Collections.Generic;
using CoveredLot.Core.Development;
using CoveredLot.Core.Tests.Support;
using PuzzleCore;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The ads of a development build (TestAds): one is always loaded; it covers the game from the moment it is asked for until
    /// the player closes it; and the game hears of the close once, when nothing covers it any more. One that the player chose
    /// has earned its reward only when it is closed after its seconds.
    /// </summary>
    public sealed class TestAdsTests
    {
        private readonly TestAds _ads = new();
        private readonly List<string> _told = new();

        public TestAdsTests() => _ads.Changed = () => Tell("changed");

        [Fact]
        public void One_is_loaded_and_none_shows_at_first()
        {
            Assert.True(_ads.IsLoaded);
            Assert.False(_ads.IsShowing);
        }

        [Fact]
        public void It_covers_the_game_at_once_and_until_it_is_closed()
        {
            ShowBetweenLevels();
            _ads.Close();

            Assert.Equal(new[] { "opened, BetweenLevels", "changed, BetweenLevels", "changed", "closed" }, _told);
        }

        [Fact]
        public void A_close_with_none_in_view_tells_nothing()
        {
            _ads.Close();
            ShowBetweenLevels();
            _ads.Close();
            _told.Clear();

            _ads.Close();

            Assert.Empty(_told);
        }

        [Fact]
        public void The_next_one_shows_as_the_first_did()
        {
            ShowBetweenLevels();
            _ads.Close();
            _told.Clear();

            ShowBetweenLevels();

            Assert.True(_ads.IsShowing);
            Assert.Equal(new[] { "opened, BetweenLevels", "changed, BetweenLevels" }, _told);
        }

        [Fact]
        public void A_chosen_one_closed_after_its_seconds_has_earned_its_reward()
        {
            ShowAChosenOne();
            _ads.RewardIsDue();
            _ads.Close();

            Assert.Equal(new[] { "changed, BeforeItsReward", "changed, RewardDue", "changed", "ended Earned" }, _told);
        }

        [Fact]
        public void A_chosen_one_closed_sooner_has_not()
        {
            ShowAChosenOne();
            _ads.Close();

            Assert.Equal(new[] { "changed, BeforeItsReward", "changed", "ended NotEarned" }, _told);
        }

        [Fact]
        public void Only_a_chosen_one_in_view_has_a_reward_and_only_once()
        {
            _ads.RewardIsDue();
            ShowBetweenLevels();
            _ads.RewardIsDue();
            Option<TestAd> between = _ads.Showing;
            _ads.Close();
            ShowAChosenOne();
            _ads.RewardIsDue();
            _told.Clear();

            _ads.RewardIsDue();

            Assert.Equal(Option.Some(TestAd.BetweenLevels), between);
            Assert.Empty(_told);
        }

        [Fact]
        public void Its_slip_names_the_seconds_that_it_waits() =>
            Assert.Equal(Copy.TestAdBeforeTheReward, "Its reward comes after " + DuelWords.Number(TestAds.SecondsToTheReward) + " seconds.");

        private void ShowBetweenLevels() => _ads.Show(opened: () => Tell("opened"), closed: () => Tell("closed"));

        private void ShowAChosenOne() => _ads.Show(end => Tell("ended " + end));

        /// <summary>What was told, and which ad covered the game then.</summary>
        private void Tell(string what) => _told.Add(_ads.Showing.TryGet(out TestAd ad) ? what + ", " + ad : what);
    }
}
