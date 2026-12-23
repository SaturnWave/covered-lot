using System;
using System.Collections.Generic;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Lives;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Session;
using CoveredLot.Core.Testing;
using CoveredLot.Core.Tests.Support;
using PuzzleCore;
using PuzzleCore.Play;
using PuzzleCore.Records;
using PuzzleCore.Rules;
using PuzzleMeta;
using SharedClient;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The player's lives through the navigator (Q102, Q104, Q123, Q223). They count from level 20's win on, in the test build
    /// for the owner alone. An attempt at a level not won yet costs one at its first fail, at once and never twice; a level
    /// passed, the Example, giving up and leaving cost none. With none held a level not begun yet waits, on the home screen
    /// and after a win, until a life is back or an ad gives one; the level begun last, the levels passed and the owner's list
    /// do not wait.
    /// </summary>
    public sealed class NavigatorLivesTests
    {
        /// <summary>The members of a book (LivesBookJson) with no life held, the next one half an hour away and level 21 begun last.</summary>
        private const string NoLifeAndTwentyOneBegun = "\"held\":0,\"nextAt\":1798029000,\"begun\":21";

        private const long HalfAnHour = 30 * 60;

        private static readonly OwnerCode TestOwner = new(OwnerCode.Sha256Of("TESTOWNER2345678"));

        private static readonly TesterCode FormBCode =
            TesterCode.Parse("K7Q2MU").TryGet(out TesterCode? code) ? code : throw new Xunit.Sdk.XunitException("no code");

        private static readonly OfferFacts SpareCanStillWin = new(new NearMiss.Yes(new MoveCount(3)), RewindReach.Winnable, new MoveCount(2));

        private static readonly LevelNumber LevelTwentyTwo = new(22);

        private readonly RecordingOfferBook _offers = new();

        private MemoryLivesBooks _books = new();

        /// <summary>The phone's clock: 2026-12-23 12:00 UTC.</summary>
        private long _now = 1_798_027_200;

        [Fact]
        public void No_life_counts_before_level_20_is_won_and_then_the_player_holds_every_one()
        {
            Navigator navigator = Started(OwnerPast(19));
            navigator.Play();
            LotPlays.Lose(InPlay(navigator));
            bool countedBefore = navigator.LivesNow().HasValue;

            navigator.Again();
            LotPlays.WinAtPar(InPlay(navigator));

            Assert.False(countedBefore);
            Assert.Empty(_books.Written);
            Assert.Equal(6, HeldBy(navigator));
        }

        [Fact]
        public void A_tester_and_a_game_without_the_desk_have_no_lives()
        {
            _books = MemoryLivesBooks.Keeping(NoLifeAndTwentyOneBegun);
            TestSave testersSave = TestSave.Of(new TestPlayer.Tester(FormBCode), LevelTwentyTwo).WithFirstGameOver().WithLevelWon(new LevelNumber(20), StarRating.Three);
            Navigator tester = Started(testersSave);
            var withoutTheDesk = new Navigator(new MemorySaves(OwnerPast(21)), new RecordingCatalogues().Load, TestOwner);

            foreach (Navigator navigator in new[] { tester, withoutTheDesk })
            {
                navigator.Play();
                LotPlays.Lose(InPlay(navigator));

                Assert.False(navigator.LivesNow().HasValue);
                Assert.False(navigator.WaitsForALife(LevelTwentyTwo));
                Assert.False(navigator.CanWatchForALife());
            }

            Assert.Empty(_books.Written);
        }

        [Fact]
        public void The_first_fail_of_an_attempt_costs_a_life_at_once_and_a_later_one_of_the_same_attempt_none()
        {
            Navigator navigator = Started(OwnerPast(20));
            navigator.Play();
            GameSession attempt = InPlay(navigator);

            LotPlays.Lose(attempt);
            int afterTheFail = HeldBy(navigator);
            navigator.FailCardShown();
            bool wentOn = navigator.Take(PaidOption.SpareForGold, new MoveCount(0));
            LoseAgainAfterTheSpare(attempt);
            int afterTheSecond = HeldBy(navigator);
            navigator.Again();
            LotPlays.Lose(InPlay(navigator));

            Assert.True(wentOn);
            Assert.Equal((5, 5, 4), (afterTheFail, afterTheSecond, HeldBy(navigator)));
        }

        [Fact]
        public void A_level_passed_and_the_Example_cost_no_life()
        {
            Navigator navigator = Started(OwnerPast(20));

            navigator.Play(new LevelNumber(12));
            LotPlays.Lose(InPlay(navigator));
            navigator.Open(0);
            LotPlays.Lose(InPlay(navigator));

            Assert.Equal(6, HeldBy(navigator));
            Assert.Empty(_books.Written);
        }

        [Fact]
        public void Leaving_a_level_starting_it_over_and_giving_it_up_cost_no_life()
        {
            Navigator navigator = Started(OwnerPast(20));

            navigator.Play();
            navigator.Again();
            navigator.BackToList();
            navigator.Play();
            bool givenUp = navigator.Concede();

            Assert.True(givenUp);
            Assert.Equal(6, HeldBy(navigator));
        }

        [Fact]
        public void With_no_life_a_level_not_begun_waits_on_the_home_screen_until_one_is_back()
        {
            _books = MemoryLivesBooks.Keeping(NoLifeAndTwentyOneBegun);
            Navigator navigator = Started(OwnerPast(21));
            AppScreen home = navigator.Screen;

            bool waits = navigator.WaitsForALife(LevelTwentyTwo);
            navigator.Play();
            navigator.Play(LevelTwentyTwo);
            AppScreen meanwhile = navigator.Screen;
            _now += HalfAnHour;
            navigator.Play();

            Assert.True(waits);
            Assert.Same(home, meanwhile);
            Assert.Equal(22, Assert.IsType<AppScreen.Playing>(navigator.Screen).Index);
        }

        [Fact]
        public void With_no_life_a_level_passed_plays_and_so_does_the_one_begun_last()
        {
            _books = MemoryLivesBooks.Keeping(NoLifeAndTwentyOneBegun);
            Navigator navigator = Started(OwnerPast(20));

            navigator.Play(new LevelNumber(4));
            int passed = Assert.IsType<AppScreen.Playing>(navigator.Screen).Index;
            navigator.BackToList();
            navigator.Play();
            int begun = Assert.IsType<AppScreen.Playing>(navigator.Screen).Index;
            LotPlays.Lose(InPlay(navigator));
            navigator.Again();

            Assert.Equal((4, 21), (passed, begun));
            Assert.Equal(new Outcome.InPlay(), InPlay(navigator).Outcome);
            Assert.Equal(0, HeldBy(navigator));
        }

        [Fact]
        public void With_no_life_the_level_after_a_win_waits_on_the_win_s_card()
        {
            _books = MemoryLivesBooks.Keeping(NoLifeAndTwentyOneBegun);
            Navigator navigator = Started(OwnerPast(20));
            navigator.Play();
            AppScreen won = navigator.Screen;
            LotPlays.WinAtPar(InPlay(navigator));

            (bool hasNext, bool waits, bool played) = (navigator.HasNext, navigator.NextWaitsForALife(), navigator.Next().HasValue);
            AppScreen meanwhile = navigator.Screen;
            _now += HalfAnHour;

            Assert.Equal((true, true, false), (hasNext, waits, played));
            Assert.Same(won, meanwhile);
            Assert.False(navigator.NextWaitsForALife());
            Assert.True(navigator.Next().HasValue);
        }

        [Fact]
        public void The_owner_s_list_opens_any_level_and_that_one_no_longer_waits()
        {
            _books = MemoryLivesBooks.Keeping(NoLifeAndTwentyOneBegun);
            Navigator navigator = Started(OwnerPast(20));

            navigator.Open(30);

            Assert.Equal(30, Assert.IsType<AppScreen.Playing>(navigator.Screen).Index);
            Assert.False(navigator.WaitsForALife(new LevelNumber(30)));
            Assert.True(navigator.WaitsForALife(new LevelNumber(21)));
        }

        [Fact]
        public void An_ad_gives_a_life_to_a_player_who_holds_none_and_the_level_plays()
        {
            _books = MemoryLivesBooks.Keeping(NoLifeAndTwentyOneBegun);
            Navigator navigator = Started(OwnerPast(21));

            bool offered = navigator.CanWatchForALife();
            navigator.LifeAdWatched();
            bool offeredAgain = navigator.CanWatchForALife();
            navigator.Play();

            Assert.True(offered);
            Assert.Equal(new[] { "ad Life Completed 0" }, _offers.Told);
            Assert.Equal(1, HeldBy(navigator));
            Assert.False(offeredAgain);
            Assert.Equal(22, Assert.IsType<AppScreen.Playing>(navigator.Screen).Index);
        }

        [Theory]
        [InlineData(1, 4, true)]
        [InlineData(2, 2, false)]
        [InlineData(0, 5, false)]
        public void An_ad_for_a_life_keeps_inside_the_caps_of_every_rewarded_ad(int thisSession, int thisUtcDay, bool offered)
        {
            _books = MemoryLivesBooks.Keeping(NoLifeAndTwentyOneBegun);
            _offers.AdsThisSession = new AdCount(thisSession);
            _offers.AdsThisUtcDay = new AdCount(thisUtcDay);

            Assert.Equal(offered, Started(OwnerPast(21)).CanWatchForALife());
        }

        [Fact]
        public void A_build_without_rewarded_ads_offers_none_for_a_life()
        {
            _books = MemoryLivesBooks.Keeping(NoLifeAndTwentyOneBegun);

            Assert.False(Started(OwnerPast(21), RewardedAds.None).CanWatchForALife());
        }

        /// <summary>The navigator over this save and the phone's book of lives, whose every fail a spare can still win.</summary>
        private Navigator Started(TestSave save, RewardedAds ads = RewardedAds.Simulated) => new(
            new MemorySaves(save),
            new RecordingCatalogues().Load,
            TestOwner,
            new ManualClock(0),
            new RecordingAttemptLog(),
            _offers,
            new FixedAnalyst(SpareCanStillWin),
            Desks.None.With(new LivesDesk(_books, () => new UtcInstant(_now))),
            ads);

        /// <summary>The owner's save on form A with the levels up to this one won, 200 gold and the first game over.</summary>
        private static TestSave OwnerPast(int level)
        {
            TestSave save = TestSave.Start(new TestPlayer.Owner(TestForm.A)).WithGold(new Gold(200)).WithFirstGameOver();
            for (int won = 1; won <= level; won++)
            {
                save = save.WithLevelWon(new LevelNumber(won), StarRating.Three);
            }

            return save;
        }

        private static GameSession InPlay(Navigator navigator) => Assert.IsType<AppScreen.Playing>(navigator.Screen).Session;

        private static int HeldBy(Navigator navigator) =>
            navigator.LivesNow().TryGet(out LivesInShort? lives) ? lives.Held : throw new Xunit.Sdk.XunitException("The player's lives do not count.");

        /// <summary>Loses the attempt again, which went on with the spare from the fail of <see cref="LotPlays.Lose"/>.</summary>
        private static void LoseAgainAfterTheSpare(GameSession attempt)
        {
            IReadOnlyList<PieceId> first = LosingOrders.For(attempt.Entry);
            Action<GameSession> goOn = probe =>
            {
                LosingOrders.Play(probe, first);
                Assert.True(probe.TakeSpare());
            };

            LosingOrders.Play(attempt, LosingOrders.From(attempt.Entry, goOn));
            Assert.IsType<Outcome.Failed>(attempt.Outcome);
        }
    }
}
