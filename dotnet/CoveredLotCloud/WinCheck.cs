using System;
using CoveredLot.Core;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Online;
using CoveredLot.Core.Session;
using PuzzleCore.Jam;
using PuzzleCore.Play;
using PuzzleCore.Records;
using PuzzleCore.Rules;
using PuzzleCore.Validation;

namespace CoveredLotCloud
{
    /// <summary>
    /// Judges one record. The engine's validator reads it, finds its level among the levels the forms list, and replays its
    /// actions; the module then wants Campaign and a win. A won attempt's peak is the replay's events folded as the phone
    /// folds them (<see cref="Peak.After"/>), and its stars come from that peak and the level's par by the game's own rule
    /// (<see cref="Stars.For"/>). Each answer is a value: nothing a record holds makes this throw.
    /// </summary>
    public sealed class WinCheck
    {
        private readonly ServerLevels _levels;

        public WinCheck(ServerLevels levels) => _levels = levels;

        public WinVerdict Judge(string recordJson) =>
            _levels.Validator.Check(recordJson) switch
            {
                LotCheck.Malformed => new WinVerdict.Refused(Refusal.Malformed),
                LotCheck.UnsupportedVersion => new WinVerdict.Refused(Refusal.UnsupportedVersion),
                LotCheck.UnknownLevel => new WinVerdict.Refused(Refusal.UnknownLevel),
                LotCheck.Replayed replayed => JudgeReplay(recordJson, replayed),
                var other => throw new UnknownEngineCaseException(other),
            };

        private WinVerdict JudgeReplay(string recordJson, LotCheck.Replayed replayed)
        {
            if (replayed.Attempt.Mode != PlayMode.Campaign)
            {
                return new WinVerdict.Refused(Refusal.NotCampaign);
            }

            return replayed.Report.Verdict switch
            {
                ReplayVerdict.Valid { Outcome: Outcome.Won } => Accepted(recordJson, replayed.Report),
                ReplayVerdict.Valid => new WinVerdict.Refused(Refusal.NotWon),
                ReplayVerdict.Invalid => new WinVerdict.Refused(Refusal.InvalidReplay),
                ReplayVerdict.UnknownLevel or ReplayVerdict.UnsupportedVersion or ReplayVerdict.Malformed =>
                    throw new InvalidOperationException("A replay gave a verdict that only the validator's reading gives."),
                var other => throw new UnknownEngineCaseException(other),
            };
        }

        /// <summary>
        /// The verdict of a won replay. The validator has read the record and found its level, so the record reads again and
        /// the module holds its level's par; a failure of either is a defect of this code, not of the record.
        /// </summary>
        private WinVerdict Accepted(string recordJson, ReplayReport report)
        {
            if (!(RecordJson.Read(recordJson, ExitJson.Instance) is RecordReadResult<Exit>.Read read)
                || !_levels.ParOf(read.Record.Level).TryGet(out PeakPar par))
            {
                throw new InvalidOperationException("A record the validator replayed names no level the module holds.");
            }

            Peak peak = default(Peak).After(report.Events);
            return new WinVerdict.Accepted(read.Record.Level, peak, Stars.For(peak, par));
        }
    }
}
