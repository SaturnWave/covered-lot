namespace CoveredLot.Core.Navigation
{
    /// <summary>
    /// How far the player is, on the page of a duel's result, with never meeting its opponent again. Whether it is done, the
    /// result itself tells (<see cref="Online.DuelTalk.IsBlocked"/>). Closed set.
    /// </summary>
    public enum OpponentBlock
    {
        /// <summary>They are not asking for it.</summary>
        None,

        /// <summary>A slip tells them what it means and asks whether they are sure.</summary>
        Asks,

        /// <summary>The server is being told.</summary>
        Sending,

        /// <summary>No answer came: the server does not know of it.</summary>
        NoConnection,
    }
}
