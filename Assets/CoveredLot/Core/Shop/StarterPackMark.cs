namespace CoveredLot.Core.Shop
{
    /// <summary>What the phone keeps of the starter pack (Q107). Closed set.</summary>
    public enum StarterPackMark
    {
        /// <summary>The player has not seen it in the shop yet, so it is marked as new.</summary>
        NotSeen,

        Seen,

        /// <summary>It is the player's, its skin with it, and the shop shows it no more.</summary>
        Bought,
    }
}
