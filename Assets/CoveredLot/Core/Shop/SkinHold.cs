namespace CoveredLot.Core.Shop
{
    /// <summary>How a skin stands with the player. Closed set.</summary>
    public enum SkinHold
    {
        /// <summary>Gold buys it.</summary>
        ForGold,

        /// <summary>It is the player's, and their lots have another.</summary>
        Theirs,

        /// <summary>The player's lots have it.</summary>
        InUse,
    }
}
