namespace CoveredLot.Core.Navigation
{
    /// <summary>How far the player is, on the page of a duel's result, with never meeting its opponent again. Closed set.</summary>
    public enum OpponentBlock
    {
        /// <summary>They have not asked for it.</summary>
        None,

        /// <summary>A slip tells them what it means and asks whether they are sure.</summary>
        Asks,

        /// <summary>The server is being told.</summary>
        Sending,

        /// <summary>No answer came: the server does not know of it.</summary>
        NoConnection,

        /// <summary>The server keeps it.</summary>
        Blocked,
    }
}
