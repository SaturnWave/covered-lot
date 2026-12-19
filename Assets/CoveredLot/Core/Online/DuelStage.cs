namespace CoveredLot.Core.Online
{
    /// <summary>
    /// Where a duel stands (docs/duel-server.md): the first player plays, their result waits for a second player, the second
    /// plays, and the duel ends with the two results compared; or it ends void, with no result and no rating change. Closed
    /// set, in the order a duel moves through it. The module moves a duel on by the server's clock when nobody acts (its
    /// DuelProgress), since Core reads no clock.
    /// </summary>
    public enum DuelStage
    {
        /// <summary>The first player's attempt is open: sent within 24 hours, or it counts as a concession (Q193).</summary>
        FirstPlaying,

        /// <summary>
        /// The first player's result is in, hidden from everyone, and waits up to 7 days for a second player (Q193): one the
        /// pairing finds in a rated duel, the friend with the code in a friend duel.
        /// </summary>
        Waiting,

        /// <summary>The second player's attempt is open: sent within 24 hours, or it counts as a concession (Q193).</summary>
        SecondPlaying,

        /// <summary>Both results are in and compared (<see cref="DuelRules.Compare"/>).</summary>
        Ended,

        /// <summary>Void: no second player took the first result within 7 days (Q193). No rating changes.</summary>
        Unanswered,

        /// <summary>Void: one of its players deleted their online data before it ended (Q115). No rating changes.</summary>
        Withdrawn,
    }
}
