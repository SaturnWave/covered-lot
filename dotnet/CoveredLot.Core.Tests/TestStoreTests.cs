using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Development;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Shop;
using CoveredLot.Core.Tests.Support;
using PuzzleCore;
using SharedClient;
using Xunit;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The development build's app store (TestStore): it answers with the design's prices at once, asks about one purchase at a
    /// time in place of a phone's own window, and tells the game how it ended once the player closes that. It has what it sold
    /// until it hears that the player has it, and what lasts until the game ends; what it sold before that the phone's book
    /// tells it. Its slip names the product and its price, and says that no money is taken.
    /// </summary>
    public sealed class TestStoreTests
    {
        private readonly TestStore _store = new(DailySamples.Noon);
        private readonly List<PurchaseEnd> _ends = new();
        private int _changes;

        public TestStoreTests() => _store.Changed = () => _changes++;

        [Fact]
        public void It_gives_the_design_s_prices_at_once()
        {
            Option<StorePrices> given = Option.None<StorePrices>();
            _store.AskForPrices(prices => given = prices);

            Assert.True(given.TryGet(out StorePrices? prices));
            Assert.Same(ShopSamples.Prices, prices);
            Assert.Equal(0, _changes);
        }

        [Fact]
        public void A_purchase_ends_as_the_player_closes_its_window()
        {
            Assert.False(_store.Asks.HasValue);
            _store.Buy(StoreProduct.LargeGold, _ends.Add);
            Assert.Equal((Option.Some(StoreProduct.LargeGold), 1), (_store.Asks, _changes));
            Assert.Empty(_ends);

            _store.Leave();
            Assert.Equal((Option.None<StoreProduct>(), 2), (_store.Asks, _changes));
            Assert.IsType<PurchaseEnd.NotBought>(Assert.Single(_ends));

            _store.Buy(StoreProduct.LargeGold, _ends.Add);
            _store.Sell();
            StorePurchase sale = Assert.IsType<PurchaseEnd.Bought>(_ends[^1]).Purchase;
            Assert.Equal((StoreProduct.LargeGold, PurchaseState.Paid), (sale.Product, sale.State));
        }

        [Fact]
        public void While_its_window_is_closed_there_is_nothing_to_buy_or_to_leave()
        {
            _store.Sell();
            _store.Leave();

            Assert.Equal(0, _changes);
            Assert.Empty(Sold());
        }

        [Fact]
        public void It_has_what_it_sold_until_the_player_has_it_and_what_lasts_for_good()
        {
            Assert.Empty(Sold());
            StorePurchase gold = Sell(StoreProduct.SmallGold);
            StorePurchase removeAds = Sell(StoreProduct.RemoveAds);
            Assert.Equal(new[] { "SmallGold Paid", "RemoveAds Paid" }, Sold());

            _store.Settle(gold);
            _store.Settle(removeAds);
            _store.Settle(gold);

            Assert.Equal(new[] { "RemoveAds Settled" }, Sold());
        }

        [Fact]
        public void What_it_sold_for_good_before_the_game_was_closed_the_phone_tells_it()
        {
            _store.SoldBefore(ReadOnlyArray.Of(StoreProduct.StarterPack));

            Assert.Equal(new[] { "StarterPack Settled" }, Sold());
        }

        [Fact]
        public void No_two_of_its_purchases_have_one_name_in_this_game_or_a_later_one()
        {
            var later = new TestStore(new UtcInstant(DailySamples.Noon.UnixSeconds + 1));

            var names = new[] { _store, later }.SelectMany(store => Enumerable.Range(0, 3).Select(_ => Sell(StoreProduct.SmallGold, store).Id)).ToList();

            Assert.Equal(names.Count, names.Distinct().Count());
        }

        [Fact]
        public void What_the_player_buys_there_is_in_the_shop_once_its_window_closes()
        {
            Navigator player = SamplePlayers.InTheShop(ShopSamples.SaveOf(ShopSample.Page), new ShopDesk(new MemoryShopBooks(), _store, MoneyPurchases.On, () => DailySamples.Noon));
            player.ShowShop();
            player.Buy(StoreProduct.StarterPack);
            Assert.Equal((ShopNotice.AtTheStore, 1250), (ShopOf(player).Notice, ShopOf(player).Page.Gold.Value));

            _store.Sell();

            Assert.Equal((ShopNotice.None, 2450, StarterPackOffer.None), (ShopOf(player).Notice, ShopOf(player).Page.Gold.Value, ShopOf(player).Page.StarterPack));
            Assert.Equal(new[] { "StarterPack Settled" }, Sold());
        }

        [Theory]
        [InlineData(StoreProduct.StarterPack, "Buy the starter pack+for $1.99?")]
        [InlineData(StoreProduct.SmallGold, "Buy 600 gold+for $1.99?")]
        [InlineData(StoreProduct.MediumGold, "Buy 1,700 gold+for $4.99?")]
        [InlineData(StoreProduct.LargeGold, "Buy 3,600 gold+for $9.99?")]
        [InlineData(StoreProduct.HugeGold, "Buy 7,800 gold+for $19.99?")]
        [InlineData(StoreProduct.RemoveAds, "Buy Remove Ads+for $4.99?")]
        public void Its_slip_names_the_product_and_its_price_and_says_that_no_money_is_taken(StoreProduct product, string asks)
        {
            SlipPicture slip = SlipPicture.OfTheTestStore(product);

            Assert.Equal(("TEST STORE/" + asks + "/No money is taken.", "Buy Main BUY, Back Plain BACK"), (DuelWords.Of(slip), DuelWords.PlatesOf(slip)));
            Assert.Empty(PictureStrings.Of(slip).SelectMany(text => CopyRules.BrokenBy(text)));
        }

        private StorePurchase Sell(StoreProduct product) => Sell(product, _store);

        private static StorePurchase Sell(StoreProduct product, TestStore store)
        {
            var ends = new List<PurchaseEnd>();
            store.Buy(product, ends.Add);
            store.Sell();
            return Assert.IsType<PurchaseEnd.Bought>(Assert.Single(ends)).Purchase;
        }

        /// <summary>What the store says it has of the player's: "SmallGold Paid".</summary>
        private string[] Sold()
        {
            Option<ReadOnlyArray<StorePurchase>> told = Option.None<ReadOnlyArray<StorePurchase>>();
            _store.AskForPurchases(sold => told = sold);
            return told.TryGet(out ReadOnlyArray<StorePurchase> purchases)
                ? purchases.Select(purchase => purchase.Product + " " + purchase.State).ToArray()
                : throw new XunitException("The store did not say what it sold.");
        }

        private static AppScreen.Shop ShopOf(Navigator navigator) => Assert.IsType<AppScreen.Shop>(navigator.Screen);
    }
}
