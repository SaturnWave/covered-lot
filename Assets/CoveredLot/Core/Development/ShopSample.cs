namespace CoveredLot.Core.Development
{
    /// <summary>How the shop stands for the design's player in a sample of its pages (<see cref="ShopSamples"/>). Closed set.</summary>
    public enum ShopSample
    {
        /// <summary>The shop as it first opens: the starter pack, not seen yet, the gold, four skins and Remove Ads.</summary>
        Page,

        /// <summary>The same for a player who has not won level 20: no starter pack yet.</summary>
        BeforeTheStarterPack,

        /// <summary>The starter pack bought, and Remove Ads still on sale.</summary>
        PackBought,

        /// <summary>Remove Ads bought, and the starter pack still on sale.</summary>
        AdsRemoved,

        /// <summary>Both bought: the gold stands first, over five skins.</summary>
        Owned,

        /// <summary>While the player cannot buy for money.</summary>
        MoneyOff,

        /// <summary>The same with the starter pack's skin, bought before.</summary>
        MoneyOffWithFiveSkins,

        /// <summary>The store is asked for its prices.</summary>
        Asking,

        /// <summary>The store did not answer.</summary>
        NoAnswer,

        /// <summary>The player is in the store's own window.</summary>
        AtTheStore,

        /// <summary>The slip after purchases came back to this phone.</summary>
        Restored,

        /// <summary>The slip when none was missing.</summary>
        NothingMissing,

        /// <summary>The slip when the store did not say what the player has bought.</summary>
        StoreSilent,

        /// <summary>The slip after the player chose at the store to pay later.</summary>
        PaidLater,

        /// <summary>A skin looked at whose price the player's gold does not reach.</summary>
        Skin,

        /// <summary>The same with more gold than it costs.</summary>
        SkinInReach,

        /// <summary>The same while the player cannot buy for money: no worth in money stands beside the price.</summary>
        SkinWithMoneyOff,

        /// <summary>The skin just got: the player's lots have it.</summary>
        SkinGot,

        /// <summary>A ground of the Daily Lot looked at, TIMBER, of whose 30 days the player has 23.</summary>
        Ground,

        /// <summary>The same for MARBLE, which takes 100.</summary>
        GroundOfAHundred,

        /// <summary>The same for BRASS, which takes a year.</summary>
        GroundOfAYear,

        /// <summary>COBBLE looked at, which the player has earned.</summary>
        GroundEarned,

        /// <summary>The same for TIMBER, whose stub has the most holes beside its stamp.</summary>
        GroundOfAMonthEarned,

        /// <summary>The same for BRASS, whose stub has the stamp alone.</summary>
        GroundOfAYearEarned,

        /// <summary>COBBLE looked at and put in use.</summary>
        GroundInUse,
    }
}
