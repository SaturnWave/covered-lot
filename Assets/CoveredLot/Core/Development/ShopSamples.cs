using System;
using System.Collections.Generic;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Daily;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Shop;
using CoveredLot.Core.Testing;
using PuzzleCore;
using PuzzleMeta;

namespace CoveredLot.Core.Development
{
    /// <summary>
    /// The shop of the player the picked design is drawn for (docs/design-q198/kit/data.js and pick/states.js, Q199), for the
    /// captures run and the screens' tests: 1,250 gold, or 2,450 once they have bought the starter pack and Remove Ads, prices
    /// in dollars, and 23 days solved at the Daily Lot. A sample's desk keeps its book in memory and asks a store that answers
    /// what the sample needs.
    /// </summary>
    public static class ShopSamples
    {
        /// <summary>The skin the design looks at.</summary>
        private const LotSkin Looked = LotSkin.Sandstone;

        /// <summary>The last level won by a player the starter pack is not open to yet.</summary>
        private const int LevelBeforeTheStarterPack = 19;

        /// <summary>A player's who has Remove Ads.</summary>
        private static readonly Spending OnRemoveAds = Spending.None.WithRestored(StoreProduct.RemoveAds);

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

        /// <summary>
        /// What a store asks where a unit of money is worth little and the phone's language has no sign for it, so that the
        /// currency's code stands before the amount: rupiah on an English phone. No price in the shop gets longer.
        /// </summary>
        public static StorePrices LongPrices { get; } = new(new Dictionary<StoreProduct, StorePrice>
        {
            [StoreProduct.StarterPack] = Rupiah("IDR\u00A029,000.00", 29_000),
            [StoreProduct.SmallGold] = Rupiah("IDR\u00A029,000.00", 29_000),
            [StoreProduct.MediumGold] = Rupiah("IDR\u00A079,000.00", 79_000),
            [StoreProduct.LargeGold] = Rupiah("IDR\u00A0159,000.00", 159_000),
            [StoreProduct.HugeGold] = Rupiah("IDR\u00A0329,000.00", 329_000),
            [StoreProduct.RemoveAds] = Rupiah("IDR\u00A079,000.00", 79_000),
        });

        /// <summary>The save of the design's player with the sample's gold, and before level 20's win where the sample has no starter pack yet.</summary>
        public static TestSave SaveOf(ShopSample sample) =>
            (sample == ShopSample.BeforeTheStarterPack ? DailySamples.SaveUpTo(LevelBeforeTheStarterPack) : DailySamples.Save).WithGold(GoldIn(sample));

        /// <summary>The player's shop in the sample.</summary>
        public static ShopDesk DeskOf(ShopSample sample) => new(new Books(BookOf(sample)), new Store(sample), () => DailySamples.Noon);

        /// <summary>The player's Daily Lot in the sample, today's still to be played: the days solved give the grounds.</summary>
        /// <param name="texts">Where the shipped levels' texts are read from, one of which is the day's lot.</param>
        public static DailyDesk DailyOf(ShopSample sample, ILevelTexts texts) => sample switch
        {
            ShopSample.GroundOfAMonthEarned => DailySamples.DeskAfterSolving(days: 30, texts),
            ShopSample.GroundOfAYearEarned => DailySamples.DeskAfterSolving(days: 365, texts),
            _ => DailySamples.DeskOf(DailySample.NotPlayed, texts),
        };

        /// <summary>The shop of a player who has bought nothing yet and buys through this store.</summary>
        public static ShopDesk DeskOver(IAppStore store) => DeskOver(store, ShopBook.Empty);

        /// <summary>The shop of the design's player with this book.</summary>
        internal static ShopDesk DeskOver(ShopBook book) => DeskOver(new Store(ShopSample.Page), book);

