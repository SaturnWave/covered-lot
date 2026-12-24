using System;
using PuzzleMeta;

namespace CoveredLot.Core.Shop
{
    /// <summary>
    /// What each product costs in US dollars, before a store writes it in the player's own currency (Q107 to Q109). What a
    /// player has spent is counted in these (Q122), so that it comes to the same wherever they buy.
    /// </summary>
    public static class BasePrice
    {
        private static readonly CurrencyCode Dollars = new("USD");

        /// <summary>No money.</summary>
        public static Money Nothing { get; } = new(Dollars, 0);

        public static Money Of(StoreProduct product) => new(Dollars, CentsOf(product));

        private static long CentsOf(StoreProduct product) => product switch
        {
            StoreProduct.StarterPack => 199,
            StoreProduct.SmallGold => 199,
            StoreProduct.MediumGold => 499,
            StoreProduct.LargeGold => 999,
            StoreProduct.HugeGold => 1999,
            StoreProduct.RemoveAds => 499,
            _ => throw new ArgumentOutOfRangeException(nameof(product), product, "The shop sells no such product."),
        };
    }
}
