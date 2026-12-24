using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Development;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Session;
using CoveredLot.Core.Shop;
using CoveredLot.Core.Testing;
using CoveredLot.Core.Tests.Support;
using PuzzleCore;
using PuzzleMeta;
using Xunit;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The shop's way through the game's screens (NavigatorShop) and what its desk keeps (ShopDesk), against a store in
    /// memory. Home's gold plate opens the shop, whose page follows the store's answers. A skin that gold buys is looked at on
    /// its own page, where the player gets it; one of their own is put in use at once. A purchase happens in the store's
    /// window, and what it brings stays, wherever the player went meanwhile. What the store has of theirs besides comes when
    /// they come to the game. Gold comes and goes in one step with its event.
    /// </summary>
    public sealed class NavigatorShopTests
    {
        private static readonly TesterCode FormBCode = TesterCode.Parse("K7Q2MU").TryGet(out TesterCode? code) ? code : throw new XunitException("no code");

        private readonly ScriptedStore _store = new();
        private readonly MemoryShopBooks _books = new();
        private readonly RecordingOfferBook _told = new();

        private MemorySaves _saves = new(OwnerWith(gold: 2450));
        private Navigator _navigator;
        private int _changes;

        public NavigatorShopTests() => _navigator = Started();

        [Fact]
        public void Home_s_gold_plate_opens_the_shop_for_the_owner_alone()
        {
            Navigator tester = StartedAs(TestSave.Of(new TestPlayer.Tester(FormBCode), new LevelNumber(21)));
            Navigator without = Started(withShop: false);

            Assert.All(new[] { tester, without }, navigator =>
            {
                Assert.False(Assert.IsType<AppScreen.Home>(navigator.Screen).ShopPlate.HasValue);
                navigator.ShowShop();
                Assert.IsType<AppScreen.Home>(navigator.Screen);
                Assert.Equal(LotSkin.Concrete, navigator.SkinInUse);
            });
            Assert.Empty(_store.Asked);

            Assert.Equal(2450, PlateOf(_navigator).Gold.Value);
            _navigator.ShowShop();
            Assert.Equal(ShopNotice.None, Assert.IsType<AppScreen.Shop>(_navigator.Screen).Notice);
        }

        [Fact]
        public void The_starter_pack_is_in_the_shop_from_level_20_s_win_and_new_until_the_player_has_been_there()
        {
            Navigator before = StartedAs(OwnerWith(gold: 0, wonUpTo: 19));
            before.ShowShop();
            Assert.Equal(StarterPackOffer.None, PageOn(before).StarterPack);
            before.LeaveShop();
            Assert.False(PlateOf(before).IsNew);

            Assert.True(PlateOf(_navigator).IsNew);
            _navigator.ShowShop();
            Assert.Equal(StarterPackOffer.New, PageOn(_navigator).StarterPack);
            _navigator.LeaveShop();
            Assert.False(PlateOf(_navigator).IsNew);
            _navigator.ShowShop();
            Assert.Equal(StarterPackOffer.Open, PageOn(_navigator).StarterPack);
        }

        [Fact]
        public void A_starter_pack_that_could_not_be_shown_stays_new()
        {
            _store.IsSilent = true;

            _navigator.ShowShop();
            _navigator.LeaveShop();

            Assert.True(PlateOf(_navigator).IsNew);
            Assert.Empty(_books.Written);
        }

        [Fact]
        public void The_store_is_asked_for_its_prices_once_and_the_page_follows_its_answer()
        {
            _store.HoldsAnswers = true;
            _navigator.ShowShop();
            _navigator.LeaveShop();
            _navigator.ShowShop();
            Assert.IsType<MoneyGoods.Asked>(PageOn(_navigator).MoneyGoods);
            Assert.False(PageOn(_navigator).Sells(StoreProduct.SmallGold));
            _changes = 0;

            _store.LetOneAnswerCome();
            Assert.IsType<MoneyGoods.OnSale>(PageOn(_navigator).MoneyGoods);
            Assert.Equal(1, _changes);
            _navigator.LeaveShop();
            _navigator.ShowShop();

            Assert.Equal(new[] { "prices" }, _store.Asked);
        }

        [Fact]
        public void Without_an_answer_the_page_says_so_and_asks_again()
        {
            _store.IsSilent = true;
            _navigator.ShowShop();
            Assert.IsType<MoneyGoods.NoAnswer>(PageOn(_navigator).MoneyGoods);

            _store.IsSilent = false;
            _navigator.AskTheStoreAgain();
            Assert.IsType<MoneyGoods.OnSale>(PageOn(_navigator).MoneyGoods);
            _navigator.AskTheStoreAgain();

            Assert.Equal(new[] { "prices", "prices" }, _store.Asked);
        }

        [Fact]
        public void With_money_purchases_off_the_store_is_asked_nothing_and_skins_still_cost_gold()
        {
            Navigator navigator = Started(MoneyPurchases.Off);
            Assert.False(PlateOf(navigator).IsNew);

            navigator.ShowShop();
            navigator.Buy(StoreProduct.SmallGold);
            navigator.RestorePurchases();
            navigator.AskTheStoreAgain();
            navigator.ChooseSkin(LotSkin.Brick);
            navigator.GetSkin();

            Assert.Empty(_store.Asked);
            Assert.Equal(LotSkin.Brick, navigator.SkinInUse);
            Assert.IsType<MoneyGoods.Off>(Assert.IsType<AppScreen.SkinInShop>(navigator.Screen).Page.MoneyGoods);
        }

        [Fact]
        public void A_skin_for_gold_is_looked_at_on_its_own_page_whose_way_back_leads_to_the_shop()
        {
            _navigator.ShowShop();
            _navigator.ChooseSkin(LotSkin.Sandstone);

            AppScreen.SkinInShop look = Assert.IsType<AppScreen.SkinInShop>(_navigator.Screen);
            Assert.Equal((LotSkin.Sandstone, true), (look.Skin, look.IsForSale));
            Assert.Equal(LotSkin.Concrete, _navigator.SkinInUse);
            _navigator.LeaveShop();
            Assert.IsType<AppScreen.Shop>(_navigator.Screen);
            _navigator.LeaveShop();
            Assert.IsType<AppScreen.Home>(_navigator.Screen);
        }

        [Fact]
        public void A_skin_that_is_looked_at_while_the_store_answers_gets_its_prices()
        {
            _store.HoldsAnswers = true;
            _navigator.ShowShop();
            _navigator.ChooseSkin(LotSkin.Brick);
            Assert.IsType<MoneyGoods.Asked>(Assert.IsType<AppScreen.SkinInShop>(_navigator.Screen).Page.MoneyGoods);
            _changes = 0;

            _store.LetOneAnswerCome();

            AppScreen.SkinInShop look = Assert.IsType<AppScreen.SkinInShop>(_navigator.Screen);
            Assert.Equal((LotSkin.Brick, 1), (look.Skin, _changes));
            Assert.IsType<MoneyGoods.OnSale>(look.Page.MoneyGoods);
        }

        [Fact]
        public void Getting_a_skin_takes_its_price_and_puts_it_in_use()
        {
            _navigator.ShowShop();
            _navigator.ChooseSkin(LotSkin.Sandstone);

            _navigator.GetSkin();

            AppScreen.SkinInShop look = Assert.IsType<AppScreen.SkinInShop>(_navigator.Screen);
            Assert.False(look.IsForSale);
            Assert.Equal((350, 350, 350), (_navigator.Gold.Value, look.Page.Gold.Value, _saves.Written[^1].Gold.Value));
            Assert.Equal(new[] { "gold Skin 2100 to 350" }, _told.Told);
            Assert.Equal((LotSkin.Sandstone, LotSkin.Sandstone), (_navigator.SkinInUse, _books.Written[^1].InUse));

            _navigator.GetSkin();
            Assert.Same(look, _navigator.Screen);
            _navigator.LeaveShop();
            Assert.Equal("Theirs InUse", HoldsOf(LotSkin.Concrete, LotSkin.Sandstone));
        }

        [Theory]
        [InlineData(2099, false)]
        [InlineData(2100, true)]
        public void A_skin_is_the_player_s_only_when_their_gold_reaches(int gold, bool reaches)
        {
            Navigator navigator = StartedAs(OwnerWith(gold));
            navigator.ShowShop();
            navigator.ChooseSkin(LotSkin.Asphalt);

            navigator.GetSkin();

            Assert.Equal(reaches ? (0, LotSkin.Asphalt) : (gold, LotSkin.Concrete), (navigator.Gold.Value, navigator.SkinInUse));
            Assert.Equal(reaches ? 1 : 0, _told.Told.Count);
        }

        [Fact]
        public void A_skin_is_paid_for_once_however_often_the_player_asks_for_it()
        {
            Navigator navigator = StartedAs(OwnerWith(gold: 5000));
            navigator.ShowShop();
            navigator.ChooseSkin(LotSkin.Brick);

            navigator.GetSkin();
            Assert.False(SkinPicture.Of(Assert.IsType<AppScreen.SkinInShop>(navigator.Screen)).CanGet);
            navigator.GetSkin();

            Assert.Equal((2900, LotSkin.Brick), (navigator.Gold.Value, navigator.SkinInUse));
            Assert.Equal(new[] { "gold Skin 2100 to 2900" }, _told.Told);
        }

        [Fact]
        public void A_skin_is_kept_before_its_gold_goes_so_that_a_phone_that_stops_between_the_two_takes_nothing()
        {
            var goldThen = new List<int>();
            _books.Writing = () => goldThen.Add(SavedGold);
            _navigator.ShowShop();
            _navigator.ChooseSkin(LotSkin.Asphalt);

            _navigator.GetSkin();

            Assert.Equal(new[] { 2450 }, goldThen);
            Assert.Equal(350, SavedGold);
        }

        [Fact]
        public void One_of_the_player_s_skins_is_put_in_use_at_once_and_stays_so()
        {
            _navigator.ShowShop();
            _navigator.ChooseSkin(LotSkin.Brick);
            _navigator.GetSkin();
            _navigator.LeaveShop();

            _navigator.ChooseSkin(LotSkin.Concrete);
            Assert.IsType<AppScreen.Shop>(_navigator.Screen);
            Assert.Equal(("InUse Theirs", LotSkin.Concrete), (HoldsOf(LotSkin.Concrete, LotSkin.Brick), _navigator.SkinInUse));
            _navigator.ChooseSkin(LotSkin.Brick);

            Assert.Equal(LotSkin.Brick, Started().SkinInUse);
            Assert.Single(_told.Told);
        }

        [Fact]
        public void A_skin_that_is_in_use_or_not_in_the_shop_is_not_chosen()
        {
            _navigator.ShowShop();
            AppScreen shop = _navigator.Screen;

            _navigator.ChooseSkin(LotSkin.Concrete);
            _navigator.ChooseSkin(LotSkin.Slate);

            Assert.Same(shop, _navigator.Screen);
            Assert.Empty(_books.Written);
        }

        [Fact]
        public void While_the_player_is_in_the_store_s_window_the_page_takes_no_press_but_the_way_back()
        {
            _navigator.ShowShop();
            _store.HoldsAnswers = true;
            _navigator.Buy(StoreProduct.MediumGold);
            AppScreen waiting = _navigator.Screen;

            _navigator.Buy(StoreProduct.SmallGold);
            _navigator.RestorePurchases();
            _navigator.ChooseSkin(LotSkin.Brick);
            _navigator.CloseShopNotice();
            _navigator.AskTheStoreAgain();
            Assert.Same(waiting, _navigator.Screen);
            Assert.Equal(ShopNotice.AtTheStore, Assert.IsType<AppScreen.Shop>(waiting).Notice);
            _changes = 0;

            _store.LetOneAnswerCome();

            Assert.Equal((ShopNotice.None, 4150, 1), (Assert.IsType<AppScreen.Shop>(_navigator.Screen).Notice, PageOn(_navigator).Gold.Value, _changes));
            Assert.Equal(new[] { "gold Purchase 1700 to 4150" }, _told.Told);
            Assert.Equal(4150, _saves.Written[^1].Gold.Value);
            Assert.Equal(new[] { "prices", "buy MediumGold" }, _store.Asked);
        }

        [Fact]
        public void A_purchase_that_the_player_breaks_off_changes_nothing()
        {
            _store.Ends = _ => new PurchaseEnd.NotBought();
            _navigator.ShowShop();

            _navigator.Buy(StoreProduct.HugeGold);
            _navigator.Buy(StoreProduct.RemoveAds);
            _navigator.Buy(StoreProduct.StarterPack);

            Assert.Equal(new[] { "prices", "buy HugeGold", "buy RemoveAds", "buy StarterPack" }, _store.Asked);
            Assert.Equal((ShopNotice.None, 2450), (Assert.IsType<AppScreen.Shop>(_navigator.Screen).Notice, _navigator.Gold.Value));
            Assert.Empty(_told.Told);
            Assert.Empty(_books.Written);
        }

        [Fact]
        public void A_purchase_that_ends_after_the_player_went_home_shows_on_home_s_plate()
        {
            _navigator.ShowShop();
            _store.HoldsAnswers = true;
            _navigator.Buy(StoreProduct.SmallGold);
            _navigator.LeaveShop();
            _navigator.ShowShop();
            Assert.Equal(ShopNotice.AtTheStore, Assert.IsType<AppScreen.Shop>(_navigator.Screen).Notice);
            _navigator.LeaveShop();
            _changes = 0;

            _store.LetOneAnswerCome();

            Assert.Equal((3050, 1), (PlateOf(_navigator).Gold.Value, _changes));
        }

        [Fact]
        public void The_starter_pack_brings_its_gold_and_its_skin_and_is_sold_once()
        {
            _navigator.ShowShop();

            _navigator.Buy(StoreProduct.StarterPack);

            ShopPage page = PageOn(_navigator);
            Assert.Equal((StarterPackOffer.None, 3650, false), (page.StarterPack, page.Gold.Value, page.Sells(StoreProduct.StarterPack)));
            Assert.Equal(new[] { LotSkin.Concrete, LotSkin.Slate, LotSkin.Asphalt, LotSkin.Sandstone, LotSkin.Brick }, page.Skins.Select(one => one.Skin));
            Assert.Equal("InUse Theirs", HoldsOf(LotSkin.Concrete, LotSkin.Slate));
            Assert.Equal(new[] { "gold Purchase 1200 to 3650" }, _told.Told);
            _navigator.Buy(StoreProduct.StarterPack);
            Assert.Equal(new[] { "prices", "buy StarterPack" }, _store.Asked);
            _navigator.LeaveShop();
            Assert.False(PlateOf(_navigator).IsNew);
        }

        [Fact]
        public void Remove_Ads_brings_no_gold_and_is_sold_once()
        {
            _navigator.ShowShop();

            _navigator.Buy(StoreProduct.RemoveAds);
            _navigator.Buy(StoreProduct.RemoveAds);

            Assert.Equal((true, 2450), (PageOn(_navigator).AdsRemoved, _navigator.Gold.Value));
            Assert.Empty(_told.Told);
            Assert.Equal(new[] { "prices", "buy RemoveAds" }, _store.Asked);
        }

        /// <summary>K24 and Q125: what a player has paid for otherwise counts toward Remove Ads, which is theirs then without its own purchase.</summary>
        [Fact]
        public void Remove_Ads_is_not_sold_once_its_price_is_spent_on_other_things()
        {
            _navigator.ShowShop();

            _navigator.Buy(StoreProduct.SmallGold);
            _navigator.Buy(StoreProduct.SmallGold);
            bool soldAt398Cents = PageOn(_navigator).Sells(StoreProduct.RemoveAds);
            _navigator.Buy(StoreProduct.StarterPack);
            _navigator.Buy(StoreProduct.RemoveAds);

            Assert.True(soldAt398Cents);
            Assert.Equal((true, false), (PageOn(_navigator).AdsRemoved, PageOn(_navigator).Sells(StoreProduct.RemoveAds)));
            Assert.Equal(new[] { "prices", "buy SmallGold", "buy SmallGold", "buy StarterPack" }, _store.Asked);
        }

        [Fact]
        public void Restored_purchases_come_back_without_the_starter_pack_s_gold()
        {
            _store.Purchases = ScriptedStore.BoughtBefore(StoreProduct.StarterPack, StoreProduct.RemoveAds);
            _navigator.ShowShop();

            _navigator.RestorePurchases();

            Assert.Equal(ShopNotice.Restored, Assert.IsType<AppScreen.Shop>(_navigator.Screen).Notice);
            Assert.Equal((StarterPackOffer.None, true, 2450), (PageOn(_navigator).StarterPack, PageOn(_navigator).AdsRemoved, _navigator.Gold.Value));
            Assert.Equal("InUse Theirs", HoldsOf(LotSkin.Concrete, LotSkin.Slate));
            Assert.Empty(_told.Told);

            _navigator.CloseShopNotice();
            _navigator.RestorePurchases();
            Assert.Equal(ShopNotice.NothingMissing, Assert.IsType<AppScreen.Shop>(_navigator.Screen).Notice);
        }

        [Fact]
        public void A_store_that_does_not_say_what_was_bought_can_be_asked_again_from_the_slip()
        {
            _navigator.ShowShop();
            _store.IsSilent = true;
            _navigator.RestorePurchases();
            Assert.Equal(ShopNotice.StoreSilent, Assert.IsType<AppScreen.Shop>(_navigator.Screen).Notice);
            _navigator.ChooseSkin(LotSkin.Brick);
            Assert.Equal(ShopNotice.StoreSilent, Assert.IsType<AppScreen.Shop>(_navigator.Screen).Notice);

            _store.IsSilent = false;
            _navigator.RestorePurchases();

            Assert.Equal(ShopNotice.NothingMissing, Assert.IsType<AppScreen.Shop>(_navigator.Screen).Notice);
            Assert.Equal(new[] { "prices", "purchases", "purchases" }, _store.Asked);
        }

        [Fact]
        public void What_the_player_pays_for_later_is_said_on_a_slip_and_comes_once_it_is_paid()
        {
            _navigator.ComesToTheFront();
            _store.Ends = _ => new PurchaseEnd.PaidLater();
            _navigator.ShowShop();
            _navigator.Buy(StoreProduct.LargeGold);
            Assert.Equal((ShopNotice.PaidLater, 2450), (Assert.IsType<AppScreen.Shop>(_navigator.Screen).Notice, _navigator.Gold.Value));
            _changes = 0;

            _store.Purchases = ReadOnlyArray.Of(ScriptedStore.Paid(StoreProduct.LargeGold, "a"));
            _store.HasNews();

            Assert.Equal((ShopNotice.None, 6050, 1), (Assert.IsType<AppScreen.Shop>(_navigator.Screen).Notice, PageOn(_navigator).Gold.Value, _changes));
            Assert.Equal(new[] { "gold Purchase 3600 to 6050" }, _told.Told);
            Assert.Equal(6050, SavedGold);
        }

        [Fact]
        public void The_slip_of_a_purchase_to_be_paid_later_is_put_away_by_its_plate()
        {
            _store.Ends = _ => new PurchaseEnd.PaidLater();
            _navigator.ShowShop();
            _navigator.Buy(StoreProduct.LargeGold);

            _navigator.CloseShopNotice();

            Assert.Equal(ShopNotice.None, Assert.IsType<AppScreen.Shop>(_navigator.Screen).Notice);
        }

        [Fact]
        public void What_the_store_does_not_sell_again_comes_back_as_a_restored_purchase()
        {
            _store.Ends = _ => new PurchaseEnd.TheirsAlready();
            _store.Purchases = ScriptedStore.BoughtBefore(StoreProduct.StarterPack);
            _navigator.ShowShop();

            _navigator.Buy(StoreProduct.StarterPack);

            Assert.Equal(ShopNotice.Restored, Assert.IsType<AppScreen.Shop>(_navigator.Screen).Notice);
            Assert.Equal((StarterPackOffer.None, 2450), (PageOn(_navigator).StarterPack, PageOn(_navigator).Gold.Value));
            Assert.Equal(new[] { "prices", "buy StarterPack", "purchases" }, _store.Asked);
        }

        [Fact]
        public void The_store_is_looked_at_whenever_the_player_comes_to_the_game_and_what_it_has_shows_on_home_s_plate()
        {
            _navigator.ComesToTheFront();
            _store.Purchases = ReadOnlyArray.Of(ScriptedStore.Paid(StoreProduct.SmallGold, "a"));
            _changes = 0;

            _navigator.ComesToTheFront();

            Assert.Equal((3050, 1), (PlateOf(_navigator).Gold.Value, _changes));
            Assert.Equal(new[] { "prices", "purchases", "purchases" }, _store.Asked);
            Assert.Equal(new[] { "a" }, _store.Settled);
        }

        [Fact]
        public void For_a_tester_the_store_is_never_looked_at()
        {
            Navigator tester = StartedAs(TestSave.Of(new TestPlayer.Tester(FormBCode), new LevelNumber(21)));

            tester.ComesToTheFront();

            Assert.Empty(_store.Asked);
        }

        [Fact]
        public void A_slip_that_the_player_has_not_put_away_stays_when_the_store_has_news()
        {
            _navigator.ComesToTheFront();
            _navigator.ShowShop();
            _navigator.RestorePurchases();
            _store.Purchases = ReadOnlyArray.Of(ScriptedStore.Paid(StoreProduct.SmallGold, "a"));

            _store.HasNews();

            Assert.Equal((ShopNotice.NothingMissing, 3050), (Assert.IsType<AppScreen.Shop>(_navigator.Screen).Notice, PageOn(_navigator).Gold.Value));
        }

        [Fact]
        public void Away_from_the_shop_its_actions_change_nothing()
        {
            AppScreen home = _navigator.Screen;

            _navigator.LeaveShop();
            _navigator.ChooseSkin(LotSkin.Brick);
            _navigator.GetSkin();
            _navigator.Buy(StoreProduct.SmallGold);
            _navigator.RestorePurchases();
            _navigator.AskTheStoreAgain();
            _navigator.CloseShopNotice();
            Assert.Same(home, _navigator.Screen);

            _navigator.Play(new LevelNumber(1));
            AppScreen playing = _navigator.Screen;
            _navigator.ShowShop();
            Assert.Same(playing, _navigator.Screen);
            Assert.Empty(_store.Asked);
        }

        private int SavedGold => _saves.Read().TryGet(out TestSave? save) ? save.Gold.Value : throw new XunitException("nothing is saved");

        private static TestSave OwnerWith(int gold, int wonUpTo = 20)
        {
            TestSave save = TestSave.Start(new TestPlayer.Owner(TestForm.A)).WithGold(new Gold(gold));
            return Enumerable.Range(1, wonUpTo).Aggregate(save, (won, level) => won.WithLevelWon(new LevelNumber(level), StarRating.Three));
        }

        private static ShopInShort PlateOf(Navigator navigator) =>
            Assert.IsType<AppScreen.Home>(navigator.Screen).ShopPlate.TryGet(out ShopInShort? plate) ? plate : throw new XunitException("Home has no gold plate.");

        private static ShopPage PageOn(Navigator navigator) => Assert.IsType<AppScreen.Shop>(navigator.Screen).Page;

        private string HoldsOf(params LotSkin[] skins) =>
            string.Join(' ', skins.Select(skin => PageOn(_navigator).HoldOf(skin).TryGet(out SkinHold hold) ? hold.ToString() : "none"));

        private Navigator StartedAs(TestSave save)
        {
            _saves = new MemorySaves(save);
            return Started();
        }

        private Navigator Started(MoneyPurchases purchases = MoneyPurchases.On, bool withShop = true) => new(
            _saves,
            new RecordingCatalogues().Load,
            OwnerCode.Shipped,
            new ManualClock(0),
            new RecordingAttemptLog(),
            _told,
            new LaterAnalyst(),
            withShop ? Desks.None.With(new ShopDesk(_books, _store, purchases, () => DailySamples.Noon)) : Desks.None)
        {
            ScreenUpdated = () => _changes++,
        };
    }
}
