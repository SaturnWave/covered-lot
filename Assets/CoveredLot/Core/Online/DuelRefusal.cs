namespace CoveredLot.Core.Online
{
    /// <summary>
    /// Why the module refused the record of a duel's attempt, in the order of its checks (docs/duel-server.md): the first
    /// check that fails is the answer. Closed set.
    /// </summary>
    public enum DuelRefusal
    {
        /// <summary>The record is no record the engine reads, or longer than a record may be.</summary>
        Malformed,

        /// <summary>The record is of a version of the record, or of the rules, that the module does not judge.</summary>
        UnsupportedVersion,

        /// <summary>The record is not of Competitive mode, or its level is no duel's level (<see cref="DuelLevel"/>).</summary>
        NotDuel,

        /// <summary>No duel of the player's has the record's level: there is no such duel, or the player does not play in it.</summary>
        UnknownDuel,

        /// <summary>The record's fingerprint is not the duel's board's.</summary>
        UnknownBoard,

        /// <summary>The player's attempt in the duel was counted before.</summary>
        AlreadySent,

        /// <summary>The player's attempt was not sent in its time, and counts as a concession (Q193).</summary>
        TooLate,

        /// <summary>The replay takes an action that the attempt refuses.</summary>
        InvalidReplay,

        /// <summary>The replay ends with the attempt still in play.</summary>
        NotFinished,
    }
}
