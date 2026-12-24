using System;
using CoveredLot.Core.Online;
using PuzzleCore;

namespace CoveredLot.Core.Shop
{
    /// <summary>
    /// The shop's products as the phone's store has them: the name each is made with there, which can never be changed nor
    /// used again, and which of them last.
    /// </summary>
    public static class StoreProducts
    {
        /// <summary>Everything the shop sells for money.</summary>
        public static ReadOnlyArray<StoreProduct> All { get; } = ReadOnlyArray.Of(
            StoreProduct.StarterPack, StoreProduct.SmallGold, StoreProduct.MediumGold, StoreProduct.LargeGold, StoreProduct.HugeGold, StoreProduct.RemoveAds);

        /// <summary>What is the player's for good once it is bought, on every phone of theirs. The rest is used up and can be bought again.</summary>
        public static ReadOnlyArray<StoreProduct> Lasting { get; } = ReadOnlyArray.Of(StoreProduct.StarterPack, StoreProduct.RemoveAds);

        /// <summary>The product's name at the store. It says nothing of an amount or a price, which may change.</summary>
        public static string NameOf(StoreProduct product) => product switch
        {
            StoreProduct.StarterPack => "starter_pack",
            StoreProduct.SmallGold => "gold_small",
            StoreProduct.MediumGold => "gold_medium",
            StoreProduct.LargeGold => "gold_large",
            StoreProduct.HugeGold => "gold_huge",
            StoreProduct.RemoveAds => "remove_ads",
            _ => throw new ArgumentOutOfRangeException(nameof(product), product, "The store has no name for this product."),
        };

        /// <summary>The product with this name at the store; None for a name that is none of the shop's.</summary>
        public static Option<StoreProduct> Named(string name) => WireNames.Named(All, NameOf, name);
    }
}
