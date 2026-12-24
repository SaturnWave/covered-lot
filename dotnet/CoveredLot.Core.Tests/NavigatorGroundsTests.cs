using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Daily;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Session;
using CoveredLot.Core.Shop;
using CoveredLot.Core.Testing;
using CoveredLot.Core.Tests.Support;
using PuzzleCore;
using PuzzleMeta;
using SharedClient;
using Xunit;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The grounds that the Daily Lot gives for 7, 30, 100 and 365 days solved (Q103, Q222), on their way from the day that
    /// earns one to the player's lots. The day that brings the total to one of them gives its ground for good; a card shows it
    /// once, before the day's page, and offers to use it at once. The shop has all four on its shelf while the Daily Lot is
    /// open to the player, theirs or not, and a page of its own for each, which counts the days and leads to the Daily Lot.
    /// Whoever solved those days before there were grounds finds them in the shop.
    /// </summary>
    public sealed class NavigatorGroundsTests
    {
        private const string TodayKey = "2026-12-17";

        /// <summary>What a day solved with three stars gives, whatever its total brings.</summary>
        private const int ForTheDay = 30;

        private static readonly OwnerCode TestOwner = new(OwnerCode.Sha256Of("TESTOWNER2345678"));
        private static readonly DateTimeOffset Noon = new(2026, 12, 17, 12, 0, 0, TimeSpan.Zero);

        private readonly ModuleDailyServer _server = new(Noon);
        private readonly MemoryShopBooks _shopBooks = new();
        private readonly MemoryDailyBooks _dailyBooks = new();
        private readonly ScriptedStore _store = new();
        private readonly List<string> _told = new();
        private int _changes;

        public NavigatorGroundsTests() => _server.Pool(TodayKey, PoolBoards.WithACover());

        [Theory]
        [InlineData(7, LotSkin.Cobble, 100)]
        [InlineData(30, LotSkin.Timber, 300)]
        [InlineData(100, LotSkin.Marble, 1000)]
        [InlineData(365, LotSkin.Brass, 3650)]
        public void The_day_that_reaches_a_total_gives_its_ground_and_the_card_comes_before_the_day_s_page(int total, LotSkin ground, int gold)
        {
            Navigator navigator = SolvedBefore(total - 1);

            SolveToday(navigator);

            Assert.Contains("gold Daily " + DuelWords.Number(gold + ForTheDay), string.Join(", ", _told), StringComparison.Ordinal);
            Assert.Equal(Option.Some(ground), _shopBooks.Written[^1].Prize);
            navigator.LeaveTheTry();
            AppScreen.DailyPrize card = Assert.IsType<AppScreen.DailyPrize>(navigator.Screen);
            Assert.Equal((total, ground, LotSkin.Concrete), (card.Reward.DaysSolved, card.Reward.Ground, card.InUse));
            Assert.Equal(LotSkin.Concrete, navigator.SkinInUse);

            navigator.LeavePrize();

            Assert.Equal(card.Day, Assert.IsType<AppScreen.Daily>(navigator.Screen).Page.Day);
            Assert.Equal(LotSkin.Concrete, navigator.SkinInUse);
            Assert.Equal(SkinHold.Theirs, OnTheShelf(FromTheDay(navigator), ground));
        }

        [Fact]
        public void The_card_puts_the_ground_in_use_and_leads_to_the_day_s_page()
        {
            Navigator navigator = SolvedBefore(6);
            SolveToday(navigator);
            navigator.LeaveTheTry();

            navigator.UsePrize();

            Assert.IsType<AppScreen.Daily>(navigator.Screen);
            Assert.Equal(LotSkin.Cobble, navigator.SkinInUse);
            Assert.Equal((LotSkin.Cobble, false), (_shopBooks.Written[^1].InUse, _shopBooks.Written[^1].Prize.HasValue));
            navigator.LeaveDaily();
            navigator.ShowDaily();
            Assert.IsType<AppScreen.Daily>(navigator.Screen);
        }

        [Fact]
        public void A_total_that_gives_nothing_shows_no_card()
        {
            Navigator navigator = SolvedBefore(7);

            SolveToday(navigator);
            navigator.LeaveTheTry();

            Assert.IsType<AppScreen.Daily>(navigator.Screen);
        }

        [Fact]
        public void A_day_that_is_not_solved_gives_nothing_until_a_later_try_solves_it()
        {
            Navigator navigator = SolvedBefore(6);
            LotPlays.Lose(Begun(navigator));
            navigator.LeaveTheTry();
            Assert.IsType<AppScreen.Daily>(navigator.Screen);

            navigator.PlayDaily();
            LotPlays.WinWith(StarRating.One, InPlay(navigator));
            navigator.LeaveTheTry();
            Assert.Equal(LotSkin.Cobble, Assert.IsType<AppScreen.DailyPrize>(navigator.Screen).Reward.Ground);
            navigator.LeavePrize();
            navigator.PlayDaily();
            LotPlays.WinAtPar(InPlay(navigator));
            navigator.LeaveTheTry();

            Assert.IsType<AppScreen.Daily>(navigator.Screen);
        }

        [Fact]
        public void A_card_the_player_has_not_answered_waits_for_them_after_a_restart()
        {
            Navigator before = SolvedBefore(6);
            SolveToday(before);

            Navigator navigator = Started();
            navigator.ShowDaily();
            Assert.IsType<AppScreen.DailyPrize>(navigator.Screen);
            navigator.LeavePrize();
            Navigator later = Started();
            later.ShowDaily();

            Assert.IsType<AppScreen.Daily>(later.Screen);
        }

        [Fact]
        public void A_ground_put_in_use_from_the_shop_needs_no_card_any_more()
        {
            SolveToday(SolvedBefore(6));
            Navigator navigator = Started();
            navigator.ShowShop();

            navigator.ChooseSkin(LotSkin.Cobble);

            Assert.Equal((LotSkin.Cobble, SkinHold.InUse), (navigator.SkinInUse, OnTheShelf(navigator, LotSkin.Cobble)));
            navigator.LeaveShop();
            navigator.ShowDaily();
            Assert.IsType<AppScreen.Daily>(navigator.Screen);
        }

        [Fact]
        public void Another_skin_put_in_use_leaves_the_card_to_come()
        {
            SolveToday(SolvedBefore(6));
            Navigator navigator = Started();
            navigator.ShowShop();
            navigator.ChooseSkin(LotSkin.Brick);
            navigator.GetSkin();
            navigator.LeaveShop();
            navigator.LeaveShop();

            navigator.ShowDaily();

            Assert.Equal(LotSkin.Brick, Assert.IsType<AppScreen.DailyPrize>(navigator.Screen).InUse);
        }

        [Fact]
        public void Days_solved_before_there_were_grounds_give_theirs_in_the_shop_without_a_card()
        {
            Navigator navigator = SolvedBefore(120);

            navigator.ShowShop();

            Assert.Equal(
                new[] { SkinHold.Theirs, SkinHold.Theirs, SkinHold.Theirs, SkinHold.ForDays },
                new[] { LotSkin.Cobble, LotSkin.Timber, LotSkin.Marble, LotSkin.Brass }.Select(ground => OnTheShelf(navigator, ground)));
            Assert.Equal(new[] { LotSkin.Cobble, LotSkin.Timber, LotSkin.Marble }, Assert.Single(_shopBooks.Written).Earned);
            navigator.LeaveShop();
            navigator.ShowDaily();
            Assert.IsType<AppScreen.Daily>(navigator.Screen);
        }

        [Fact]
        public void The_day_that_gives_a_ground_gives_those_of_the_totals_before_it_too()
        {
            Navigator navigator = SolvedBefore(99);

            SolveToday(navigator);

            ShopBook book = _shopBooks.Written[^1];
            Assert.Equal(new[] { LotSkin.Cobble, LotSkin.Timber, LotSkin.Marble }, book.Earned);
            Assert.Equal(Option.Some(LotSkin.Marble), book.Prize);
        }

        /// <summary>The days are kept apart from the shop: a phone that lost some of them counts up to a ground's total once more.</summary>
        [Fact]
        public void A_ground_that_is_the_player_s_already_is_not_given_again()
        {
            SolvedBefore(7).ShowShop();
            Navigator navigator = SolvedBefore(6);

            SolveToday(navigator);
            navigator.LeaveTheTry();

            Assert.IsType<AppScreen.Daily>(navigator.Screen);
            Assert.Equal(new[] { LotSkin.Cobble }, Assert.Single(_shopBooks.Written).Earned);
        }

        [Fact]
        public void A_card_to_come_waits_while_days_from_before_give_their_grounds_too()
        {
            SolveToday(SolvedBefore(6));
            Navigator navigator = SolvedBefore(40);

            navigator.ShowShop();

            ShopBook book = _shopBooks.Written[^1];
            Assert.Equal(new[] { LotSkin.Cobble, LotSkin.Timber }, book.Earned);
            Assert.Equal(Option.Some(LotSkin.Cobble), book.Prize);
        }

        [Fact]
        public void A_card_to_come_waits_while_the_player_buys_gold()
        {
            SolveToday(SolvedBefore(6));
            Navigator navigator = Started();
            navigator.ShowShop();

            navigator.Buy(StoreProduct.SmallGold);

            Assert.True(_shopBooks.Written[^1].Spending.LastPurchase.HasValue, "Nothing was bought.");
            Assert.Equal(Option.Some(LotSkin.Cobble), _shopBooks.Written[^1].Prize);
        }

        [Fact]
        public void A_visit_to_the_shop_that_gives_nothing_new_writes_nothing()
        {
            _store.IsSilent = true;
            Navigator navigator = SolvedBefore(23);
            navigator.ShowShop();
            navigator.LeaveShop();
            int written = _shopBooks.Written.Count;

            navigator.ShowShop();

            Assert.Equal((1, 1), (written, _shopBooks.Written.Count));
        }

        [Fact]
        public void While_the_store_s_window_is_open_no_ground_is_looked_at()
        {
            Navigator navigator = SolvedBefore(23);
            navigator.ShowShop();
            _store.HoldsAnswers = true;
            navigator.Buy(StoreProduct.SmallGold);
            AppScreen waiting = navigator.Screen;

            navigator.LookAtGround(LotSkin.Cobble);

            Assert.Same(waiting, navigator.Screen);
        }

        [Fact]
        public void The_shop_has_no_shelf_while_the_Daily_Lot_is_not_open_to_the_player()
        {
            Navigator before = StartedAs(OwnerWith(wonUpTo: 19));
            before.ShowShop();
            Navigator without = StartedAs(OwnerWith(wonUpTo: 20), withDaily: false);
            without.ShowShop();

            Assert.All(new[] { before, without }, navigator =>
            {
                AppScreen shop = navigator.Screen;
                Assert.False(Assert.IsType<AppScreen.Shop>(shop).Page.Grounds.HasValue);
                navigator.LookAtGround(LotSkin.Cobble);
                Assert.Same(shop, navigator.Screen);
            });
        }

        [Fact]
        public void A_ground_is_looked_at_on_its_own_page_whose_way_back_leads_to_the_shop()
        {
            Navigator navigator = SolvedBefore(23);
            navigator.ShowShop();

            navigator.LookAtGround(LotSkin.Timber);

            AppScreen.GroundInShop look = Assert.IsType<AppScreen.GroundInShop>(navigator.Screen);
            Assert.Equal((LotSkin.Timber, 30, 23, SkinHold.ForDays), (look.Reward.Ground, look.Reward.DaysSolved, look.DaysSolved, look.Hold));
            navigator.UseGround();
            navigator.LookAtGround(LotSkin.Cobble);
            Assert.Same(look, navigator.Screen);
            navigator.LeaveShop();
            Assert.IsType<AppScreen.Shop>(navigator.Screen);
            navigator.LeaveShop();
            Assert.IsType<AppScreen.Home>(navigator.Screen);
        }

        [Fact]
        public void A_ground_of_the_player_s_is_put_in_use_on_its_page()
        {
            Navigator navigator = SolvedBefore(23);
            navigator.ShowShop();
            navigator.LookAtGround(LotSkin.Cobble);
            Assert.Equal(SkinHold.Theirs, Assert.IsType<AppScreen.GroundInShop>(navigator.Screen).Hold);

            navigator.UseGround();

            AppScreen.GroundInShop look = Assert.IsType<AppScreen.GroundInShop>(navigator.Screen);
            Assert.Equal((SkinHold.InUse, LotSkin.Cobble), (look.Hold, navigator.SkinInUse));
            navigator.UseGround();
            Assert.Same(look, navigator.Screen);
            navigator.LeaveShop();
            Assert.Equal((SkinHold.InUse, SkinHold.Theirs), (OnTheShelf(navigator, LotSkin.Cobble), OnTheShelf(navigator, LotSkin.Concrete)));
        }

        [Fact]
        public void A_ground_that_takes_more_days_is_not_put_in_use_from_the_shelf()
        {
            Navigator navigator = SolvedBefore(23);
            navigator.ShowShop();
            AppScreen shop = navigator.Screen;

            navigator.ChooseSkin(LotSkin.Timber);
            navigator.LookAtGround(LotSkin.Brick);

            Assert.Same(shop, navigator.Screen);
            Assert.Equal(LotSkin.Concrete, navigator.SkinInUse);
        }

        [Fact]
        public void The_plate_on_a_ground_s_page_leads_to_the_Daily_Lot_and_the_shop_has_been_seen()
        {
            Navigator navigator = SolvedBefore(23);
            Assert.True(PlateOf(navigator).IsNew);
            navigator.ShowShop();
            navigator.LookAtGround(LotSkin.Timber);

            navigator.ShowDaily();

            Assert.IsType<AppScreen.Daily>(navigator.Screen);
            navigator.LeaveDaily();
            Assert.False(PlateOf(navigator).IsNew);
        }

        [Fact]
        public void On_the_shop_s_page_itself_and_on_a_skin_s_the_Daily_Lot_is_not_shown()
        {
            Navigator navigator = SolvedBefore(23);
            navigator.ShowShop();
            AppScreen shop = navigator.Screen;
            navigator.ShowDaily();
            Assert.Same(shop, navigator.Screen);

            navigator.ChooseSkin(LotSkin.Brick);
            AppScreen skin = navigator.Screen;
            navigator.ShowDaily();
            Assert.Same(skin, navigator.Screen);
        }

        [Fact]
        public void The_store_s_answer_makes_a_ground_s_page_anew()
        {
            _store.HoldsAnswers = true;
            Navigator navigator = SolvedBefore(23);
            navigator.ShowShop();
            navigator.LookAtGround(LotSkin.Timber);
            _changes = 0;

            _store.LetOneAnswerCome();

            AppScreen.GroundInShop look = Assert.IsType<AppScreen.GroundInShop>(navigator.Screen);
            Assert.Equal((LotSkin.Timber, 1), (look.Reward.Ground, _changes));
            Assert.IsType<MoneyGoods.OnSale>(look.Page.MoneyGoods);
        }

        [Fact]
        public void Away_from_their_screens_the_grounds_change_nothing()
        {
            Navigator navigator = SolvedBefore(23);
            AppScreen home = navigator.Screen;

            navigator.LookAtGround(LotSkin.Cobble);
            navigator.UseGround();
            navigator.UsePrize();
            navigator.LeavePrize();

            Assert.Same(home, navigator.Screen);
            Assert.Empty(_shopBooks.Written);
        }

        /// <summary>The card belongs to the shop's book: without a shop, as for a tester, the day's page comes at once.</summary>
        [Fact]
        public void Without_a_shop_there_are_no_grounds()
        {
            _dailyBooks.Kept = Option.Some(KeptDailyBooks.Days(FirstOf(6), new string('5', 6)).ToString());
            Navigator navigator = StartedAs(OwnerWith(wonUpTo: 20), withShop: false);

            SolveToday(navigator);
            navigator.LeaveTheTry();

            Assert.IsType<AppScreen.Daily>(navigator.Screen);
        }

        /// <summary>The owner at home with this many days solved in a row up to yesterday, today's lot still to be played.</summary>
        private Navigator SolvedBefore(int days)
        {
            _dailyBooks.Kept = Option.Some(KeptDailyBooks.Days(FirstOf(days), new string('5', days)).ToString());
            return Started();
        }

        private static string FirstOf(int days) => Noon.AddDays(-days).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);

        private static void SolveToday(Navigator navigator) => LotPlays.WinAtPar(Begun(navigator));

        /// <summary>The session of the day's first try, begun from the home.</summary>
        private static GameSession Begun(Navigator navigator)
        {
            navigator.ShowDaily();
            navigator.PlayDaily();
            return InPlay(navigator);
        }

        private static GameSession InPlay(Navigator navigator) =>
            navigator.Screen.SessionInPlay.TryGet(out GameSession? session) ? session : throw new XunitException("No lot is in play.");

        /// <summary>The player's shop, on a visit from the day's page.</summary>
        private static Navigator FromTheDay(Navigator navigator)
        {
            navigator.LeaveDaily();
            navigator.ShowShop();
            return navigator;
        }

        private static SkinHold OnTheShelf(Navigator navigator, LotSkin skin) =>
            Assert.IsType<AppScreen.Shop>(navigator.Screen).Page.HoldOf(skin).TryGet(out SkinHold hold) ? hold : throw new XunitException(skin + " is not in the shop.");

        private static ShopInShort PlateOf(Navigator navigator) =>
            Assert.IsType<AppScreen.Home>(navigator.Screen).ShopPlate.TryGet(out ShopInShort? plate) ? plate : throw new XunitException("Home has no gold plate.");

        private static TestSave OwnerWith(int wonUpTo)
        {
            TestSave save = TestSave.Start(new TestPlayer.Owner(TestForm.A)).WithGold(new Gold(2450));
            return Enumerable.Range(1, wonUpTo).Aggregate(save, (won, level) => won.WithLevelWon(new LevelNumber(level), StarRating.Three));
        }

        /// <summary>The owner's navigator of a game just started, over the books kept so far.</summary>
        private Navigator Started() => StartedAs(OwnerWith(wonUpTo: 20));

        private Navigator StartedAs(TestSave save, bool withDaily = true, bool withShop = true)
        {
            Desks desks = Desks.None;
            if (withDaily)
            {
                desks = desks.With(new DailyDesk(_dailyBooks, _server, () => new UtcInstant(Noon.ToUnixTimeSeconds()), new ManualClock(0)));
            }

            if (withShop)
            {
                desks = desks.With(new ShopDesk(_shopBooks, _store, MoneyPurchases.On, () => new UtcInstant(Noon.ToUnixTimeSeconds())));
            }

            return new Navigator(
                new MemorySaves(save),
                new RecordingCatalogues().Load,
                TestOwner,
                new ManualClock(0),
                new RecordingAttemptLog(),
                new RecordingOfferBook(_told),
                new LaterAnalyst(),
                desks)
            {
                ScreenUpdated = () => _changes++,
            };
        }
    }
}