        /// <summary>Presses the way from the owner's home to the sample's page.</summary>
        public static void Open(ShopSample sample, Navigator navigator)
        {
            navigator.ShowShop();
            switch (sample)
            {
                case ShopSample.AtTheStore:
                    navigator.Buy(StoreProduct.StarterPack);
                    break;
                case ShopSample.PaidLater:
                    navigator.Buy(StoreProduct.LargeGold);
                    break;
                case ShopSample.Restored or ShopSample.NothingMissing or ShopSample.StoreSilent:
                    navigator.RestorePurchases();
                    break;
                case ShopSample.Skin or ShopSample.SkinInReach or ShopSample.SkinAtLongPrices:
                    navigator.ChooseSkin(Looked);
                    break;
                case ShopSample.SkinGot:
                    navigator.ChooseSkin(Looked);
                    navigator.GetSkin();
                    break;
                case ShopSample.Ground or ShopSample.GroundOfAMonthEarned:
                    navigator.LookAtGround(LotSkin.Timber);
                    break;
                case ShopSample.GroundOfAHundred:
                    navigator.LookAtGround(LotSkin.Marble);
                    break;
                case ShopSample.GroundOfAYear or ShopSample.GroundOfAYearEarned:
                    navigator.LookAtGround(LotSkin.Brass);
                    break;
                case ShopSample.GroundEarned:
                    navigator.LookAtGround(LotSkin.Cobble);
                    break;
                case ShopSample.GroundInUse:
                    navigator.LookAtGround(LotSkin.Cobble);
                    navigator.UseGround();
                    break;
            }
        }

        private static ShopDesk DeskOver(IAppStore store, ShopBook book) => new(new Books(book), store, () => DailySamples.Noon);

        private static Gold GoldIn(ShopSample sample) => sample switch
        {
            ShopSample.Owned or ShopSample.PackBought or ShopSample.SkinInReach or ShopSample.SkinGot => new Gold(2450),
            _ => new Gold(1250),
        };

        private static StorePrice Dollars(string text, long cents) => new(text, new Money(new CurrencyCode("USD"), cents), decimals: 2);

        /// <summary>A price as Google gives it: its words, and its amount in millionths.</summary>
        private static StorePrice Rupiah(string text, long units) => StorePrice.FromTheStore(text, units * 1_000_000, "IDR", decimals: 2)
            .TryGet(out StorePrice? price) ? price : throw new InvalidOperationException("The sample's price is none: " + text);

        /// <summary>What the sample's store asks.</summary>
        private static StorePrices PricesIn(ShopSample sample) => sample is ShopSample.LongPrices or ShopSample.SkinAtLongPrices ? LongPrices : Prices;

        private static ShopBook BookOf(ShopSample sample) => sample switch
        {
            ShopSample.Owned => ShopBook.Empty.WithStarterPack(StarterPackMark.Bought).WithSpending(OnRemoveAds),
            ShopSample.PackBought => ShopBook.Empty.WithStarterPack(StarterPackMark.Bought),
            ShopSample.AdsRemoved => ShopBook.Empty.WithStarterPack(StarterPackMark.Seen).WithSpending(OnRemoveAds),
            _ => ShopBook.Empty,
        };

        private sealed class Books : IShopBooks
        {
            private ShopBook _book;

            public Books(ShopBook book) => _book = book;

            public Option<ShopBook> Read() => Option.Some(_book);

            public void Write(ShopBook book) => _book = book;
        }

        /// <summary>A store that gives the design's prices at once, and says of purchases what its sample is about; where the sample is not about one that is paid later, its own window never closes.</summary>
        private sealed class Store : IAppStore
        {
            private readonly ShopSample _sample;

            public Store(ShopSample sample) => _sample = sample;

            public Action HasNews { get; set; } = () => { };

            public void AskForPrices(Action<Option<StorePrices>> answered)
            {
                if (_sample != ShopSample.Asking)
                {
                    answered(_sample == ShopSample.NoAnswer ? Option.None<StorePrices>() : Option.Some(PricesIn(_sample)));
                }
            }

            public void Buy(StoreProduct product, Action<PurchaseEnd> ended)
            {
                if (_sample == ShopSample.PaidLater)
                {
                    ended(new PurchaseEnd.PaidLater());
                }
            }

            public void AskForPurchases(Action<Option<ReadOnlyArray<StorePurchase>>> answered) => answered(_sample switch
            {
                ShopSample.Restored => Option.Some(ReadOnlyArray.Of(new StorePurchase(StoreProduct.StarterPack, new PurchaseId("sample"), PurchaseState.Settled))),
                ShopSample.StoreSilent => Option.None<ReadOnlyArray<StorePurchase>>(),
                _ => Option.Some(ReadOnlyArray.Empty<StorePurchase>()),
            });

            public void Settle(StorePurchase purchase)
            {
            }
        }
    }
}
