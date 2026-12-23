using System;
using System.Linq;
using PuzzleCore;
using PuzzleMeta;

namespace CoveredLot.Core.Shop
{
    /// <summary>
    /// The shop's amounts of gold, as P14's simulator set them (docs/grilling/p14/economy-sim.md). They are the lead's proposal
    /// until the user approves them at P14's gate.
    /// </summary>
    public static class ShopGold
    {
        /// <summary>The packs of gold, from the smallest.</summary>
        public static ReadOnlyArray<StoreProduct> Packs { get; } = ReadOnlyArray.Of(
            StoreProduct.SmallGold, StoreProduct.MediumGold, StoreProduct.LargeGold, StoreProduct.HugeGold);

        /// <summary>The skins that gold buys, in the shop's order.</summary>
        public static ReadOnlyArray<LotSkin> SkinsForGold { get; } = ReadOnlyArray.Of(LotSkin.Asphalt, LotSkin.Sandstone, LotSkin.Brick);

        /// <summary>What each of them costs.</summary>
        public static Gold SkinPrice { get; } = new(2100);

        public static bool IsForGold(LotSkin skin) => SkinsForGold.Contains(skin);

        /// <summary>The gold a purchase brings: none with Remove Ads.</summary>
        public static Gold In(StoreProduct product) => product switch
        {
            StoreProduct.StarterPack => new Gold(1200),
            StoreProduct.SmallGold => new Gold(600),
            StoreProduct.MediumGold => new Gold(1700),
            StoreProduct.LargeGold => new Gold(3600),
            StoreProduct.HugeGold => new Gold(7800),
            StoreProduct.RemoveAds => new Gold(0),
            _ => throw new ArgumentOutOfRangeException(nameof(product), product, "The shop sells no such product."),
        };
    }
}
