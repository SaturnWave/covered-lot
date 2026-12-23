using System;
using System.Collections.Generic;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Shop;
using CoveredLot.Core.Testing;
using PuzzleCore;
using PuzzleMeta;

namespace CoveredLot.Core.Development
{
    /// <summary>
    /// The shop of the player the picked design is drawn for (docs/design-q198/kit/data.js and pick/states.js, Q199), for the
    /// captures run and the screens' tests: 1,250 gold, or 2,450 once they have bought the starter pack and Remove Ads, and
    /// prices in dollars. A sample's desk keeps its book in memory and asks a store that answers what the sample needs.
    /// </summary>
    public static class ShopSamples
    {
        /// <summary>The skin the design looks at.</summary>
        private const LotSkin Looked = LotSkin.Sandstone;

        /// <summary>The last level won by a player the starter pack is not open to yet.</summary>
        private const int LevelBeforeTheStarterPack = 19;

        /// <summary>What the design's store asks, in dollars.</summary>
        public static StorePrices Prices { get; } = new(new Dictionary<StoreProduct, StorePrice>
        {
            [StoreProduct.StarterPack] = Dollars("$1.99", 199),
            [StoreProduct.SmallGold] = Dollars("$1.99", 199),
            [StoreProduct.MediumGold] = Dollars("$4.99", 499),
            [StoreProduct.LargeGold] = Dollars("$9.99", 999),
            [StoreProduct.HugeGold] = Dollars("$19.99", 1999),
            [StoreProduct.RemoveAds] = Dollars("$4.99", 499),
        });

        /// <summary>The save of the design's player with the sample's gold, and before level 20's win where the sample has no starter pack yet.</summary>
        public static TestSave SaveOf(ShopSample sample) =>
            (sample == ShopSample.BeforeTheStarterPack ? DailySamples.SaveUpTo(LevelBeforeTheStarterPack) : DailySamples.Save).WithGold(GoldIn(sample));

        /// <summary>The player's shop in the sample.</summary>
        public static ShopDesk DeskOf(ShopSample sample) => new(new Books(BookOf(sample)), new Store(sample), PurchasesIn(sample));

        /// <summary>The shop of a player who has bought nothing yet and buys through this store.</summary>
        public static ShopDesk DeskOver(IAppStore store) => new(new Books(ShopBook.Empty), store, MoneyPurchases.On);

        /// <summary>Presses the way from the owner's home to the sample's page.</summary>
        public static void Open(ShopSample sample, Navigator navigator)
        {
            navigator.ShowShop();
            switch (sample)
            {
                case ShopSample.AtTheStore:
                    navigator.Buy(StoreProduct.StarterPack);
                    break;
                case ShopSample.Restored or ShopSample.NothingMissing or ShopSample.StoreSilent:
                    navigator.RestorePurchases();
                    break;
                case ShopSample.Skin or ShopSample.SkinInReach or ShopSample.SkinWithMoneyOff:
                    navigator.ChooseSkin(Looked);
                    break;
                case ShopSample.SkinGot:
                    navigator.ChooseSkin(Looked);
                    navigator.GetSkin();
                    break;
            }
        }

        private static Gold GoldIn(ShopSample sample) => sample switch
        {
            ShopSample.Owned or ShopSample.PackBought or ShopSample.MoneyOffWithFiveSkins or ShopSample.SkinInReach or ShopSample.SkinGot => new Gold(2450),
            _ => new Gold(1250),
        };

        private static StorePrice Dollars(string text, long cents) => new(text, new Money(new CurrencyCode("USD"), cents), decimals: 2);

        private static MoneyPurchases PurchasesIn(ShopSample sample) =>
            sample is ShopSample.MoneyOff or ShopSample.MoneyOffWithFiveSkins or ShopSample.SkinWithMoneyOff ? MoneyPurchases.Off : MoneyPurchases.On;

        private static ShopBook BookOf(ShopSample sample) => sample switch
        {
            ShopSample.Owned => ShopBook.Empty.WithStarterPack(StarterPackMark.Bought).WithAdsRemoved(),
            ShopSample.PackBought or ShopSample.MoneyOffWithFiveSkins => ShopBook.Empty.WithStarterPack(StarterPackMark.Bought),
            ShopSample.AdsRemoved => ShopBook.Empty.WithStarterPack(StarterPackMark.Seen).WithAdsRemoved(),
            _ => ShopBook.Empty,
        };

        private sealed class Books : IShopBooks
        {
            private ShopBook _book;

            public Books(ShopBook book) => _book = book;

            public Option<ShopBook> Read() => Option.Some(_book);

            public void Write(ShopBook book) => _book = book;
        }

        /// <summary>A store that gives the design's prices at once, and says of purchases what its sample is about; its own window never closes.</summary>
        private sealed class Store : IAppStore
        {
            private readonly ShopSample _sample;

            public Store(ShopSample sample) => _sample = sample;

            public void AskForPrices(Action<Option<StorePrices>> answered)
            {
                if (_sample != ShopSample.Asking)
                {
                    answered(_sample == ShopSample.NoAnswer ? Option.None<StorePrices>() : Option.Some(Prices));
                }
            }

            public void Buy(StoreProduct product, Action<PurchaseEnd> ended)
            {
            }

            public void AskForPurchases(Action<Option<ReadOnlyArray<StoreProduct>>> answered) => answered(_sample switch
            {
                ShopSample.Restored => Option.Some(ReadOnlyArray.Of(StoreProduct.StarterPack)),
                ShopSample.StoreSilent => Option.None<ReadOnlyArray<StoreProduct>>(),
                _ => Option.Some(ReadOnlyArray.Empty<StoreProduct>()),
            });
        }
    }
}
