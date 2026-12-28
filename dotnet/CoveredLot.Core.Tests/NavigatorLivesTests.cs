using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Ads;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Development;
using CoveredLot.Core.Lives;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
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
    /// passed, the Example, giving up and leaving cost none. With none held a level not begun yet waits until a life is back
    /// or an ad gives one, and the home screen's card says so, after a win too; the level begun last, the levels passed and
    /// the owner's list do not wait.
    /// </summary>
    public sealed class NavigatorLivesTests
    {
        /// <summary>The members of a book (LivesBookJson) with no life held, the next one half an hour away and level 21 begun last.</summary>
        private const string NoLifeAndTwentyOneBegun = "\"held\":0,\"nextAt\":1798029000,\"begun\":\"greybox-jam-1-a-0020\"";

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
            bool wentOn = navigator.TakeSpare();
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
        public void With_no_life_a_level_not_begun_waits_behind_a_card_on_the_home_screen_until_one_is_back()
        {
            _books = MemoryLivesBooks.Keeping(NoLifeAndTwentyOneBegun);
            Navigator navigator = Started(OwnerPast(21));
            AppScreen home = navigator.Screen;

            string unasked = CardOver(navigator);
            navigator.Play();
            string asked = CardOver(navigator);
            navigator.PlayTheLevelThatWaited();
            AppScreen meanwhile = navigator.Screen;
            _now += HalfAnHour;
            string onceOneIsBack = CardOver(navigator);
            navigator.PlayTheLevelThatWaited();

            Assert.Equal(("no card", "none, 30 minutes, an ad", "1, level 22"), (unasked, asked, onceOneIsBack));
            Assert.Same(home, meanwhile);
            Assert.Equal((22, "no card"), (Assert.IsType<AppScreen.Playing>(navigator.Screen).Index, CardOver(navigator)));
        }

        [Fact]
        public void The_cell_of_a_level_that_waits_opens_the_card_as_Play_does()
        {
            _books = MemoryLivesBooks.Keeping(NoLifeAndTwentyOneBegun);
            Navigator navigator = Started(OwnerPast(21));

            navigator.Play(LevelTwentyTwo);

            Assert.True(navigator.WaitsForALife(LevelTwentyTwo));
            Assert.IsType<AppScreen.Home>(navigator.Screen);
            Assert.Equal("none, 30 minutes, an ad", CardOver(navigator));
        }

        [Theory]
        [InlineData(0, "none, 30 minutes, an ad")]
        [InlineData(59, "none, 30 minutes, an ad")]
        [InlineData(60, "none, 29 minutes, an ad")]
        [InlineData(1739, "none, 2 minutes, an ad")]
        [InlineData(1740, "none, 1 minutes, an ad")]
        [InlineData(1799, "none, 1 minutes, an ad")]
        [InlineData(1800, "1, level 22")]
        [InlineData(5400, "3, level 22")]
        public void The_card_follows_the_clock_and_counts_a_begun_minute_whole(int secondsLater, string says)
        {
            _books = MemoryLivesBooks.Keeping(NoLifeAndTwentyOneBegun);
            Navigator navigator = Started(OwnerPast(21));
            navigator.Play();

            _now += secondsLater;

            Assert.Equal(says, CardOver(navigator));
        }

        [Fact]
        public void The_card_put_away_stays_away_until_the_player_asks_for_the_level_again()
        {
            _books = MemoryLivesBooks.Keeping(NoLifeAndTwentyOneBegun);
            Navigator navigator = Started(OwnerPast(21));
            navigator.Play();

            navigator.PutTheLivesCardAway();
            string putAway = CardOver(navigator);
            navigator.PlayTheLevelThatWaited();
            _now += HalfAnHour;
            navigator.PlayTheLevelThatWaited();
            AppScreen meanwhile = navigator.Screen;
            navigator.Play();

            Assert.Equal("no card", putAway);
            Assert.IsType<AppScreen.Home>(meanwhile);
            Assert.Equal(22, Assert.IsType<AppScreen.Playing>(navigator.Screen).Index);
        }

        [Fact]
        public void The_card_stays_when_the_home_screen_is_made_again_and_goes_with_it()
        {
            _books = MemoryLivesBooks.Keeping(NoLifeAndTwentyOneBegun);
            Navigator navigator = Started(OwnerPast(21));
            navigator.Play();
            AppScreen first = navigator.Screen;

            navigator.BackToList();
            AppScreen madeAgain = navigator.Screen;
            string afterIt = CardOver(navigator);
            navigator.ShowLevelList();
            navigator.ShowHome();

            Assert.NotSame(first, madeAgain);
            Assert.Equal("none, 30 minutes, an ad", afterIt);
            Assert.Equal("no card", CardOver(navigator));
        }

        [Fact]
        public void Cards_that_say_the_same_are_equal_and_no_others()
        {
            _books = MemoryLivesBooks.Keeping(NoLifeAndTwentyOneBegun);
            Navigator navigator = Started(OwnerPast(21));
            navigator.Play();

            Option<LivesCard> first = navigator.LivesCardNow();
            _now += 30;
            Option<LivesCard> inTheSameMinute = navigator.LivesCardNow();
            _now += 60;
            Option<LivesCard> aMinuteLater = navigator.LivesCardNow();
            _offers.AdsThisSession = new AdCount(2);
            Option<LivesCard> withoutAnAd = navigator.LivesCardNow();
            _now += HalfAnHour;
            Option<LivesCard> oneBack = navigator.LivesCardNow();
            _now += 60;
            Option<LivesCard> stillOne = navigator.LivesCardNow();
            _now += HalfAnHour;
            Option<LivesCard> twoBack = navigator.LivesCardNow();

            Assert.Equal(first, inTheSameMinute);
            Assert.Equal(first.GetHashCode(), inTheSameMinute.GetHashCode());
            Assert.Equal(oneBack, stillOne);
            Assert.Equal(oneBack.GetHashCode(), stillOne.GetHashCode());
            Option<LivesCard>[] different = { first, aMinuteLater, withoutAnAd, oneBack, twoBack };
            Assert.Equal(different.Length, different.Distinct().Count());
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
        public void With_no_life_Next_after_a_win_goes_home_with_the_card()
        {
            _books = MemoryLivesBooks.Keeping(NoLifeAndTwentyOneBegun);
            Navigator navigator = Started(OwnerPast(20));
            navigator.Play();
            LotPlays.WinAtPar(InPlay(navigator));

            (bool hasNext, bool played) = (navigator.HasNext, navigator.Next().HasValue);
            AppScreen shown = navigator.Screen;
            string card = CardOver(navigator);
            _now += HalfAnHour;
            navigator.PlayTheLevelThatWaited();

            Assert.Equal((true, false, "none, 30 minutes, an ad"), (hasNext, played, card));
            Assert.Equal(Option.Some(LevelTwentyTwo), Assert.IsType<AppScreen.Home>(shown).Next);
            Assert.Equal(22, Assert.IsType<AppScreen.Playing>(navigator.Screen).Index);
        }

        [Fact]
        public void The_card_is_about_the_level_after_the_win_even_when_home_s_next_is_another()
        {
            _books = MemoryLivesBooks.Keeping(NoLifeAndTwentyOneBegun);
            Navigator navigator = Started(OwnerPast(20).WithLevelWon(new LevelNumber(30), StarRating.One));
            navigator.Play(new LevelNumber(30));
            LotPlays.WinAtPar(InPlay(navigator));

            navigator.Next();
            _now += HalfAnHour;
            string card = CardOver(navigator);
            navigator.PlayTheLevelThatWaited();

            Assert.Equal("1, level 31", card);
            Assert.Equal(31, Assert.IsType<AppScreen.Playing>(navigator.Screen).Index);
        }

        [Fact]
        public void Next_on_a_level_opened_from_the_owner_s_list_waits_for_nothing()
        {
            _books = MemoryLivesBooks.Keeping(NoLifeAndTwentyOneBegun);
            Navigator navigator = Started(OwnerPast(20));
            navigator.Open(21);
            LotPlays.WinAtPar(InPlay(navigator));

            bool played = navigator.Next().HasValue;

            Assert.True(played);
            Assert.Equal((22, 0), (Assert.IsType<AppScreen.Playing>(navigator.Screen).Index, HeldBy(navigator)));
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
            navigator.Play();
            navigator.WatchForALife(() => { });
            bool offeredAgain = navigator.CanWatchForALife();
            string card = CardOver(navigator);
            navigator.PlayTheLevelThatWaited();

            Assert.True(offered);
            Assert.Equal(new[] { "ad Life Completed 0" }, _offers.Told);
            Assert.Equal((1, "1, level 22"), (HeldBy(navigator), card));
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
            Navigator navigator = Started(OwnerPast(21));

            navigator.Play();

            Assert.Equal(offered, navigator.CanWatchForALife());
            Assert.Equal(offered ? "none, 30 minutes, an ad" : "none, 30 minutes", CardOver(navigator));
        }

        /// <summary>The minutes stand beside their unit, which is printed large where they leave it the room of a digit.</summary>
        [Theory]
        [InlineData(10, false)]
        [InlineData(9, true)]
        public void The_card_prints_its_unit_large_beside_nine_minutes_and_not_beside_ten(int minutes, bool isLarge)
        {
            _books = MemoryLivesBooks.Keeping(NoLifeAndTwentyOneBegun);
            _now += HalfAnHour - (minutes * 60);
            Navigator navigator = Started(OwnerPast(21));

            navigator.Play();

            LivesCardPicture card = navigator.LivesCardNow().TryGet(out LivesCard? shown) ? LivesCardPicture.Of(shown) : throw new Xunit.Sdk.XunitException("No card is open.");
            Assert.Equal((DuelWords.Number(minutes), isLarge), (card.Figure, card.HasOneDigit));
        }

        [Fact]
        public void A_build_without_rewarded_ads_offers_none_for_a_life()
        {
            _books = MemoryLivesBooks.Keeping(NoLifeAndTwentyOneBegun);

            Assert.False(Started(OwnerPast(21), Option.None<IRewardedAds>()).CanWatchForALife());
            Assert.False(Started(OwnerPast(21), Option.Some<IRewardedAds>(new ScriptedRewardedAds { IsLoaded = false })).CanWatchForALife());
        }

        [Fact]
        public void An_ad_closed_before_its_reward_gives_no_life_and_counts_for_nothing()
        {
            _books = MemoryLivesBooks.Keeping(NoLifeAndTwentyOneBegun);
            var ads = new ScriptedRewardedAds();
            Navigator navigator = Started(OwnerPast(21), Option.Some<IRewardedAds>(ads));
            var lives = new List<int>();
            navigator.Play();

            navigator.WatchForALife(() => lives.Add(HeldBy(navigator)));
            int toldWhileItShows = lives.Count;
            ads.End(RewardedAdEnd.NotEarned);
            string card = CardOver(navigator);
            navigator.WatchForALife(() => lives.Add(HeldBy(navigator)));
            ads.End(RewardedAdEnd.Earned);

            Assert.Equal(0, toldWhileItShows);
            Assert.Equal("none, 30 minutes, an ad", card);
            Assert.Equal(new[] { 0, 1 }, lives);
            Assert.Equal(new[] { "ad Life Completed 0" }, _offers.Told);
        }

        [Fact]
        public void No_ad_shows_for_a_life_that_may_not_be_watched_for()
        {
            var ads = new ScriptedRewardedAds();
            Navigator navigator = Started(OwnerPast(21), Option.Some<IRewardedAds>(ads));
            int ended = 0;

            navigator.WatchForALife(() => ended++);

            Assert.False(navigator.CanWatchForALife());
            Assert.Equal((0, 1), (ads.Shown, ended));
            Assert.Empty(_offers.Told);
        }

        private Navigator Started(TestSave save) => Started(save, Option.Some<IRewardedAds>(new AdsWatchedAtOnce()));

        /// <summary>The navigator over this save and the phone's book of lives, whose every fail a spare can still win.</summary>
        private Navigator Started(TestSave save, Option<IRewardedAds> ads) => new(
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

        /// <summary>What the card of the lives says: "none, 25 minutes, an ad" while one may be offered, "2, level 22", or "no card".</summary>
        private static string CardOver(Navigator navigator) => navigator.LivesCardNow().TryGet(out LivesCard? card)
            ? card switch
            {
                LivesCard.NoneHeld none => "none, " + DuelWords.Number(none.MinutesToNext) + " minutes" + (none.OffersAnAd ? ", an ad" : string.Empty),
                LivesCard.SomeHeld some => DuelWords.Number(some.Held) + ", level " + DuelWords.Number(some.Level.Value),
                _ => throw new Xunit.Sdk.XunitException("Not a card of the lives."),
            }
            : "no card";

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
