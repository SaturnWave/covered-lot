namespace CoveredLot.Core.Navigation
{
    /// <summary>What a page of the duels says over itself, about the duel the player asked for. Closed set.</summary>
    public enum DuelNotice
    {
        None,

        /// <summary>The server is being asked for a duel.</summary>
        Asking,

        /// <summary>No answer came: a duel needs the internet.</summary>
        NoConnection,

        /// <summary>Three of the player's results wait for a rival (Q193), and there is no rival's result to play against.</summary>
        Full,

        /// <summary>The game has no lot for a new duel right now.</summary>
        NoLot,

        /// <summary>The server did not take the try the player has just ended, and has no such duel of theirs.</summary>
        NotCounted,
    }
}
