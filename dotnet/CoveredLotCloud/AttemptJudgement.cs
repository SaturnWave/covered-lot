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
    /// What replaying the record of a counted attempt on a pool's board found: a Daily Lot's or a duel's, which differ only
    /// in the checks before the replay (<see cref="DailyClaim"/>, <see cref="DuelClaim"/>). Closed set: refused, with the
    /// fault (an action the attempt refuses, or an attempt still in play), or finished, with the attempt's result.
    /// </summary>
    public abstract record AttemptJudgement
    {
        private AttemptJudgement()
        {
        }

        public sealed record Refused(AttemptFault Fault) : AttemptJudgement;

        public sealed record Finished(DailyResult Result) : AttemptJudgement;

        /// <summary>
        /// Replays the record of a counted attempt against its board, which the pool served and whose fingerprint the record
        /// names: the engine's validator replays its actions around that one board (<see cref="HandMadeLotLevels"/>). Nothing
        /// is generated on the server. A finished attempt's peak is the replay's events folded as the phone folds them
        /// (<see cref="Peak.After"/>), and its par is the board's. Outside Campaign the engine allows moves and a concession
        /// only (K7), so in DailyProof and Competitive mode alike the attempt refuses a spare, a rewind or Insight. The
        /// validator reads the record as the claim did (<see cref="DailyClaim"/>, <see cref="DuelClaim"/>), and the board has
        /// the fingerprint the record names, so nothing a record holds makes this throw: a throw is a defect of the module or
        /// of the pool.
        /// </summary>
        public static AttemptJudgement Of(string recordJson, LevelRef level, PoolBoard board)
        {
            var validator = new LotReplayValidator(new HandMadeLotLevels(new HandMadeLotLevel(level.Pack, level.Level, board.Level)));
            if (!(validator.Check(recordJson) is LotCheck.Replayed replayed))
            {
                throw new InvalidOperationException("A record that was read, naming its board's fingerprint, did not replay.");
            }

            return replayed.Report.Verdict switch
            {
                ReplayVerdict.Valid => Ended(replayed, board.Par),
                ReplayVerdict.Invalid => new Refused(AttemptFault.InvalidReplay),
                ReplayVerdict.UnknownLevel or ReplayVerdict.UnsupportedVersion or ReplayVerdict.Malformed =>
                    throw new InvalidOperationException("A replay gave a verdict that only the validator's reading gives."),
                var other => throw new UnknownEngineCaseException(other),
            };
        }

        /// <summary>
        /// The judgement of a replay that the engine took. A win below the board's par throws: the par is the lowest peak over
        /// every winning order, so the pool's par is wrong, and the phone would refuse to read such a result.
        /// </summary>
        private static AttemptJudgement Ended(LotCheck.Replayed replayed, PeakPar par)
        {
            Peak peak = default(Peak).After(replayed.Report.Events);
            return LotFinalPosition.EndOf(replayed.Attempt) switch
            {
                AttemptEnd.Won when peak.Bays.Value < par.Bays.Value =>
                    throw new InvalidOperationException("A win reached a peak below the board's par, which the pool's tool got wrong."),
                AttemptEnd.Won => new Finished(new DailyResult(DailyEnd.Won, peak, par)),
                AttemptEnd.Failed => new Finished(new DailyResult(DailyEnd.Failed, peak, par)),
                AttemptEnd.Conceded => new Finished(new DailyResult(DailyEnd.Conceded, peak, par)),
                AttemptEnd.InPlay => new Refused(AttemptFault.NotFinished),
                var other => throw new ArgumentOutOfRangeException(nameof(replayed), other, "Not an end of a replayed attempt."),
            };
        }
    }
}
