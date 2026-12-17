using CoveredLot.Core;
using CoveredLot.Core.Online;
using PuzzleCore.Jam;
using PuzzleCore.Records;
using PuzzleCore.Validation;

namespace CoveredLotCloud
{
    /// <summary>
    /// What the record of a Daily Lot counted attempt claims, judged by the checks that need neither the pool nor the
    /// player's record. Closed set: refused at the first of those checks it failed, in <see cref="DailyRefusal"/>'s order
    /// (malformed, an unsupported version, not daily, too late, or a day after today, which is an unknown board), or a
    /// claim on today or yesterday. A day after today is refused before the pool is read, so that no record can test a guess
    /// against a board not yet served.
    /// </summary>
    public abstract record DailyClaim
    {
        private DailyClaim()
        {
        }

        /// <summary>The record changes nothing: the first check it failed.</summary>
        public sealed record Refused(DailyRefusal Reason) : DailyClaim;

        /// <summary>The record, read, and the day whose level it names: today or yesterday.</summary>
        public sealed record OnDay(DailyDay Day, ActionRecord<Exit> Record) : DailyClaim;

        /// <summary>
        /// The claim of the record's text. A record is read as the engine's validator reads one, so that this check and the
        /// replay agree on what is malformed: a day's counted attempt is sent by the end of the next UTC day.
        /// </summary>
        public static DailyClaim Of(string recordJson, DailyDay today)
        {
            if (recordJson.Length > LotReplayValidator.MaxRecordLength)
            {
                return new Refused(DailyRefusal.Malformed);
            }

            ActionRecord<Exit> record;
            switch (RecordJson.Read(recordJson, ExitJson.Instance))
            {
                case RecordReadResult<Exit>.Read read:
                    record = read.Record;
                    break;
                case RecordReadResult<Exit>.UnsupportedVersion:
                    return new Refused(DailyRefusal.UnsupportedVersion);
                case RecordReadResult<Exit>.Invalid:
                    return new Refused(DailyRefusal.Malformed);
                case var other:
                    throw new UnknownEngineCaseException(other);
            }

            if (record.RulesVersion != LotText.RulesVersion)
            {
                return new Refused(DailyRefusal.UnsupportedVersion);
            }

            if (record.Mode != PlayMode.DailyProof || !DailyLevel.DayKeyOf(record.Level).TryGet(out string? dayKey)
                || !DailyDay.Parse(dayKey).TryGet(out DailyDay day))
            {
                return new Refused(DailyRefusal.NotDaily);
            }

            if (day < today.Plus(-1))
            {
                return new Refused(DailyRefusal.TooLate);
            }

            return day > today ? new Refused(DailyRefusal.UnknownBoard) : new OnDay(day, record);
        }
    }
}
