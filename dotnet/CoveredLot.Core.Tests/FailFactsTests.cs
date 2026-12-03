using System.Collections.Generic;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Data;
using CoveredLot.Core.Session;
using CoveredLot.Core.Tests.Support;
using PuzzleCore;
using PuzzleCore.Jam;
using PuzzleCore.Json;
using PuzzleCore.Play;
using PuzzleCore.Records;
using PuzzleCore.Rules;
using SharedClient.Analytics;
using Xunit;
using Xunit.Sdk;
using static CoveredLot.Core.Tests.Support.PlayDataSamples;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The fail's facts (P12 item 8): a session analyses its attempt only once the level is failed, and finds what the
    /// engine's fail analysis finds for the same moves on an attempt of its own, under the same budgets; the log puts
    /// them in fail_detail right after the attempt's level_end, and only on a fail.
    /// </summary>
    public sealed class FailFactsTests
    {
        /// <summary>A losing order of form A's Level 1: the blue 0, the reds 5 and 6, the yellow 8, then the yellow 3 fill the five bays.</summary>
        private static readonly byte[] LevelOneLosingOrder = { 0, 5, 6, 8, 3 };

        [Fact]
        public void An_attempt_in_play_or_won_has_no_fail_to_analyse()
        {
            CatalogueEntry levelOne = LevelOne();
            var session = new GameSession(levelOne);
            bool inPlay = session.AnalyseFail().HasValue;
            foreach (Exit exit in ParPathOf(levelOne))
            {
                _ = session.Tap(exit.Piece);
            }

            Assert.False(inPlay);
            Assert.Equal(new Outcome.Won(), session.Outcome);
            Assert.False(session.AnalyseFail().HasValue);
        }

        [Fact]
        public void A_failed_attempt_has_the_facts_the_engine_finds_for_its_moves()
        {
            (GameSession session, FailFacts expected) = FailedLevelOne();

            FailFacts facts = session.AnalyseFail().TryGet(out FailFacts? found) ? found : throw new XunitException("No fail to analyse.");

            Assert.Equal(expected.NearMiss, facts.NearMiss);
            Assert.Equal(expected.RewindReach, facts.RewindReach);
            Assert.Equal(FailKind.SlotsFull, facts.Kind);
            Assert.Equal(expected.Cause, facts.Cause);
            Assert.Equal(expected.Cleared, facts.Cleared);
            Assert.True(facts.Cleared.Value < 1000);
        }

        [Fact]
        public void A_fail_lost_on_a_cover_not_yet_seen_is_a_deduction_as_the_engine_finds_it()
        {
            (GameSession session, FailFacts expected) = FirstDeductionFail();

            FailFacts facts = session.AnalyseFail().TryGet(out FailFacts? found) ? found : throw new XunitException("No fail to analyse.");

            Assert.IsType<FailCause.Deduction>(expected.Cause);
            Assert.Equal(expected.Cause, facts.Cause);
            Assert.Equal(expected.NearMiss, facts.NearMiss);
            Assert.Equal(expected.RewindReach, facts.RewindReach);
            Assert.Equal(expected.Cleared, facts.Cleared);
        }

        [Fact]
        public void An_end_that_is_no_fail_gets_no_fail_detail()
        {
            (GameSession session, FailFacts _) = FailedLevelOne();

            OutboxBatch batch = SessionLog().AttemptEnded(session, EndedBy.Quit, At(9)).Outbox.Batches[0];

            Assert.Equal(new[] { "session_start", "level_end", "pencil_marks", "insight_used" }, Names(batch));
        }

        [Fact]
        public void The_log_puts_a_fails_detail_right_after_its_end()
        {
            (GameSession session, FailFacts expected) = FailedLevelOne();
            JsonObject detail = AnalyticsEvents.FailDetail(At(9), expected.NearMiss, expected.RewindReach, expected.Kind, Option.Some(expected.Cause), expected.Cleared).Json;

            OutboxBatch batch = SessionLog().AttemptEnded(session, EndedBy.SlotsFull, At(9)).Outbox.Batches[0];

            Assert.Equal(new[] { "session_start", "level_end", "fail_detail", "pencil_marks", "insight_used" }, Names(batch));
            Assert.Equal(JsonWriter.Canonical(detail), JsonWriter.Canonical(batch.Events[2]));
        }

        /// <summary>Form A's Level 1 lost to the losing order, and the facts the engine finds for those moves on an attempt of its own.</summary>
        private static (GameSession Session, FailFacts Expected) FailedLevelOne()
        {
            CatalogueEntry levelOne = LevelOne();
            var session = new GameSession(levelOne, new ManualClock(0), ended: _ => { });
            var rules = new JamRules(levelOne.Level);
            var attempt = new Attempt<LotState, Exit, ExitRejection>(rules, rules.Start, PlayMode.Campaign);
            foreach (byte piece in LevelOneLosingOrder)
            {
                _ = session.Tap(new PieceId(piece));
                _ = attempt.Move(new Exit(new PieceId(piece)));
            }

            var solver = new LotPositionSolver(levelOne.Level);
            var expected = new FailFacts(
                FailAnalysis.NearMissOf(attempt, solver, LotBudgets.NearMiss),
                FailAnalysis.RewindReachOf(attempt, solver, LotBudgets.RewindReach),
                FailKind.SlotsFull,
                FailAnalysis.CauseOf(attempt, solver, new LotHiddenMoveCheck(levelOne.Level), LotBudgets.FailCausePerEntry),
                LotProgress.Cleared(levelOne.Level, attempt.Current));
            Assert.IsType<Outcome.Failed>(session.Outcome);
            return (session, expected);
        }

        /// <summary>
        /// The first covered level of form A, in catalogue order, lost to taps in id order (each round tapping every vehicle
        /// still in the lot, lowest id first), or in the reverse order, whose fail the engine puts down to a deduction; and
        /// the facts the engine finds for those moves on an attempt of its own.
        /// </summary>
        private static (GameSession Session, FailFacts Expected) FirstDeductionFail()
        {
            foreach (CatalogueEntry entry in Assert.IsType<CatalogueResult.Ready>(LevelCatalogue.Load(new DiskLevelTexts(), TestForm.A)).Entries)
            {
                if (!entry.Listing.HasValue || !System.Linq.Enumerable.Any(entry.Level.Vehicles, vehicle => vehicle.StartsCovered))
                {
                    continue;
                }

                foreach (bool lowestFirst in new[] { true, false })
                {
                    var session = new GameSession(entry, new ManualClock(0), ended: _ => { });
                    var rules = new JamRules(entry.Level);
                    var attempt = new Attempt<LotState, Exit, ExitRejection>(rules, rules.Start, PlayMode.Campaign);
                    for (int round = 0; round < entry.Level.VehicleCount && session.Outcome is Outcome.InPlay; round++)
                    {
                        for (int index = 0; index < entry.Level.VehicleCount && session.Outcome is Outcome.InPlay; index++)
                        {
                            var piece = new PieceId((byte)(lowestFirst ? index : entry.Level.VehicleCount - 1 - index));
                            if (session.Tap(piece) is TapFeedback.Moved)
                            {
                                _ = attempt.Move(new Exit(piece));
                            }
                        }
                    }

                    if (session.Outcome is Outcome.Failed failed)
                    {
                        var solver = new LotPositionSolver(entry.Level);
                        FailCause cause = FailAnalysis.CauseOf(attempt, solver, new LotHiddenMoveCheck(entry.Level), LotBudgets.FailCausePerEntry);
                        if (cause is FailCause.Deduction)
                        {
                            var expected = new FailFacts(
                                FailAnalysis.NearMissOf(attempt, solver, LotBudgets.NearMiss),
                                FailAnalysis.RewindReachOf(attempt, solver, LotBudgets.RewindReach),
                                failed.Kind,
                                cause,
                                LotProgress.Cleared(entry.Level, attempt.Current));
                            return (session, expected);
                        }
                    }
                }
            }

            throw new XunitException("No covered level of form A was lost to a deduction by either order.");
        }

        private static CatalogueEntry LevelOne() => Assert.IsType<CatalogueResult.Ready>(LevelCatalogue.Load(new DiskLevelTexts(), TestForm.A)).Entries[1];

        private static PlayLog SessionLog() =>
            PlayLog.Begin(Sending, Build, Tester, Outbox.Empty, AttemptCounts.None, new SharedClient.GameSessionNumber(1), Option.None<SessionEnd>(), At(0));

        private static IReadOnlyList<Exit> ParPathOf(CatalogueEntry entry) =>
            LotSolver.PeakPar(entry.Level, entry.Level.Bays.AsCapacity, LotBudgets.PeakPar) is PeakParResult.Found found
                ? found.Path
                : throw new XunitException("No par path.");
    }
}
