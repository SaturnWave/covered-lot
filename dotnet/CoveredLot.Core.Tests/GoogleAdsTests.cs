using System.Collections.Generic;
using CoveredLot.Core.Ads;
using CoveredLot.Core.Tests.Support;
using SharedClient;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The game's ads over Google's library (GoogleAds): nothing is loaded before the player's consent allows it (K24), one ad
    /// of each kind waits, not longer than Google lets it, and every ad that shows ends with one word, a chosen one with its
    /// reward only when it was earned.
    /// </summary>
    public sealed class GoogleAdsTests
    {
        private readonly MemoryGoogleAds _google = new();
        private readonly GoogleAds _ads;
        private long _now = 1_798_027_200;

        public GoogleAdsTests() => _ads = new GoogleAds(_google, () => new UtcInstant(_now));

        private IAdsBetweenLevels BetweenLevels => _ads;

        private IRewardedAds Rewarded => _ads;

        [Fact]
        public void What_the_game_wants_is_loaded_once_Google_s_servers_have_said_that_it_may_be()
        {
            Rewarded.LoadOne();
            _ads.Begin();
            BetweenLevels.LoadOne();
            string[] beforeTheAnswer = _google.Calls.ToArray();

            _google.SayConsent(mayLoad: true);

            Assert.Equal(new[] { "consent" }, beforeTheAnswer);
            Assert.Equal(new[] { "consent", "load between-levels", "load rewarded" }, _google.Calls);
        }

        [Fact]
        public void While_the_form_waits_for_the_player_nothing_is_loaded()
        {
            _ads.Begin();
            _google.SayConsent(mayLoad: false, formIsDue: true);
            Rewarded.LoadOne();
            (bool IsDue, string[] Calls) waiting = (_ads.FormIsDue, _google.Calls.ToArray());

            _ads.ShowForm();
            bool whileItShows = _ads.FormIsDue;
            _google.SayConsent(mayLoad: true, hasOptions: true);

            Assert.True(waiting.IsDue);
            Assert.Equal(new[] { "consent" }, waiting.Calls);
            Assert.False(whileItShows);
            Assert.Equal(new[] { "consent", "form", "load rewarded" }, _google.Calls);
            Assert.Equal((false, true), (_ads.FormIsDue, _ads.HasOptions));
        }

        [Fact]
        public void The_servers_are_asked_once_a_start_and_again_only_when_they_did_not_answer()
        {
            _ads.Begin();
            _ads.Begin();
            int whileTheyAreAsked = _google.Calls.Count;
            _google.SayConsent(mayLoad: true, isAnswered: false);
            Rewarded.LoadOne();
            _ads.Begin();
            _google.SayConsent(mayLoad: true);
            _ads.Begin();

            Assert.Equal(1, whileTheyAreAsked);
            Assert.Equal(new[] { "consent", "load rewarded", "consent" }, _google.Calls);
        }

        [Fact]
        public void One_ad_of_each_kind_waits_and_is_asked_for_once()
        {
            Start();
            Rewarded.LoadOne();
            Rewarded.LoadOne();
            bool onItsWay = Rewarded.IsLoaded;
            _google.SayLoaded(AdKind.Rewarded);
            Rewarded.LoadOne();

            Assert.False(onItsWay);
            Assert.Equal((true, false), (Rewarded.IsLoaded, BetweenLevels.IsLoaded));
            Assert.Equal(new[] { "load rewarded" }, _google.Calls);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void A_question_that_brought_no_ad_or_stays_open_is_asked_again_after_a_minute(bool isAnswered)
        {
            Start();
            BetweenLevels.LoadOne();
            if (isAnswered)
            {
                _google.SayNone(AdKind.BetweenLevels);
            }

            _now += GoogleAds.SecondsBetweenQuestions - 1;
            BetweenLevels.LoadOne();
            int withinTheMinute = _google.Calls.Count;
            _now += 1;
            BetweenLevels.LoadOne();

            Assert.Equal((1, 2), (withinTheMinute, _google.Calls.Count));
            Assert.False(BetweenLevels.IsLoaded);
        }

        [Fact]
        public void An_ad_that_has_waited_too_long_counts_as_none_and_the_next_question_brings_another()
        {
            Start();
            Load(AdKind.Rewarded);
            _now += GoogleAds.SecondsAnAdWaits - 1;
            Rewarded.LoadOne();
            (bool IsLoaded, int Calls) atLast = (Rewarded.IsLoaded, _google.Calls.Count);
            _now += 1;
            bool tooLate = Rewarded.IsLoaded;
            Load(AdKind.Rewarded);

            Assert.Equal((true, 1), atLast);
            Assert.False(tooLate);
            Assert.True(Rewarded.IsLoaded);
            Assert.Equal(2, _google.Calls.Count);
        }

        [Fact]
        public void A_clock_put_back_only_has_another_ad_loaded()
        {
            Start();
            Load(AdKind.Rewarded);
            BetweenLevels.LoadOne();

            _now -= 3_600;
            bool isLoaded = Rewarded.IsLoaded;
            Rewarded.LoadOne();
            BetweenLevels.LoadOne();

            Assert.False(isLoaded);
            Assert.Equal(new[] { "load rewarded", "load between-levels", "load rewarded", "load between-levels" }, _google.Calls);
        }

        [Fact]
        public void An_ad_between_levels_tells_when_it_covers_the_game_and_when_the_game_shows_again()
        {
            Start();
            Load(AdKind.BetweenLevels);
            var told = new List<string>();

            BetweenLevels.Show(() => told.Add("opened"), () => told.Add("closed"));
            int asItIsAskedFor = told.Count;
            _google.SayOpened();
            _google.SayClosed();
            _google.SayClosed();

            Assert.Equal(0, asItIsAskedFor);
            Assert.Equal(new[] { "opened", "closed" }, told);
            Assert.Equal(new[] { "load between-levels", "show between-levels" }, _google.Calls);
            Assert.False(BetweenLevels.IsLoaded);
        }

        [Fact]
        public void An_ad_that_does_not_open_is_over_at_once()
        {
            Start();
            Load(AdKind.BetweenLevels);
            var told = new List<string>();

            BetweenLevels.Show(() => told.Add("opened"), () => told.Add("closed"));
            _google.SayClosed();
            BetweenLevels.Show(() => told.Add("opened though none was loaded"), () => told.Add("none was loaded"));

            Assert.Equal(new[] { "closed", "none was loaded" }, told);
            Assert.Equal(2, _google.Calls.Count);
        }

        [Theory]
        [InlineData(true, RewardedAdEnd.Earned)]
        [InlineData(false, RewardedAdEnd.NotEarned)]
        public void A_chosen_ad_ends_as_it_is_closed_with_its_reward_only_when_that_was_earned(bool isEarned, RewardedAdEnd end)
        {
            Start();
            Load(AdKind.Rewarded);
            var ends = new List<RewardedAdEnd>();

            Rewarded.Show(ends.Add);
            _google.SayOpened();
            if (isEarned)
            {
                _google.SayEarned();
            }

            int whileItShows = ends.Count;
            _google.SayClosed();

            Assert.Equal(0, whileItShows);
            Assert.Equal(new[] { end }, ends);
        }

        [Fact]
        public void The_reward_of_one_ad_is_not_the_next_one_s()
        {
            Start();
            var ends = new List<RewardedAdEnd>();
            foreach (bool isEarned in new[] { true, false })
            {
                Load(AdKind.Rewarded);
                Rewarded.Show(ends.Add);
                if (isEarned)
                {
                    _google.SayEarned();
                }

                _google.SayClosed();
            }

            Assert.Equal(new[] { RewardedAdEnd.Earned, RewardedAdEnd.NotEarned }, ends);
        }

        [Fact]
        public void As_the_player_opens_the_options_what_was_loaded_under_the_old_answer_is_let_go_of()
        {
            Start();
            Load(AdKind.Rewarded);
            BetweenLevels.LoadOne();
            _google.Calls.Clear();

            _ads.ShowOptions();
            _google.SayLoaded(AdKind.BetweenLevels);
            (bool Rewarded, bool BetweenLevels) whileItIsOpen = (Rewarded.IsLoaded, BetweenLevels.IsLoaded);
            _google.SayConsent(mayLoad: true, hasOptions: true);

            Assert.Equal((false, false), whileItIsOpen);
            Assert.Equal(new[] { "options", "load between-levels", "load rewarded" }, _google.Calls);
        }

        [Fact]
        public void An_answer_that_forbids_ads_ends_them_and_the_next_one_that_allows_them_brings_only_what_was_wanted()
        {
            Start();
            Load(AdKind.Rewarded);
            _google.Calls.Clear();

            _ads.ShowOptions();
            _google.SayConsent(mayLoad: false, hasOptions: true);
            Rewarded.LoadOne();
            string[] withoutIt = _google.Calls.ToArray();
            _ads.ShowOptions();
            _google.SayConsent(mayLoad: true, hasOptions: true);

            Assert.Equal(new[] { "options" }, withoutIt);
            Assert.Equal(new[] { "options", "options", "load rewarded" }, _google.Calls);
        }

        /// <summary>The game has begun, and ads may be loaded. The calls that took are forgotten.</summary>
        private void Start()
        {
            _ads.Begin();
            _google.SayConsent(mayLoad: true);
            _google.Calls.Clear();
        }

        /// <summary>The game wants an ad of this kind, and one is loaded.</summary>
        private void Load(AdKind kind)
        {
            if (kind == AdKind.Rewarded)
            {
                Rewarded.LoadOne();
            }
            else
            {
                BetweenLevels.LoadOne();
            }

            _google.SayLoaded(kind);
        }
    }
}
