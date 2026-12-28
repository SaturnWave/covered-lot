using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Ads;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Daily;
using CoveredLot.Core.Development;
using CoveredLot.Core.Lives;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Session;
using CoveredLot.Core.Shop;
using CoveredLot.Core.Testing;
using CoveredLot.Core.Tests.Support;
using PuzzleClient;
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
    /// The ads between levels through the navigator (K8, K24, Q32 to Q35, Q124), in the test build for the owner alone. One may
    /// come between a win and its card, from the level after level 20 on, a level won again included, once a win and only while
    /// the level is on screen. None follows a fail, a level given up, the Example, the Daily Lot or a duel, and a rewarded ad
    /// or a purchase holds them back. The ad network begins once ads are near, and its form comes on the home page alone.
    /// </summary>
    public sealed class NavigatorAdsTests
    {
        private const long Minute = 60;

        private const long Week = 7 * 24 * 60 * Minute;

        /// <summary>2026-12-23 12:00 UTC.</summary>
        private const long Noon = 1_798_027_200;

        private static readonly OwnerCode TestOwner = new(OwnerCode.Sha256Of("TESTOWNER2345678"));

        private static readonly TesterCode FormBCode =
            TesterCode.Parse("K7Q2MU").TryGet(out TesterCode? code) ? code : throw new Xunit.Sdk.XunitException("no code");

        private static readonly OfferFacts SpareCanStillWin = new(new NearMiss.Yes(new MoveCount(3)), RewindReach.Winnable, new MoveCount(2));

        private readonly RecordingOfferBook _offers = new();

        private readonly ScriptedAds _ads = new();

        private readonly SampleAdConsent _consent = new();

        private readonly ScriptedRewardedAds _rewarded = new();

        /// <summary>The book of a phone the game started on long ago, with no ad since.</summary>
        private readonly MemoryAdBooks _books = MemoryAdBooks.Keeping("\"firstLaunch\":1700000000");

        private long _now = Noon;

        [Fact]
        public void The_first_ad_follows_the_level_after_level_20_at_the_earliest()
        {
            Navigator navigator = Started(OwnerPast(19));
            navigator.Play();

            LotPlays.WinAtPar(InPlay(navigator));
            bool afterLevelTwenty = navigator.AdComesNext;
            _ = navigator.Next();
            bool asTheNextBegins = navigator.AdComesNext;
            LotPlays.WinAtPar(InPlay(navigator));

            Assert.Equal((false, false, true), (afterLevelTwenty, asTheNextBegins, navigator.AdComesNext));
            Assert.Equal(21, Assert.IsType<AppScreen.Playing>(navigator.Screen).Index);
        }

        [Fact]
        public void One_ad_shows_after_a_win_and_the_game_hears_when_it_is_over()
        {
            Navigator navigator = Started(OwnerPast(20));
            navigator.Play();
            LotPlays.WinAtPar(InPlay(navigator));
            int over = 0;

            navigator.ShowTheAd(() => over++);
            (int overMeanwhile, bool another) = (over, navigator.AdComesNext);
            _ads.Close();
            navigator.ShowTheAd(() => over += 10);

            Assert.Equal((0, false, 11), (overMeanwhile, another, over));
            Assert.Equal(1, _ads.Shown);
        }

        [Fact]
        public void The_play_data_hears_of_each_ad_the_level_it_followed_and_the_counts_that_let_it_come()
        {
            Navigator navigator = Started(OwnerPast(20));
            ShowOneAfterAWin(navigator);
            _now += 60 * Minute;
            _ = (WinAgain(navigator, 5), WinAgain(navigator, 6));
            navigator.Play(new LevelNumber(12));
            LotPlays.WinAtPar(InPlay(navigator));
            _now += 2;
            navigator.ShowTheAd(() => { });

            Assert.Equal(new[] { IdOf(4), IdOf(12) }, _offers.AdsBetweenLevels.Select(ad => ad.Won));
            Assert.Equal(new[] { Noon, Noon + (60 * Minute) + 2 }, _offers.AdsBetweenLevels.Select(ad => ad.At.UnixSeconds));
            Assert.Equal(new[] { 0, 1 }, _offers.AdsBetweenLevels.Select(ad => ad.Caps.InterstitialsThisUtcDay.Value));
            Assert.False(_offers.AdsBetweenLevels[0].Caps.LastInterstitial.HasValue);
            Assert.Equal(Option.Some(new SinceLastInterstitial(new Duration(60 * Minute), new WonLevelCount(3))), _offers.AdsBetweenLevels[1].Caps.LastInterstitial);
        }

        [Fact]
        public void The_play_data_hears_nothing_of_an_ad_that_does_not_open()
        {
            Navigator navigator = Started(OwnerPast(20));
            _ads.Opens = false;

            ShowOneAfterAWin(navigator);

            Assert.Equal(1, _ads.Shown);
            Assert.Empty(_offers.AdsBetweenLevels);
        }

        [Fact]
        public void The_next_ad_comes_three_won_levels_later_and_levels_won_again_count()
        {
            Navigator navigator = Started(OwnerPast(20));
            ShowOneAfterAWin(navigator);
            _now += 60 * Minute;

            bool[] afterEach = { WinAgain(navigator, 4), WinAgain(navigator, 4), WinAgain(navigator, 12) };

            Assert.Equal(new[] { false, false, true }, afterEach);
        }

        [Fact]
        public void None_comes_while_no_ad_is_loaded()
        {
            Navigator navigator = Started(OwnerPast(20));
            _ads.IsLoaded = false;
            navigator.Play();
            LotPlays.WinAtPar(InPlay(navigator));
            int over = 0;

            bool comes = navigator.AdComesNext;
            navigator.ShowTheAd(() => over++);

            Assert.Equal((false, 1, 0), (comes, over, _ads.Shown));
        }

        [Fact]
        public void None_follows_a_fail_a_level_given_up_or_the_Example()
        {
            Navigator navigator = Started(OwnerPast(20));

            navigator.Play();
            LotPlays.Lose(InPlay(navigator));
            bool afterAFail = navigator.AdComesNext;
            navigator.Again();
            bool givenUp = navigator.Concede();
            bool afterGivingUp = navigator.AdComesNext;
            navigator.Open(0);
            LotPlays.WinAtPar(InPlay(navigator));

            Assert.True(givenUp);
            Assert.Equal((false, false, false), (afterAFail, afterGivingUp, navigator.AdComesNext));
            Assert.Empty(_books.Written);
        }

        [Fact]
        public void A_player_who_leaves_the_level_before_its_card_has_none()
        {
            Navigator navigator = Started(OwnerPast(20));

            navigator.Play();
            LotPlays.WinAtPar(InPlay(navigator));
            navigator.BackToList();
            bool afterLeaving = navigator.AdComesNext;
            navigator.Play();
            LotPlays.WinAtPar(InPlay(navigator));
            navigator.Again();

            Assert.Equal((false, false), (afterLeaving, navigator.AdComesNext));
        }

        /// <summary>
        /// The Daily Lot and the duels are competitive (Q35): no ad follows them, and winning one is not among the three levels
        /// between two ads.
        /// </summary>
        [Fact]
        public void None_follows_the_Daily_Lot_or_a_duel_and_neither_counts()
        {
            DateTimeOffset noon = DateTimeOffset.FromUnixTimeSeconds(Noon);
            var dailyServer = new ModuleDailyServer(noon);
            dailyServer.Pool("2026-12-23", PoolBoards.Board(1));
            var daily = new DailyDesk(new MemoryDailyBooks(), dailyServer, Now, new ManualClock(0));
            Navigator navigator = Started(
                OwnerPast(20), Desks.None.With(daily).With(DuelNavigators.DeskOver(new ModuleDuelServer(noon, PoolBoards.Boards(6)), new MemoryDuelBooks())));

            navigator.ShowDaily();
            navigator.PlayDaily();
            LotPlays.WinAtPar(AnyInPlay(navigator));
            bool afterTheDaily = navigator.AdComesNext;
            navigator.LeaveTheTry();
            navigator.LeaveDaily();
            navigator.ShowDuels();
            navigator.StartDuel();
            LotPlays.WinAtPar(AnyInPlay(navigator));
            bool afterTheDuel = navigator.AdComesNext;

            Assert.Equal((false, false), (afterTheDaily, afterTheDuel));
            Assert.Empty(_books.Written);
        }

        [Fact]
        public void A_rewarded_ad_on_the_fail_screen_holds_them_back_for_five_minutes()
        {
            Navigator navigator = Started(OwnerPast(20));
            navigator.Play();
            LotPlays.Lose(InPlay(navigator));
            navigator.FailCardShown();

            var wentOn = new List<bool>();
            navigator.WatchTheAd(wentOn.Add);
            _rewarded.End(RewardedAdEnd.Earned);
            navigator.BackToList();
            _now += (5 * Minute) - 1;
            bool tooSoon = WinAgain(navigator, 4);
            _now += 1;

            Assert.Equal(new[] { true }, wentOn);
            Assert.Contains("ad Spare Completed 1", _offers.Told);
            Assert.Equal((false, true), (tooSoon, WinAgain(navigator, 4)));
        }

        [Fact]
        public void An_ad_for_a_life_holds_them_back_too()
        {
            var lives = new LivesDesk(MemoryLivesBooks.Keeping("\"held\":0,\"nextAt\":1798029000,\"begun\":\"greybox-jam-1-a-0020\""), Now);
            Navigator navigator = Started(OwnerPast(20), Desks.None.With(lives));

            navigator.WatchForALife(() => { });
            _rewarded.End(RewardedAdEnd.Earned);
            bool atOnce = WinAgain(navigator, 4);
            _now += 5 * Minute;

            Assert.Equal((false, true), (atOnce, WinAgain(navigator, 4)));
        }

        [Fact]
        public void Three_rewarded_ads_end_them_for_the_day()
        {
            Navigator navigator = Started(OwnerPast(20));

            _offers.AdsThisUtcDay = new AdCount(2);
            bool afterTwo = WinAgain(navigator, 4);
            _offers.AdsThisUtcDay = new AdCount(3);

            Assert.Equal((true, false), (afterTwo, WinAgain(navigator, 4)));
        }

        [Fact]
        public void A_purchase_holds_them_back_for_a_week()
        {
            Navigator navigator = StartedWithTheShop();

            BuyInTheShop(navigator, StoreProduct.SmallGold);
            _now += Week - 1;
            bool withinTheWeek = WinAgain(navigator, 4);
            _now += 1;

            Assert.Equal((false, true), (withinTheWeek, WinAgain(navigator, 4)));
        }

        [Theory]
        [InlineData(StoreProduct.RemoveAds)]
        [InlineData(StoreProduct.MediumGold)]
        public void Remove_Ads_or_its_price_in_other_things_ends_them(StoreProduct product)
        {
            Navigator navigator = StartedWithTheShop();

            BuyInTheShop(navigator, product);
            _now += 10 * Week;

            Assert.False(WinAgain(navigator, 4));
        }

        [Fact]
        public void The_network_hears_nothing_of_the_game_until_Level_12_begins_and_then_loads_an_ad_to_choose()
        {
            Navigator navigator = Started(StorePlayerAt(11));
            navigator.ComesToTheFront();
            navigator.Play();
            LotPlays.WinAtPar(InPlay(navigator));
            (bool HasBegun, int Chosen, int BetweenLevels) before = (_consent.HasBegun, _rewarded.Wanted, _ads.Wanted);

            _ = navigator.Next();

            Assert.Equal((false, 0, 0), before);
            Assert.Equal((true, 1, 0), (_consent.HasBegun, _rewarded.Wanted, _ads.Wanted));
        }

        [Fact]
        public void From_Level_12_on_and_for_the_owner_the_network_begins_as_the_game_starts()
        {
            Started(StorePlayerAt(12)).ComesToTheFront();
            (bool HasBegun, int Chosen, int BetweenLevels) forThePlayer = (_consent.HasBegun, _rewarded.Wanted, _ads.Wanted);
            Started(OwnerPast(0)).ComesToTheFront();

            Assert.Equal((true, 1, 0), forThePlayer);
            Assert.Equal((2, 0), (_rewarded.Wanted, _ads.Wanted));
        }

        [Fact]
        public void One_between_levels_is_loaded_ahead_once_the_player_is_past_Level_20()
        {
            Navigator navigator = Started(OwnerPast(19));
            navigator.ComesToTheFront();
            navigator.Play();
            LotPlays.WinAtPar(InPlay(navigator));
            int withinTheOnboarding = _ads.Wanted;

            _ = navigator.Next();

            Assert.Equal((0, 1), (withinTheOnboarding, _ads.Wanted));
        }

        [Fact]
        public void After_a_chosen_ad_the_next_one_is_loaded_and_one_that_is_never_to_come_is_not()
        {
            Navigator navigator = StartedWithTheShop();
            BuyInTheShop(navigator, StoreProduct.RemoveAds);
            navigator.Play();
            LotPlays.Lose(InPlay(navigator));
            navigator.FailCardShown();
            int beforeTheAd = _rewarded.Wanted;

            navigator.WatchTheAd(_ => { });
            _rewarded.End(RewardedAdEnd.Earned);

            Assert.Equal((1, 2), (beforeTheAd, _rewarded.Wanted));
            Assert.Equal(0, _ads.Wanted);
        }

        [Fact]
        public void The_network_s_form_comes_on_the_home_page_alone_and_once_a_start()
        {
            Navigator navigator = Started(OwnerPast(20), Desks.None.With(new LivesDesk(MemoryLivesBooks.Keeping("\"held\":0,\"nextAt\":1798029000"), Now)));
            bool beforeItIsDue = navigator.AdFormComesNow;
            _consent.FormIsDue = true;
            bool atHome = navigator.AdFormComesNow;
            navigator.Play();
            bool underTheLivesCard = navigator.AdFormComesNow;
            navigator.ShowTheAdForm();
            int shownUnderIt = _consent.FormsShown;
            navigator.PutTheLivesCardAway();
            navigator.Play(new LevelNumber(4));
            bool inALevel = navigator.AdFormComesNow;
            navigator.BackToList();

            navigator.ShowTheAdForm();
            navigator.ShowTheAdForm();

            Assert.Equal((false, true, false, 0, false), (beforeItIsDue, atHome, underTheLivesCard, shownUnderIt, inALevel));
            Assert.IsType<AppScreen.Home>(navigator.Screen);
            Assert.Equal(1, _consent.FormsShown);
            Assert.False(navigator.AdFormComesNow);
        }

        [Fact]
        public void The_network_s_options_open_while_it_has_some()
        {
            Navigator navigator = Started(OwnerPast(20));
            navigator.ShowTheAdOptions();
            (bool HasSome, int Shown) without = (navigator.HasAdOptions, _consent.OptionsShown);
            _consent.HasOptions = true;

            navigator.ShowTheAdOptions();

            Assert.Equal((false, 0), without);
            Assert.Equal((true, 1), (navigator.HasAdOptions, _consent.OptionsShown));
        }

        [Fact]
        public void A_tester_and_a_game_without_the_desk_are_asked_nothing()
        {
            _consent.FormIsDue = true;
            _consent.HasOptions = true;
            Navigator tester = Started(TestSave.Of(new TestPlayer.Tester(FormBCode), new LevelNumber(21)).WithFirstGameOver());
            var withoutTheDesk = new Navigator(new MemorySaves(OwnerPast(20)), new RecordingCatalogues().Load, TestOwner);

            foreach (Navigator navigator in new[] { tester, withoutTheDesk })
            {
                navigator.ComesToTheFront();
                navigator.ShowTheAdForm();
                navigator.ShowTheAdOptions();

                Assert.Equal((false, false), (navigator.AdFormComesNow, navigator.HasAdOptions));
            }

            Assert.Equal((false, 0, 0), (_consent.HasBegun, _consent.FormsShown, _consent.OptionsShown));
            Assert.Equal(0, _rewarded.Wanted);
        }

        [Fact]
        public void A_tester_and_a_game_without_the_desk_have_no_ads()
        {
            TestSave testersSave = TestSave.Of(new TestPlayer.Tester(FormBCode), new LevelNumber(21)).WithFirstGameOver().WithLevelWon(new LevelNumber(20), StarRating.Three);
            Navigator tester = Started(testersSave);
            var withoutTheDesk = new Navigator(new MemorySaves(OwnerPast(20)), new RecordingCatalogues().Load, TestOwner);

            foreach (Navigator navigator in new[] { tester, withoutTheDesk })
            {
                navigator.Play();
                LotPlays.WinAtPar(InPlay(navigator));
                int over = 0;
                navigator.ShowTheAd(() => over++);

                Assert.Equal((false, 1), (navigator.AdComesNext, over));
            }

            Assert.Equal(0, _ads.Shown);
            Assert.Empty(_books.Written);
        }

        private UtcInstant Now() => new(_now);

        private Navigator Started(TestSave save) => Started(save, Desks.None);

        /// <summary>The navigator over this save, with the ads between levels beside these desks, whose every fail a spare can still win.</summary>
        private Navigator Started(TestSave save, Desks others) => new(
            new MemorySaves(save),
            new RecordingCatalogues().Load,
            TestOwner,
            new ManualClock(0),
            new RecordingAttemptLog(),
            _offers,
            new FixedAnalyst(SpareCanStillWin),
            others.With(new AdDesk(_books, _ads, _consent, Now)),
            Option.Some<IRewardedAds>(_rewarded));

        private Navigator StartedWithTheShop() =>
            Started(OwnerPast(20), Desks.None.With(new ShopDesk(new MemoryShopBooks(), new ScriptedStore(), Now)));

        private static TestSave StorePlayerAt(int next) => TestSave.Of(new TestPlayer.StorePlayer(), new LevelNumber(next)).WithFirstGameOver();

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

        /// <summary>Wins a level the player has passed, from the home and back. Whether an ad may come before its card.</summary>
        private static bool WinAgain(Navigator navigator, int level)
        {
            navigator.Play(new LevelNumber(level));
            LotPlays.WinAtPar(InPlay(navigator));
            bool comes = navigator.AdComesNext;
            navigator.BackToList();
            return comes;
        }

        private void ShowOneAfterAWin(Navigator navigator)
        {
            navigator.Play(new LevelNumber(4));
            LotPlays.WinAtPar(InPlay(navigator));
            navigator.ShowTheAd(() => { });
            _ads.Close();
            navigator.BackToList();
        }

        private static void BuyInTheShop(Navigator navigator, StoreProduct product)
        {
            navigator.ShowShop();
            navigator.Buy(product);
            navigator.LeaveShop();
        }

        /// <summary>The id of the level of form A at this number.</summary>
        private static LevelId IdOf(int level) => ShippedCatalogue.Listed()[level - 1].Presentation.Level;

        private static GameSession InPlay(Navigator navigator) => Assert.IsType<AppScreen.Playing>(navigator.Screen).Session;

        /// <summary>The attempt in play, a level's, the Daily Lot's or a duel's.</summary>
        private static GameSession AnyInPlay(Navigator navigator) =>
            navigator.Screen.SessionInPlay.TryGet(out GameSession? session) ? session : throw new Xunit.Sdk.XunitException("No lot is in play.");
    }
}
