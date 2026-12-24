using System;
using CoveredLot.Core.Development;
using CoveredLot.Core.Shop;
using PuzzleCore;

namespace CoveredLot.Core.Tests.Support
{
    /// <summary>The store that behaves as Google Play does (<see cref="MemoryGoogle"/>), as the shop's desk asks one.</summary>
    internal sealed class MemoryPlayStore : MemoryGoogle, IAppStore
    {
        public Action HasNews { get; set; } = () => { };

        public override IAppStore ForAStartedGame() => this;

        public void AskForPrices(Action<Option<StorePrices>> answered)
        {
            Option<StorePrices> prices = IsReachable ? Option.Some(ShopSamples.Prices) : Option.None<StorePrices>();
            PutOnItsWay(() => answered(prices));
        }

        public void Buy(StoreProduct product, Action<PurchaseEnd> ended)
        {
            PurchaseEnd end = EndOf(product);
            PutOnItsWay(() => ended(end));
        }

        public void AskForPurchases(Action<Option<ReadOnlyArray<StorePurchase>>> answered)
        {
            Option<ReadOnlyArray<StorePurchase>> all = IsReachable ? Option.Some(There) : Option.None<ReadOnlyArray<StorePurchase>>();
            PutOnItsWay(() => answered(all));
        }

        public void Settle(StorePurchase purchase)
        {
            if (purchase.Product is StoreProduct.StarterPack or StoreProduct.RemoveAds)
            {
                HearThatItIsTheirs(purchase.Id);
            }
            else
            {
                HearThatItIsUsedUp(purchase.Id);
            }
        }

        protected override void NobodyListens() => HasNews = () => { };

        protected override void Tell(StorePurchase paidLate) => HasNews();
    }
}
