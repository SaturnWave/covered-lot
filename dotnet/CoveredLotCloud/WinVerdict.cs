using CoveredLot.Core.Session;
using PuzzleCore.Records;

namespace CoveredLotCloud
{
    /// <summary>Why the module refused a record: the first check it failed, in this order. Closed set.</summary>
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

    /// <summary>What the module found for one record. Closed set: accepted, or refused at the first check it failed.</summary>
    public abstract record WinVerdict
    {
        private WinVerdict()
        {
        }

        /// <summary>A won attempt at a level a form lists: the level, the attempt's peak, and the stars of that peak against the level's par.</summary>
        public sealed record Accepted(LevelRef Level, Peak Peak, StarRating Stars) : WinVerdict;

        public sealed record Refused(Refusal Reason) : WinVerdict;
    }
}
