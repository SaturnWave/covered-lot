namespace CoveredLot.Core.Online
{
    /// <summary>
    /// Why the Cloud Code module refused the record of a Daily Lot counted attempt (SubmitDaily): the first of its checks the
    /// record failed, in this order. Closed set. A refused record changes nothing. The module judges with it and the phone
    /// reads it back, each with the names <see cref="DailyAnswerJson"/> spells.
    /// </summary>
    public enum DailyRefusal
    {
        /// <summary>The text is not a pc-record the engine's validator reads: too long, not JSON, not Jam, or not the contract's shape.</summary>
        Malformed,

        /// <summary>A pc-record format version or a rules version the engine does not implement.</summary>
        UnsupportedVersion,

        /// <summary>The record is not of DailyProof mode, or its level is no day's daily level (<see cref="DailyLevel"/>).</summary>
        NotDaily,

        /// <summary>The record's day ended more than a day ago: a day's counted attempt is sent by the end of the next UTC day.</summary>
        TooLate,

        /// <summary>
        /// The record's day is after today, the pool holds no board for it, or its board has another fingerprint. A day after
        /// today is refused before the pool is read, so a record cannot test a guess against a board not yet served.
        /// </summary>
        UnknownBoard,

        /// <summary>The player never opened the day's counted attempt, which their first GetDaily of the day opens.</summary>
        NotOpened,

        /// <summary>The player's counted attempt of the day is counted already; later tries are practice.</summary>
        AlreadyCounted,

        /// <summary>The attempt refuses one of the record's actions, such as a spare, a rewind or Insight, and the replay stops there.</summary>
        InvalidReplay,

        /// <summary>Every action replays, but the attempt is still in play: neither won, failed nor conceded.</summary>
        NotFinished,
    }
}
