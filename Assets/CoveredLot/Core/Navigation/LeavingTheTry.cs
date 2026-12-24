namespace CoveredLot.Core.Navigation
{
    /// <summary>What becomes of a try at the Daily Lot, or in a duel, the player leaves in play. Closed set.</summary>
    public enum LeavingTheTry
    {
        /// <summary>The first try at the Daily Lot stays open, to go on with until the day is over; it can also be given up.</summary>
        StaysOpen,

        /// <summary>A later try is over, and its moves are lost.</summary>
        IsLost,

        /// <summary>The one try in a duel stays open, to go on with until it must be sent; it can also be given up.</summary>
        DuelStaysOpen,
    }
}
