using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Development;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Shop;
using CoveredLot.Core.Tests.Support;
using PuzzleCore;
using PuzzleMeta;
using Xunit;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The development build's app store (TestStore): it answers with the design's prices at once, asks about one purchase at a
    /// time in place of a phone's own window, tells the game how it ended once the player closes that, and knows until the
    /// game ends what it sold for good. Its slip names the product and its price, and says that no money is taken.
    /// </summary>
    public sealed class TestStoreTests
    {
        private readonly TestStore _store = new();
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

        [Theory]
        [InlineData(PurchaseEnd.Bought)]
        [InlineData(PurchaseEnd.NotBought)]
        public void A_purchase_ends_as_the_player_closes_its_window(PurchaseEnd end)
        {
            Assert.False(_store.Asks.HasValue);
            _store.Buy(StoreProduct.LargeGold, _ends.Add);
            Assert.Equal((Option.Some(StoreProduct.LargeGold), 1), (_store.Asks, _changes));
            Assert.Empty(_ends);

            _store.Close(end);
            Assert.Equal((Option.None<StoreProduct>(), 2), (_store.Asks, _changes));
            Assert.Equal(new[] { end }, _ends);

            _store.Close(PurchaseEnd.Bought);
            Assert.Equal(2, _changes);
            Assert.Single(_ends);
        }

        [Fact]
        public void It_knows_what_it_sold_for_good()
        {
            Assert.Empty(Sold());
            Sell(StoreProduct.SmallGold, PurchaseEnd.Bought);
            Sell(StoreProduct.StarterPack, PurchaseEnd.NotBought);
            Assert.Empty(Sold());
            Sell(StoreProduct.RemoveAds, PurchaseEnd.Bought);
            Sell(StoreProduct.StarterPack, PurchaseEnd.Bought);
            Assert.Equal(new[] { StoreProduct.RemoveAds, StoreProduct.StarterPack }, Sold());
        }

        [Fact]
        public void What_the_player_buys_there_is_in_the_shop_once_its_window_closes()
        {
            Navigator player = SamplePlayers.InTheShop(ShopSamples.SaveOf(ShopSample.Page), new ShopDesk(new MemoryShopBooks(), _store, MoneyPurchases.On, () => DailySamples.Noon));
            player.ShowShop();
            player.Buy(StoreProduct.StarterPack);
            Assert.Equal((ShopNotice.AtTheStore, 1250), (ShopOf(player).Notice, ShopOf(player).Page.Gold.Value));

            _store.Close(PurchaseEnd.Bought);
            Assert.Equal((ShopNotice.None, 2450, StarterPackOffer.None), (ShopOf(player).Notice, ShopOf(player).Page.Gold.Value, ShopOf(player).Page.StarterPack));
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

        private void Sell(StoreProduct product, PurchaseEnd end)
        {
            _store.Buy(product, _ends.Add);
            _store.Close(end);
        }

        private StoreProduct[] Sold()
        {
            Option<ReadOnlyArray<StoreProduct>> told = Option.None<ReadOnlyArray<StoreProduct>>();
            _store.AskForPurchases(sold => told = sold);
            return told.TryGet(out ReadOnlyArray<StoreProduct> products) ? products.ToArray() : throw new XunitException("The store did not say what it sold.");
        }

        private static AppScreen.Shop ShopOf(Navigator navigator) => Assert.IsType<AppScreen.Shop>(navigator.Screen);
    }
}
