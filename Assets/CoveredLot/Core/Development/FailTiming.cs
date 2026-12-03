using System;
using System.Collections.Generic;
using PuzzleCore;
using PuzzleCore.Jam;
using PuzzleCore.Play;
using PuzzleCore.Records;
using PuzzleCore.Rules;

namespace CoveredLot.Core.Development
{
    /// <summary>
    /// P13's timing run (non-design item 15): each fail position replayed on a fresh attempt to its fail, then the fail
    /// screen's two solves, the near miss and the rewind reach under LotBudgets, and the fail cause after them, each timed
    /// with the ticks the Client reads (Core reads no clock), with the garbage collections counted around them. A first
    /// pass over every position warms the code and the caches up; the second is the one timed, each position once, as a
    /// player meets a fail. A record that does not end in a fail, or holds an action the run does not replay (anything
    /// but moves and the Insight), gives a row that says so.
    /// </summary>
    public static class FailTiming
    {
        /// <param name="positions">The positions to time.</param>
        /// <param name="ticks">Reads a steady clock's ticks.</param>
        /// <param name="ticksPerSecond">How many of those ticks a second holds.</param>
        /// <param name="collections">Reads how many garbage collections have run so far.</param>
        public static FailTimingReport Run(ReadOnlyArray<FailPosition> positions, Func<long> ticks, long ticksPerSecond, Func<int> collections)
        {
            if (ticksPerSecond <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(ticksPerSecond), ticksPerSecond, "A clock has ticks.");
            }

            foreach (FailPosition position in positions)
            {
                _ = Time(position, ticks, ticksPerSecond, collections);
            }

            var rows = new List<FailTimingRow>();
            foreach (FailPosition position in positions)
            {
                rows.Add(Time(position, ticks, ticksPerSecond, collections));
            }

            return new FailTimingReport(ReadOnlyArray.CopyOf(rows));
        }

        /// <summary>The attempt the record's actions lose; None when they do not end in a fail, or hold an action the run does not replay.</summary>
        public static Option<Attempt<LotState, Exit, ExitRejection>> Failed(FailPosition position)
        {
            var rules = new JamRules(position.Level);
            var attempt = new Attempt<LotState, Exit, ExitRejection>(rules, rules.Start, position.Record.Mode);
            foreach (RecordAction<Exit> action in position.Record.Actions)
            {
                StepResult<ExitRejection> step;
                switch (action)
                {
                    case RecordAction<Exit>.Move move:
                        step = attempt.Move(move.Played);
                        break;
                    case RecordAction<Exit>.UseInsight insight:
                        step = attempt.UseInsight(insight.Cell);
                        break;
                    default:
                        return Option.None<Attempt<LotState, Exit, ExitRejection>>();
                }

                if (!(step is StepResult<ExitRejection>.Done))
                {
                    return Option.None<Attempt<LotState, Exit, ExitRejection>>();
                }
            }

            return attempt.Outcome is Outcome.Failed ? Option.Some(attempt) : Option.None<Attempt<LotState, Exit, ExitRejection>>();
        }

        private static FailTimingRow Time(FailPosition position, Func<long> ticks, long ticksPerSecond, Func<int> collections)
        {
            if (!Failed(position).TryGet(out Attempt<LotState, Exit, ExitRejection>? attempt))
            {
                return new FailTimingRow.NotFailed(position.Id);
            }

            var solver = new LotPositionSolver(position.Level);
            int collectionsBefore = collections();
            long start = ticks();
            NearMiss nearMiss = FailAnalysis.NearMissOf(attempt, solver, LotBudgets.NearMiss);
            RewindReach reach = FailAnalysis.RewindReachOf(attempt, solver, LotBudgets.RewindReach);
            long screen = ticks();
            FailCause cause = FailAnalysis.CauseOf(attempt, solver, new LotHiddenMoveCheck(position.Level), LotBudgets.FailCausePerEntry);
            long end = ticks();
            return new FailTimingRow.Timed(
                position.Id,
                MicrosecondsOf(screen - start, ticksPerSecond),
                MicrosecondsOf(end - screen, ticksPerSecond),
                Math.Max(0, collections() - collectionsBefore),
                nearMiss,
                reach,
                cause);
        }

        /// <summary>Whole microseconds, rounded down; a clock that went back counts as none.</summary>
        private static long MicrosecondsOf(long elapsedTicks, long ticksPerSecond) => Math.Max(0, elapsedTicks) * 1_000_000 / ticksPerSecond;
    }
}
