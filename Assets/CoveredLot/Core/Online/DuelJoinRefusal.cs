namespace CoveredLot.Core.Online
{
    /// <summary>
    /// Why JoinFriendDuel gave no attempt to play, in the order of the module's checks (docs/duel-server.md): the first that
    /// holds is the answer. Closed set.
    /// </summary>
    public enum DuelJoinRefusal
    {
        /// <summary>
        /// The text is no code, or no friend duel has it: none ever did, its first player deleted their online data, or the
        /// duel is gone, 30 days after it ended.
        /// </summary>
        UnknownCode,

        /// <summary>The code is the player's own, which a friend must type.</summary>
        OwnCode,

        /// <summary>A friend took the duel with the code before, which is good for one (Q196): another player, or this one, whose attempt is over.</summary>
        Taken,

        /// <summary>No friend typed the code within its 7 days, so the duel is void.</summary>
        Expired,

        /// <summary>The player has another attempt open, which comes first (Q193: one at a time). The code stays good.</summary>
        AttemptOpen,
    }
}
