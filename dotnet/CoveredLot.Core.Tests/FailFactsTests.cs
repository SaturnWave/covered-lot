using System;
using System.Collections.Generic;
using System.Linq;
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
    /// The fail's facts (P12 item 8): a session keeps its attempt apart for the engine's fail analysis only once the level
    /// is failed, replayed on an attempt of its own to the same fail with the player's Insight in it, and the analysis
    /// finds what the engine's fail analysis finds for the same actions under the same budgets: since item 5 the fail
    /// screen's facts first, with the attempt's longest rewind, and after the screen the cause, beside the facts it was
    /// given. A record that ends in a concede after its fail replays to no failed attempt, so a session given up on its
    /// fail keeps the fail apart without the concede (P12 item 6). The log takes the facts of a fail it tells of, as the
    /// fail's end or a concede after it (shared §2), none for another end or for the Example, puts them in fail_detail
    /// right after the attempt's level_end, and refuses such an end without its facts and facts with any other end.
    /// </summary>
    public sealed class FailFactsTests
    {
        /// <summary>A losing order of form A's Level 1: the blue 0, the reds 5 and 6, the yellow 8, then the yellow 3 fill the five bays.</summary>
        private static readonly byte[] LevelOneLosingOrder = { 0, 5, 6, 8, 3 };

        /// <summary>Taps that fill the Example's bays and fail it.</summary>
        private static readonly byte[] ExampleLosingOrder = { 0, 3, 1, 8 };

        [Fact]
        public void An_attempt_in_play_or_won_has_no_fail_to_analyse()
        {
            CatalogueEntry levelOne = LevelOne();
            var session = new GameSession(levelOne);
            bool inPlay = session.FailToAnalyse().HasValue;
            foreach (Exit exit in ParPathOf(levelOne))
            {
                _ = session.Tap(exit.Piece);
            }

            Assert.False(inPlay);
            Assert.Equal(new Outcome.Won(), session.Outcome);
            Assert.False(session.FailToAnalyse().HasValue);
        }

        [Fact]
        public void A_failed_attempt_has_the_facts_the_engine_finds_for_its_moves()
        {
            (GameSession session, FailFacts expected) = FailedLevelOne();

            FailedAttempt failed = FailOf(session);
            FailFacts facts = failed.Analyse();

            Assert.Same(session.Entry.Level, failed.Level);
            Assert.Equal(expected.NearMiss, facts.NearMiss);
            Assert.Equal(expected.RewindReach, facts.RewindReach);
            Assert.Equal(FailKind.SlotsFull, facts.Kind);
            Assert.Equal(expected.Cause, facts.Cause);
            Assert.Equal(expected.Cleared, facts.Cleared);
            Assert.True(facts.Cleared.Value < 1000);
        }

        [Fact]
        public void The_fail_screen_s_facts_are_the_full_analysis_s_with_the_attempt_s_longest_rewind()
        {
            (GameSession session, FailFacts expected) = FailedLevelOne();

            OfferFacts offer = FailOf(session).Offer();

            Assert.Equal(expected.NearMiss, offer.NearMiss);
            Assert.Equal(expected.RewindReach, offer.RewindReach);
            Assert.Equal(session.RewindLimit, offer.RewindLimit);
            Assert.True(offer.RewindLimit.Value > 0);
        }

        [Fact]
        public void The_cause_worked_out_after_the_screen_is_the_full_analysis_s_beside_the_screen_s_facts_given()
        {
            (GameSession session, FailFacts expected) = FailedLevelOne();
            FailedAttempt failed = FailOf(session);
            var given = new OfferFacts(new NearMiss.SpareUnavailable(), RewindReach.Unknown, new MoveCount(1));

            FailFacts afterTheScreen = failed.AnalyseWith(failed.Offer());
            FailFacts besideOthers = failed.AnalyseWith(given);

            Assert.Equal(expected.NearMiss, afterTheScreen.NearMiss);
            Assert.Equal(expected.RewindReach, afterTheScreen.RewindReach);
            Assert.Equal(FailKind.SlotsFull, afterTheScreen.Kind);
            Assert.Equal(expected.Cause, afterTheScreen.Cause);
            Assert.Equal(expected.Cleared, afterTheScreen.Cleared);
            Assert.Equal(given.NearMiss, besideOthers.NearMiss);
            Assert.Equal(RewindReach.Unknown, besideOthers.RewindReach);
            Assert.Equal(expected.Cause, besideOthers.Cause);
            Assert.NotEqual(given.NearMiss, expected.NearMiss);
            Assert.NotEqual(RewindReach.Unknown, expected.RewindReach);
        }

        [Fact]
        public void A_fail_lost_on_a_cover_not_yet_seen_is_a_deduction_as_the_engine_finds_it()
        {
            (GameSession session, FailFacts expected) = FirstDeductionFail();

            FailFacts facts = FailOf(session).Analyse();

            Assert.IsType<FailCause.Deduction>(expected.Cause);
            Assert.Equal(expected.Kind, facts.Kind);
            Assert.Equal(expected.Cause, facts.Cause);
            Assert.Equal(expected.NearMiss, facts.NearMiss);
            Assert.Equal(expected.RewindReach, facts.RewindReach);
            Assert.Equal(expected.Cleared, facts.Cleared);
        }

        [Fact]
        public void A_fail_after_the_players_Insight_is_analysed_with_that_cover_seen()
        {
            (GameSession session, FailFacts withTheInsight, FailFacts withoutIt) = InsightChangedFail();

            FailFacts facts = FailOf(session).Analyse();

            Assert.NotEqual(withoutIt.Cause, withTheInsight.Cause);
            Assert.Equal(withTheInsight.Kind, facts.Kind);
            Assert.Equal(withTheInsight.Cause, facts.Cause);
            Assert.Equal(withTheInsight.NearMiss, facts.NearMiss);
            Assert.Equal(withTheInsight.RewindReach, facts.RewindReach);
            Assert.Equal(withTheInsight.Cleared, facts.Cleared);
        }

        [Fact]
        public void A_record_that_does_not_end_in_a_fail_or_that_the_engine_refuses_replays_to_no_failed_attempt()
        {
            CatalogueEntry levelOne = LevelOne();
            ReadOnlyArray<RecordAction<Exit>> losing = Moves(LevelOneLosingOrder);

            Assert.Equal(LevelOneLosingOrder.Length, Taken(FailedAttempt.Replayed(levelOne.Level, PlayMode.Campaign, losing)).ActionCount);
            Assert.False(FailedAttempt.Replayed(levelOne.Level, PlayMode.Campaign, ConcededAfter(LevelOneLosingOrder)).HasValue);
            Assert.False(FailedAttempt.Replayed(levelOne.Level, PlayMode.Campaign, Moves(LevelOneLosingOrder.Take(4))).HasValue);
            Assert.False(FailedAttempt.Replayed(levelOne.Level, PlayMode.Campaign, Moves(new byte[] { 0, 0, 5, 6, 8, 3 })).HasValue);
            Assert.False(FailedAttempt.Replayed(levelOne.Level, PlayMode.Campaign, Moves(LevelOneLosingOrder.Append((byte)1))).HasValue);
        }

        [Fact]
        public void An_end_that_is_no_fail_gets_no_fail_detail()
        {
            (GameSession session, FailFacts _) = FailedLevelOne();

            OutboxBatch batch = SessionLog().AttemptEnded(session, EndedBy.Quit, NoFail, At(9)).Outbox.Batches[0];

            Assert.Equal(new[] { "session_start", "level_end", "pencil_marks", "insight_used" }, Names(batch));
        }

        [Fact]
        public void The_log_puts_a_fails_detail_right_after_its_end()
        {
            (GameSession session, FailFacts expected) = FailedLevelOne();
            JsonObject detail = AnalyticsEvents.FailDetail(At(9), expected.NearMiss, expected.RewindReach, expected.Kind, Option.Some(expected.Cause), expected.Cleared).Json;

            OutboxBatch batch = SessionLog().AttemptEnded(session, EndedBy.SlotsFull, Option.Some(FailOf(session).Analyse()), At(9)).Outbox.Batches[0];

            Assert.Equal(new[] { "session_start", "level_end", "fail_detail", "pencil_marks", "insight_used" }, Names(batch));
            Assert.Equal(JsonWriter.Canonical(detail), JsonWriter.Canonical(batch.Events[2]));
        }

        [Fact]
        public void A_fails_end_comes_with_the_facts_of_that_fail_and_no_other_end_with_any()
        {
            (GameSession session, FailFacts facts) = FailedLevelOne();
            PlayLog log = SessionLog();

            Assert.Equal(FailKind.SlotsFull, facts.Kind);
            Assert.Throws<ArgumentException>("fail", () => log.AttemptEnded(session, EndedBy.SlotsFull, NoFail, At(9)));
            Assert.Throws<ArgumentException>("fail", () => log.AttemptEnded(session, EndedBy.NoLegalMove, NoFail, At(9)));
            Assert.Throws<ArgumentException>("fail", () => log.AttemptEnded(session, EndedBy.NoLegalMove, Option.Some(facts), At(9)));
            Assert.Throws<ArgumentException>("fail", () => log.AttemptEnded(session, EndedBy.Quit, Option.Some(facts), At(9)));
            Assert.Throws<ArgumentException>("fail", () => log.AttemptEnded(session, EndedBy.Won, Option.Some(facts), At(9)));
        }

        [Fact]
        public void A_concede_after_a_fail_comes_with_that_fail_s_facts_and_a_concede_in_play_with_none()
        {
            (GameSession failed, FailFacts expected) = FailedLevelOne();
            _ = failed.Concede();
            var inPlay = new GameSession(LevelOne(), new ManualClock(0), ended: _ => { });
            _ = inPlay.Concede();
            PlayLog log = SessionLog();
            JsonObject detail = AnalyticsEvents.FailDetail(At(9), expected.NearMiss, expected.RewindReach, expected.Kind, Option.Some(expected.Cause), expected.Cleared).Json;

            Option<FailedAttempt> toLog = PlayLog.FailToLog(failed, EndedBy.Concede);
            OutboxBatch afterTheFail = SessionLog().AttemptEnded(failed, EndedBy.Concede, Option.Some(Taken(toLog).Analyse()), At(9)).Outbox.Batches[0];
            OutboxBatch givenUpInPlay = SessionLog().AttemptEnded(inPlay, EndedBy.Concede, NoFail, At(9)).Outbox.Batches[0];

            Assert.Equal(new[] { "session_start", "level_end", "fail_detail", "pencil_marks", "insight_used" }, Names(afterTheFail));
            Assert.Equal(JsonWriter.Canonical(detail), JsonWriter.Canonical(afterTheFail.Events[2]));
            Assert.Equal(new[] { "session_start", "level_end", "pencil_marks", "insight_used" }, Names(givenUpInPlay));
            Assert.False(PlayLog.FailToLog(inPlay, EndedBy.Concede).HasValue);
            Assert.Throws<ArgumentException>("fail", () => log.AttemptEnded(failed, EndedBy.Concede, NoFail, At(9)));
            Assert.Throws<ArgumentException>("fail", () => log.AttemptEnded(inPlay, EndedBy.Concede, Option.Some(expected), At(9)));
        }

        [Fact]
        public void The_fail_a_log_takes_is_the_sessions_failed_attempt_and_none_for_another_end_or_the_Example()
        {
            (GameSession failed, FailFacts _) = FailedLevelOne();
            GameSession example = FailedExample();
            var inPlay = new GameSession(LevelOne());
            PlayLog log = SessionLog();

            Assert.Same(failed.Entry.Level, Taken(PlayLog.FailToLog(failed, EndedBy.SlotsFull)).Level);
            Assert.False(PlayLog.FailToLog(failed, EndedBy.Quit).HasValue);
            Assert.False(PlayLog.FailToLog(inPlay, EndedBy.Retry).HasValue);
            Assert.True(example.FailToAnalyse().HasValue);
            Assert.False(PlayLog.FailToLog(example, EndedBy.SlotsFull).HasValue);
            Assert.Same(log, log.AttemptEnded(example, EndedBy.SlotsFull, NoFail, At(9)));
        }

        /// <summary>Form A's Level 1 lost to the losing order, and the facts the engine finds for those moves on an attempt of its own.</summary>
        private static (GameSession Session, FailFacts Expected) FailedLevelOne()
        {
            CatalogueEntry levelOne = LevelOne();
            var session = new GameSession(levelOne, new ManualClock(0), ended: _ => { });
            var pieces = new List<PieceId>();
            foreach (byte piece in LevelOneLosingOrder)
            {
                _ = session.Tap(new PieceId(piece));
                pieces.Add(new PieceId(piece));
            }

            Assert.IsType<Outcome.Failed>(session.Outcome);
            return (session, EngineFacts(levelOne.Level, Option.None<PieceId>(), pieces));
        }

        /// <summary>The Example lost to taps that fill its bays.</summary>
        private static GameSession FailedExample()
        {
            var session = new GameSession(ShippedCatalogue.Example(), new ManualClock(0), ended: _ => { });
            foreach (byte piece in ExampleLosingOrder)
            {
                _ = session.Tap(new PieceId(piece));
            }

            Assert.IsType<Outcome.Failed>(session.Outcome);
            return session;
        }

        /// <summary>
        /// The first covered level of form A, in catalogue order, lost to taps in id order (each round tapping every vehicle
        /// still in the lot, lowest id first), or in the reverse order, whose fail the engine puts down to a deduction; and
        /// the facts the engine finds for those moves on an attempt of its own.
        /// </summary>
        private static (GameSession Session, FailFacts Expected) FirstDeductionFail()
        {
            foreach ((CatalogueEntry entry, IReadOnlyList<PieceId> moves) in LosingRuns(TestForm.A).Where(run => IsCovered(run.Entry)))
            {
                FailFacts expected = EngineFacts(entry.Level, Option.None<PieceId>(), moves);
                if (expected.Cause is FailCause.Deduction)
                {
                    return (Played(entry, Option.None<PieceId>(), moves), expected);
                }
            }

            throw new XunitException("No covered level of form A was lost to a deduction by either order.");
        }

        /// <summary>
        /// A fail of form A whose cause the player's Insight changes: the first covered level, in catalogue order, lost to
        /// taps in id order or in the reverse order, that the engine finds another cause for once one of its covers is
        /// seen through the Insight before the first move; the session that used it there, and the facts the engine finds
        /// for those actions with the Insight and without it.
        /// </summary>
        private static (GameSession Session, FailFacts WithTheInsight, FailFacts WithoutIt) InsightChangedFail()
        {
            foreach ((CatalogueEntry entry, IReadOnlyList<PieceId> moves) in LosingRuns(TestForm.A).Where(run => IsCovered(run.Entry)))
            {
                FailFacts withoutIt = EngineFacts(entry.Level, Option.None<PieceId>(), moves);
                foreach (Vehicle covered in entry.Level.Vehicles.Where(vehicle => vehicle.StartsCovered))
                {
                    FailFacts withTheInsight = EngineFacts(entry.Level, Option.Some(covered.Id), moves);
                    if (!withTheInsight.Cause.Equals(withoutIt.Cause))
                    {
                        return (Played(entry, Option.Some(covered.Id), moves), withTheInsight, withoutIt);
                    }
                }
            }

            throw new XunitException("No covered level of form A was lost with a cause that the Insight changes.");
        }

        /// <summary>
        /// The form's listed levels, in catalogue order, each lost to taps in id order (each round tapping every vehicle
        /// still in the lot, lowest id first), then in the reverse order, with the vehicles that left, in order; an order
        /// that does not lose the level gives nothing.
        /// </summary>
        private static IEnumerable<(CatalogueEntry Entry, IReadOnlyList<PieceId> Moves)> LosingRuns(TestForm form)
        {
            foreach (CatalogueEntry entry in Assert.IsType<CatalogueResult.Ready>(LevelCatalogue.Load(new DiskLevelTexts(), form)).Entries)
            {
                if (!entry.Listing.HasValue)
                {
                    continue;
                }

                foreach (bool lowestFirst in new[] { true, false })
                {
                    var session = new GameSession(entry, new ManualClock(0), ended: _ => { });
                    var moves = new List<PieceId>();
                    for (int round = 0; round < entry.Level.VehicleCount && session.Outcome is Outcome.InPlay; round++)
                    {
                        for (int index = 0; index < entry.Level.VehicleCount && session.Outcome is Outcome.InPlay; index++)
                        {
                            var piece = new PieceId((byte)(lowestFirst ? index : entry.Level.VehicleCount - 1 - index));
                            if (session.Tap(piece) is TapFeedback.Moved)
                            {
                                moves.Add(piece);
                            }
                        }
                    }

                    if (session.Outcome is Outcome.Failed)
                    {
                        yield return (entry, moves);
                    }
                }
            }
        }

        /// <summary>A session at the entry that sees the cover through the Insight first, if given, and then sends out the vehicles in order.</summary>
        private static GameSession Played(CatalogueEntry entry, Option<PieceId> insight, IReadOnlyList<PieceId> moves)
        {
            var session = new GameSession(entry, new ManualClock(0), ended: _ => { });
            if (insight.TryGet(out PieceId cover))
            {
                Assert.True(session.UseInsight(cover));
            }

            foreach (PieceId piece in moves)
            {
                Assert.IsType<TapFeedback.Moved>(session.Tap(piece));
            }

            Assert.IsType<Outcome.Failed>(session.Outcome);
            return session;
        }

        /// <summary>
        /// What the engine's fail analysis finds, under Covered Lot's budgets, for an attempt of its own at the level that
        /// sees the cover through the Insight first, if given, and then sends out the vehicles in order, which must fail it.
        /// </summary>
        private static FailFacts EngineFacts(LotLevel level, Option<PieceId> insight, IReadOnlyList<PieceId> moves)
        {
            var rules = new JamRules(level);
            var attempt = new Attempt<LotState, Exit, ExitRejection>(rules, rules.Start, PlayMode.Campaign);
            if (insight.TryGet(out PieceId cover))
            {
                Assert.IsType<StepResult<ExitRejection>.Done>(attempt.UseInsight(new HiddenCell(cover.Value)));
            }

            foreach (PieceId piece in moves)
            {
                Assert.IsType<StepResult<ExitRejection>.Done>(attempt.Move(new Exit(piece)));
            }

            Outcome.Failed failed = Assert.IsType<Outcome.Failed>(attempt.Outcome);
            var solver = new LotPositionSolver(level);
            return new FailFacts(
                FailAnalysis.NearMissOf(attempt, solver, LotBudgets.NearMiss),
                FailAnalysis.RewindReachOf(attempt, solver, LotBudgets.RewindReach),
                failed.Kind,
                FailAnalysis.CauseOf(attempt, solver, new LotHiddenMoveCheck(level), LotBudgets.FailCausePerEntry),
                LotProgress.Cleared(level, attempt.Current));
        }

        private static bool IsCovered(CatalogueEntry entry) => entry.Level.Vehicles.Any(vehicle => vehicle.StartsCovered);


        private static FailedAttempt Taken(Option<FailedAttempt> fail) =>
            fail.TryGet(out FailedAttempt? taken) ? taken : throw new XunitException("No fail taken.");

        private static FailedAttempt FailOf(GameSession session) =>
            session.FailToAnalyse().TryGet(out FailedAttempt? failed) ? failed : throw new XunitException("No fail to analyse.");

        /// <summary>The moves of the vehicles in order, each a moment after the one before, as a record holds them.</summary>
        private static ReadOnlyArray<RecordAction<Exit>> Moves(IEnumerable<byte> pieces) =>
            ReadOnlyArray.CopyOf(pieces.Select(piece => (RecordAction<Exit>)new RecordAction<Exit>.Move(new Exit(new PieceId(piece)), new ElapsedMs(100))).ToList());

        /// <summary>The moves of the vehicles in order, then a concede, each a moment after the one before.</summary>
        private static ReadOnlyArray<RecordAction<Exit>> ConcededAfter(IEnumerable<byte> pieces) =>
            ReadOnlyArray.CopyOf(Moves(pieces).Append(new RecordAction<Exit>.Concede(new ElapsedMs(100))).ToList());

        private static CatalogueEntry LevelOne() => Assert.IsType<CatalogueResult.Ready>(LevelCatalogue.Load(new DiskLevelTexts(), TestForm.A)).Entries[1];

        private static PlayLog SessionLog() =>
            PlayLog.Begin(Sending, Build, Tester, Outbox.Empty, AttemptCounts.None, new SharedClient.GameSessionNumber(1), Option.None<SessionEnd>(), At(0));

        private static IReadOnlyList<Exit> ParPathOf(CatalogueEntry entry) =>
            LotSolver.PeakPar(entry.Level, entry.Level.Bays.AsCapacity, LotBudgets.PeakPar) is PeakParResult.Found found
                ? found.Path
                : throw new XunitException("No par path.");
    }
}
