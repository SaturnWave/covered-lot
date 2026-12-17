namespace CoveredLot.Core.Online
{
    /// <summary>
    /// Why the Cloud Code module refused a won level's record (Q171): the first of its checks the record failed, in this
    /// order. Closed set. The module judges with it and the phone reads it back, each with the names
    /// <see cref="WinAnswerJson"/> spells.
    /// </summary>
    public enum Refusal
    {
        /// <summary>The text is not a pc-record the engine's validator reads: too long, not JSON, not Jam, or not the contract's shape.</summary>
        Malformed,

        /// <summary>A pc-record format version or a rules version the engine does not implement.</summary>
        UnsupportedVersion,

        /// <summary>No form lists the record's level, or the level the record names has another fingerprint.</summary>
        UnknownLevel,

        /// <summary>The record is of another mode than Campaign.</summary>
        NotCampaign,

        /// <summary>The attempt refuses one of the record's actions, and the replay stops there.</summary>
        InvalidReplay,

        /// <summary>Every action replays, but the attempt is not won.</summary>
        NotWon,
    }
}
