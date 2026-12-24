using PuzzleClient;
using PuzzleCore;
using PuzzleMeta;
using SharedClient;

namespace CoveredLot.Core.Shop
{
    /// <summary>
    /// What the player has paid for in the phone's store (Q122): the products' base prices added up, when they last paid, and
    /// whether that removes the ads between levels: it does once Remove Ads is theirs, and by itself once the sum reaches its
    /// price (K24). Immutable.
    /// </summary>
    public sealed class Spending
    {
        internal Spending(Money sum, Option<UtcInstant> lastPurchase, AdEntitlement ads)
        {
            Sum = sum;
            LastPurchase = lastPurchase;
            Ads = ads;
        }

        /// <summary>A player's who has bought nothing.</summary>
        public static Spending None { get; } = new(BasePrice.Nothing, Option.None<UtcInstant>(), AdEntitlement.Standard);

        /// <summary>The base prices of all they bought, on this phone or restored to it.</summary>
        public Money Sum { get; }

        /// <summary>When they last bought something on this phone; None before the first time.</summary>
        public Option<UtcInstant> LastPurchase { get; }

        /// <summary>Whether ads come between the player's levels, and if not, why.</summary>
        public AdEntitlement Ads { get; }

        /// <summary>The player has bought the product.</summary>
        internal Spending WithBought(StoreProduct product, UtcInstant now) => With(product, Option.Some(now));

        /// <summary>A product the player bought before, nobody knows when, is back on this phone.</summary>
        internal Spending WithRestored(StoreProduct product) => With(product, LastPurchase);

        private Spending With(StoreProduct product, Option<UtcInstant> lastPurchase)
        {
            var sum = new Money(Sum.Currency, Sum.MinorUnits + BasePrice.Of(product).MinorUnits);
            return new Spending(sum, lastPurchase, AdsWith(product, sum));
        }

        /// <summary>
        /// Whether ads come once the product is paid for too. Once they are removed they stay so, also for a player whose sum
        /// reached a price that Remove Ads had before: only a refund brings them back.
        /// </summary>
        private AdEntitlement AdsWith(StoreProduct product, Money sum)
        {
            if (product != StoreProduct.RemoveAds && Ads != AdEntitlement.Standard)
            {
                return Ads;
            }

            RemoveAdsPurchase purchase = product == StoreProduct.RemoveAds ? RemoveAdsPurchase.Owned : RemoveAdsPurchase.NotOwned;
            return RemoveAds.EntitlementOf(new RemoveAdsState(purchase, netSpend: sum, price: BasePrice.Of(StoreProduct.RemoveAds)));
        }
    }
}
