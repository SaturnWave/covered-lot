using System;
using CoveredLot.Core;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Online;
using CoveredLot.Core.Session;
using PuzzleCore.Play;
using PuzzleCore.Records;
using PuzzleCore.Validation;

namespace CoveredLotCloud
{
    /// <summary>
    /// What replaying a counted attempt's record found. Closed set: refused (an action the attempt refuses, or an attempt
    /// still in play), or finished, with the attempt's result.
    /// </summary>
    public abstract record DailyJudgement
    {
        private DailyJudgement()
        {
        }

        public sealed record Refused(DailyRefusal Reason) : DailyJudgement;

        public sealed record Finished(DailyResult Result) : DailyJudgement;

        /// <summary>
        /// Replays the record of a counted attempt against its day's board, which the pool served and whose fingerprint the
        /// record names: the engine's validator replays its actions around that one board (<see cref="HandMadeLotLevels"/>).
        /// Nothing is generated on the server. A finished attempt's peak is the replay's events folded as the phone folds
        /// them (<see cref="Peak.After"/>), and its par is the board's. DailyProof allows moves and a concession only, so
        /// the attempt refuses a spare, a rewind or Insight. The validator reads the record as <see cref="DailyClaim"/> did,
        /// and the board has the fingerprint the record names, so nothing a record holds makes this throw: a throw is a defect
        /// of the module or of the pool.
        /// </summary>
        public static DailyJudgement Of(string recordJson, LevelRef level, DailyBoard board)
        {
            var validator = new LotReplayValidator(new HandMadeLotLevels(new HandMadeLotLevel(level.Pack, level.Level, board.Level)));
            if (!(validator.Check(recordJson) is LotCheck.Replayed replayed))
            {
                throw new InvalidOperationException("A daily record that was read, naming its board's fingerprint, did not replay.");
            }

            return replayed.Report.Verdict switch
            {
                ReplayVerdict.Valid => Ended(replayed, board.Par),
                ReplayVerdict.Invalid => new Refused(DailyRefusal.InvalidReplay),
                ReplayVerdict.UnknownLevel or ReplayVerdict.UnsupportedVersion or ReplayVerdict.Malformed =>
                    throw new InvalidOperationException("A replay gave a verdict that only the validator's reading gives."),
                var other => throw new UnknownEngineCaseException(other),
            };
        }

        /// <summary>
        /// The judgement of a replay that the engine took. A win below the board's par throws: the par is the lowest peak over
        /// every winning order, so the pool's par is wrong, and the phone would refuse to read such a result.
        /// </summary>
        private static DailyJudgement Ended(LotCheck.Replayed replayed, PeakPar par)
        {
            Peak peak = default(Peak).After(replayed.Report.Events);
            return LotFinalPosition.EndOf(replayed.Attempt) switch
            {
                AttemptEnd.Won when peak.Bays.Value < par.Bays.Value =>
                    throw new InvalidOperationException("A win reached a peak below the board's par, which the pool's tool got wrong."),
                AttemptEnd.Won => new Finished(new DailyResult(DailyEnd.Won, peak, par)),
                AttemptEnd.Failed => new Finished(new DailyResult(DailyEnd.Failed, peak, par)),
                AttemptEnd.Conceded => new Finished(new DailyResult(DailyEnd.Conceded, peak, par)),
                AttemptEnd.InPlay => new Refused(DailyRefusal.NotFinished),
                var other => throw new ArgumentOutOfRangeException(nameof(replayed), other, "Not an end of a replayed attempt."),
            };
        }
    }
}
