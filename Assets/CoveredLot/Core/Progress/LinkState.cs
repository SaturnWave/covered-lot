namespace CoveredLot.Core.Progress
{
    /// <summary>How far a phone's link with the copy of its player's progress has come (docs/play-games.md). Closed set.</summary>
    public enum LinkState
    {
        /// <summary>The player has not connected Google Play Games here, or it is connected no more: the phone sends nothing.</summary>
        NotLinked,

        /// <summary>It is connected, and the phone has not taken in yet what is kept of the player. Before that it sends nothing.</summary>
        NotMet,

        /// <summary>The phone has its share in the copy, and sends what changes here.</summary>
        Met,
    }
}
