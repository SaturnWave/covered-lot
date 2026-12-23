namespace CoveredLot.Core.Shop
{
    /// <summary>What the shop sells for money (Q107 to Q109). Closed set.</summary>
    public enum StoreProduct
    {
        /// <summary>Gold and the SLATE skin, once per player.</summary>
        StarterPack,

        /// <summary>The smallest of the four packs of gold, whose rate gives a gold price its worth in money.</summary>
        SmallGold,

        MediumGold,

        LargeGold,

        HugeGold,

        /// <summary>No more ads between the levels.</summary>
        RemoveAds,
    }
}
