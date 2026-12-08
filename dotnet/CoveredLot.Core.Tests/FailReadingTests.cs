using System.Collections.Generic;
using System.IO;
using CoveredLot.Core.Development;
using CoveredLot.Core.Session;
using CoveredLot.Core.Tests.Support;
using PuzzleCore;
using PuzzleCore.Jam;
using PuzzleCore.Play;
using PuzzleCore.Rules;
using Xunit;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The debug overlay's reading of a fail (P12 item 10), on every staged fail position of P13's timing run (182 greybox
    /// first fails and 50 bench fails): it answers as the game's own analysis does, and it counts each part's solves as the
    /// engine's fail analysis runs them. The near miss and the rewind reach run one solve each, or none when no spare is
    /// left to add or no move to take back, and visit the nodes the engine's measured solve of that position visits. The
    /// cause's search between the entries runs at most a solve for each halving of the attempt's moves, each within its
    /// budget, and the solve that overran it is counted whole.
    /// </summary>
    public sealed class FailReadingTests
    {
        private static readonly string PositionsPath = Path.Combine(RepositoryLayout.Root, "Assets", "CoveredLot", "Resources", "FailTiming", "fail-positions.json");

        [Fact]
        public void A_fail_s_reading_answers_as_the_game_s_analysis_does()
        {
            foreach (FailPosition position in StagedPositions())
            {
                FailedAttempt failed = Replayed(position);

                FailReading reading = failed.Read();
                FailFacts facts = failed.Analyse();

                Assert.Equal(facts.NearMiss, reading.NearMiss.Answer);
                Assert.Equal(facts.RewindReach, reading.RewindReach.Answer);
                Assert.Equal(facts.Cause, reading.Cause.Answer);
            }
        }

        [Fact]
        public void The_near_miss_and_the_rewind_reach_count_their_one_solve_and_the_nodes_it_visited()
        {
            var nearMissSolves = new List<int>();
            var rewindSolves = new List<int>();
            foreach (FailPosition position in StagedPositions())
            {
                Attempt<LotState, Exit, ExitRejection> attempt = Failed(position);

                FailReading reading = Replayed(position).Read();

                (int Solves, NodeCount Nodes) spare = Measured(position.Level, attempt.PeekSpare(), LotBudgets.NearMiss);
                (int Solves, NodeCount Nodes) rewind = Measured(position.Level, attempt.PeekRewind(attempt.RewindLimit), LotBudgets.RewindReach);
                Assert.Equal(spare, (reading.NearMiss.Cost.Solves, reading.NearMiss.Cost.Nodes));
                Assert.Equal(rewind, (reading.RewindReach.Cost.Solves, reading.RewindReach.Cost.Nodes));
                nearMissSolves.Add(spare.Solves);
                rewindSolves.Add(rewind.Solves);
            }

            Assert.Contains(1, nearMissSolves);
            Assert.Contains(1, rewindSolves);
        }

        [Fact]
        public void The_cause_runs_at_most_a_solve_per_halving_each_within_its_budget_and_counts_an_overrun_whole()
        {
            int causeNodes = 0;
            foreach (FailPosition position in StagedPositions())
            {
                Attempt<LotState, Exit, ExitRejection> attempt = Failed(position);

                CostedAnswer<FailCause> cause = Replayed(position).Read().Cause;

                Assert.InRange(cause.Cost.Solves, 0, Halvings(attempt.Moves.Value));
                Assert.InRange(cause.Cost.Nodes.Value, 0, cause.Cost.Solves * LotBudgets.FailCausePerEntry.Nodes);
                if (cause.Answer is FailCause.Unknown overran)
                {
                    Assert.InRange(overran.NodesUsed.Value, 1, cause.Cost.Nodes.Value);
                }

                causeNodes += cause.Cost.Nodes.Value;
            }

            Assert.True(causeNodes > 0, "No cause's search visited a node.");
        }

        [Fact]
        public void A_cost_of_no_solve_visits_no_node_and_a_count_of_solves_is_never_negative()
        {
            Assert.Throws<System.ArgumentException>(() => new SolveCost(0, new NodeCount(1)));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new SolveCost(-1, new NodeCount(0)));
            Assert.Equal(0, new SolveCost(0, new NodeCount(0)).Nodes.Value);
        }

        /// <summary>One solve of the position, if there is one, as the engine measures it; none without a position.</summary>
        private static (int Solves, NodeCount Nodes) Measured(LotLevel level, Option<LotState> position, NodeBudget budget) =>
            position.TryGet(out LotState state) ? (1, LotSolver.SolveFromMeasured(level, state, budget).Nodes) : (0, new NodeCount(0));

        /// <summary>How many times a span of moves can be halved until one is left: the most solves a binary search over it runs.</summary>
        private static int Halvings(int span)
        {
            int halvings = 0;
            while ((1 << halvings) < span)
            {
                halvings++;
            }

            return halvings;
        }

        private static FailedAttempt Replayed(FailPosition position) =>
            FailedAttempt.Replayed(position.Level, position.Record.Mode, position.Record.Actions).TryGet(out FailedAttempt? failed)
                ? failed
                : throw new XunitException(position.Id + " does not replay to a fail.");

        private static Attempt<LotState, Exit, ExitRejection> Failed(FailPosition position) =>
            FailTiming.Failed(position).TryGet(out Attempt<LotState, Exit, ExitRejection>? attempt)
                ? attempt
                : throw new XunitException(position.Id + " does not replay to a fail.");

        private static ReadOnlyArray<FailPosition> StagedPositions() =>
            FailPositions.Read(File.ReadAllText(PositionsPath), new DiskLevelTexts()) is PuzzleCore.Json.FileLoadResult<ReadOnlyArray<FailPosition>>.Loaded loaded
                ? loaded.Value
                : throw new XunitException("The staged positions do not read.");
    }
}
