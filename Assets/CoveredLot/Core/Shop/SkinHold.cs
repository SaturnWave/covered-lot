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

        /// <summary>The Daily Lot gives it for days solved, more than the player has yet (Q103).</summary>
        ForDays,
    }
}
