using System;
using System.Collections.Generic;
using CoveredLot.Core.Session;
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
    /// with the ticks the Client reads (Core reads no clock), with the garbage collections counted in each of the two
    /// windows; a collection's pause shows in the time of the window it falls in. Two passes over the positions are timed
    /// and both kept: the cold one, as the first fails after a launch meet the code (first calls, pages read in, the heap
    /// growing for the solver's tables), and the warm one after it, as later fails do. A record that does not end in a
    /// fail, or that the engine refuses, gives a row that says so.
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

            var cold = new List<Option<FailMeasure>>();
            foreach (FailPosition position in positions)
            {
                cold.Add(Measure(position, ticks, ticksPerSecond, collections));
            }

            var rows = new List<FailTimingRow>();
            for (int index = 0; index < positions.Count; index++)
            {
                FailPosition position = positions[index];
                Option<FailMeasure> warm = Measure(position, ticks, ticksPerSecond, collections);
                rows.Add(cold[index].TryGet(out FailMeasure? first) && warm.TryGet(out FailMeasure? second)
                    ? new FailTimingRow.Timed(position.Id, first, second)
                    : new FailTimingRow.NotFailed(position.Id));
            }

            return new FailTimingReport(ReadOnlyArray.CopyOf(rows));
        }

        /// <summary>The attempt the record's actions lose; None when they do not end in a fail, or the engine refuses one of them.</summary>
        public static Option<Attempt<LotState, Exit, ExitRejection>> Failed(FailPosition position) =>
            FailedAttempt.AttemptAfter(position.Level, position.Record.Mode, position.Record.Actions).TryGet(out Attempt<LotState, Exit, ExitRejection>? attempt)
            && attempt.Outcome is Outcome.Failed
                ? Option.Some(attempt)
                : Option.None<Attempt<LotState, Exit, ExitRejection>>();

        /// <summary>One position's fail screen and cause, timed once; None when its record does not end in a fail.</summary>
        private static Option<FailMeasure> Measure(FailPosition position, Func<long> ticks, long ticksPerSecond, Func<int> collections)
        {
            if (!Failed(position).TryGet(out Attempt<LotState, Exit, ExitRejection>? attempt))
            {
                return Option.None<FailMeasure>();
            }

            var solver = new LotPositionSolver(position.Level);
            int atStart = collections();
            long start = ticks();
            NearMiss nearMiss = FailAnalysis.NearMissOf(attempt, solver, LotBudgets.NearMiss);
            RewindReach reach = FailAnalysis.RewindReachOf(attempt, solver, LotBudgets.RewindReach);
            long screen = ticks();
            int atScreen = collections();
            FailCause cause = FailAnalysis.CauseOf(attempt, solver, new LotHiddenMoveCheck(position.Level), LotBudgets.FailCausePerEntry);
            long end = ticks();
            int atEnd = collections();
            return Option.Some(new FailMeasure(
                MicrosecondsOf(screen - start, ticksPerSecond),
                MicrosecondsOf(end - screen, ticksPerSecond),
                Math.Max(0, atScreen - atStart),
                Math.Max(0, atEnd - atScreen),
                nearMiss,
                reach,
                cause));
        }

        /// <summary>Whole microseconds, rounded down; a clock that went back counts as none.</summary>
        private static long MicrosecondsOf(long elapsedTicks, long ticksPerSecond) => Math.Max(0, elapsedTicks) * 1_000_000 / ticksPerSecond;
    }
}
