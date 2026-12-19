using CoveredLot.Core;
using CoveredLot.Core.Online;
using PuzzleCore.Jam;
using PuzzleCore.Records;
using PuzzleCore.Validation;

namespace CoveredLotCloud
{
    /// <summary>
    /// What the record of a duel's attempt claims, judged by the checks that need neither the duel nor the player's record.
    /// Closed set: refused at the first of those checks it failed, in <see cref="DuelRefusal"/>'s order (malformed, an
    /// unsupported version, or no duel's record), or a claim on the duel whose level the record names.
    /// </summary>
    public abstract record DuelClaim
    {
        private DuelClaim()
        {
        }

        /// <summary>The record changes nothing: the first check it failed.</summary>
        public sealed record Refused(DuelRefusal Reason) : DuelClaim;

        /// <summary>The record, read, and the duel its level names (<see cref="DuelLevel"/>).</summary>
        public sealed record OnDuel(DuelId Duel, ActionRecord<Exit> Record) : DuelClaim;

        /// <summary>
        /// The claim of the record's text. A record is read as the engine's validator reads one, so that this check and the
        /// replay agree on what is malformed. A duel's record is of Competitive mode, where the engine refuses every booster
        /// (K7), and names the duel's level.
        /// </summary>
        public static DuelClaim Of(string recordJson)
        {
            if (recordJson.Length > LotReplayValidator.MaxRecordLength)
            {
                return new Refused(DuelRefusal.Malformed);
            }

            ActionRecord<Exit> record;
            switch (RecordJson.Read(recordJson, ExitJson.Instance))
            {
                case RecordReadResult<Exit>.Read read:
                    record = read.Record;
                    break;
                case RecordReadResult<Exit>.UnsupportedVersion:
                    return new Refused(DuelRefusal.UnsupportedVersion);
                case RecordReadResult<Exit>.Invalid:
                    return new Refused(DuelRefusal.Malformed);
                case var other:
                    throw new UnknownEngineCaseException(other);
            }

            if (record.RulesVersion != LotText.RulesVersion)
            {
                return new Refused(DuelRefusal.UnsupportedVersion);
            }

            return record.Mode == PlayMode.Competitive && DuelLevel.DuelOf(record.Level).TryGet(out DuelId? duel)
                ? new OnDuel(duel, record)
                : new Refused(DuelRefusal.NotDuel);
        }
    }
}
