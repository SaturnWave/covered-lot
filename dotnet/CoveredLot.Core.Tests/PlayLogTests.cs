using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Data;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Session;
using CoveredLot.Core.Testing;
using CoveredLot.Core.Tests.Support;
using PuzzleCore;
using PuzzleCore.Jam;
using PuzzleCore.Json;
using PuzzleCore.Records;
using PuzzleCore.Rules;
using PuzzleMeta;
using SharedClient;
using SharedClient.Analytics;
using Xunit;
using Xunit.Sdk;
using static CoveredLot.Core.Tests.Support.PlayDataSamples;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The game's play log (P12 item 8): the game session's start and end, each attempt's start and end with the events
    /// the shared schema gives them and the attempt's record, into the outbox under the log's header; and the navigator
    /// telling its log each attempt it starts and how each ends.
    /// </summary>
    public sealed class PlayLogTests
    {
        private static readonly OwnerCode TestOwner = new(OwnerCode.Sha256Of("TESTOWNER2345678"));

        [Fact]
        public void A_session_opens_its_batch_with_its_start_once_and_the_next_ends_it_at_the_moment_play_stopped()
        {
            PlayLog log = NewLog();

            Assert.Same(log, log.InSession(new GameSessionNumber(1), Option.None<SessionEnd>(), At(60)));
            PlayLog next = log.InSession(new GameSessionNumber(2), Option.Some(new SessionEnd(new GameSessionNumber(1), At(100))), At(5_000));
            OutboxBatch ended = next.Outbox.Batches[0];

            Assert.Equal(new[] { "session_start", "session_end" }, Names(ended));
            Assert.Equal(BatchState.Closed, ended.State);
            Assert.Equal((Start + 100).ToString(System.Globalization.CultureInfo.InvariantCulture), Field(ended.Events[1], AnalyticsEvent.TimeMember));
            Assert.Equal(new[] { "0", "0" }, new[] { Field(ended.Events[1], "gold_earned"), Field(ended.Events[1], "gold_spent") });
            Assert.Equal(new[] { "session_start" }, Names(next.Outbox.Batches[1]));
            Assert.Equal(At(5_000), next.Outbox.Batches[1].OpenedAt);
        }

        [Fact]
        public void A_batch_whose_sessions_end_is_not_known_closes_with_no_session_end()
        {
            PlayLog log = NewLog();

            PlayLog unknown = log.InSession(new GameSessionNumber(3), Option.None<SessionEnd>(), At(5_000));
            PlayLog another = log.InSession(new GameSessionNumber(3), Option.Some(new SessionEnd(new GameSessionNumber(2), At(100))), At(5_000));

            Assert.Equal(new[] { "session_start" }, Names(unknown.Outbox.Batches[0]));
            Assert.Equal(BatchState.Closed, unknown.Outbox.Batches[0].State);
            Assert.Equal(new[] { "session_start" }, Names(another.Outbox.Batches[0]));
            Assert.Equal(new[] { "session_start" }, Names(another.Outbox.Batches[1]));
        }

        [Fact]
        public void A_log_begun_after_its_last_session_ended_ends_that_sessions_batch_first()
        {
            Outbox kept = NewLog().Outbox;
            var sending = new PlayDataConsent.Sending(Parsed(NoticeVersion.Parse("greybox-1")), At(-100));

            PlayLog log = PlayLog.Begin(sending, Parsed(BuildName.Parse("0.12.0")), Parsed(TesterId.Parse("K7Q2MU")), kept, AttemptCounts.None, new GameSessionNumber(2), Option.Some(new SessionEnd(new GameSessionNumber(1), At(40))), At(4_000));

            Assert.Equal(new[] { "session_start", "session_end" }, Names(log.Outbox.Batches[0]));
            Assert.Equal(new[] { "session_start" }, Names(log.Outbox.Batches[1]));
            Assert.Equal(new GameSessionNumber(2), log.Outbox.Batches[1].Session);
        }

        [Fact]
        public void A_won_attempt_logs_its_start_its_end_with_the_play_time_until_the_winning_tap_its_marks_its_insight_and_its_record()
        {
            ListedLevel levelOne = ShippedCatalogue.Listed().First(level => !level.Entry.Level.Vehicles.Any(vehicle => vehicle.StartsCovered));
            var clock = new ManualClock(1_000);
            var session = new GameSession(levelOne.Entry, clock, ended: _ => { });
            PlayLog log = NewLog().AttemptStarted(levelOne.Entry, At(1));
            foreach (Exit exit in ParPathOf(levelOne.Entry))
            {
                clock.Ms += 2_000;
                _ = session.Tap(exit.Piece);
            }

            clock.Ms += 60_000;
            PlayLog ended = log.AttemptWon(new WonAttempt(session, new Gold(25)), At(30));
            OutboxBatch batch = ended.Outbox.Batches[0];

            Assert.Equal(new[] { "session_start", "level_start", "level_end", "pencil_marks", "insight_used" }, Names(batch));
            Assert.Equal("1", Field(batch.Events[1], "attempt_index"));
            Assert.Equal("\"" + levelOne.Presentation.Level.Value + "\"", Field(batch.Events[1], "level_id"));
            Assert.Equal("\"plain\"", Field(batch.Events[1], "set"));
            Assert.Equal("\"win\"", Field(batch.Events[2], "result"));
            Assert.Equal(ParPathOf(levelOne.Entry).Count.ToString(System.Globalization.CultureInfo.InvariantCulture), Field(batch.Events[2], "moves"));
            Assert.Equal((2_000L * ParPathOf(levelOne.Entry).Count).ToString(System.Globalization.CultureInfo.InvariantCulture), Field(batch.Events[2], "time_ms"));
            Assert.Equal("3", Field(batch.Events[2], "par_stars"));
            Assert.Equal("25", Field(batch.Events[2], "gold_earned"));
            Assert.Equal("0", Field(batch.Events[3], "count"));
            Assert.Equal("0", Field(batch.Events[4], "count"));
            Assert.Equal(RecordJson.Write(Record(session), ExitJson.Instance), Assert.Single(batch.Records));
            Assert.Equal(1, ended.Attempts.StartedAt(levelOne.Presentation.Level));
        }

        [Fact]
        public void An_end_without_a_win_earns_no_stars_and_no_gold_and_a_win_is_told_only_with_the_gold_it_paid()
        {
            var session = new GameSession(ShippedCatalogue.Listed()[0].Entry, new ManualClock(0), ended: _ => { });

            JsonObject quit = NewLog().AttemptEnded(session, EndedBy.Quit, At(2)).Outbox.Batches[0].Events[1];

            Assert.Equal(new[] { "\"quit\"", "0", "0" }, new[] { Field(quit, "ended_by"), Field(quit, "par_stars"), Field(quit, "gold_earned") });
            Assert.Throws<ArgumentOutOfRangeException>(() => NewLog().AttemptEnded(session, EndedBy.Won, At(2)));
            Assert.Throws<ArgumentException>(() => new WonAttempt(session, new Gold(0)));
        }

        [Fact]
        public void A_covered_level_is_logged_as_a_clue_level_and_its_attempts_are_counted()
        {
            ListedLevel covered = ShippedCatalogue.Listed().First(level => level.Entry.Level.Vehicles.Any(vehicle => vehicle.StartsCovered));
            PlayLog log = NewLog().AttemptStarted(covered.Entry, At(1)).AttemptStarted(covered.Entry, At(2));

            Assert.Equal("\"clue\"", Field(log.Outbox.Batches[0].Events[1], "set"));
            Assert.Equal("2", Field(log.Outbox.Batches[0].Events[2], "attempt_index"));
            Assert.Equal(2, log.Attempts.StartedAt(covered.Presentation.Level));
        }

        [Fact]
        public void Marks_placed_and_the_players_insight_are_counted_but_not_an_insight_carried_over()
        {
            ListedLevel covered = ShippedCatalogue.Listed().First(level => level.Entry.Level.Vehicles.Any(vehicle => vehicle.StartsCovered));
            var mine = new GameSession(covered.Entry, new ManualClock(0), ended: _ => { });
            var carried = new GameSession(covered.Entry, new ManualClock(0), ended: _ => { });
            PieceId cover = covered.Entry.Level.Vehicles.First(vehicle => vehicle.StartsCovered).Id;
            ColourId colour = covered.Entry.Level.Vehicles[0].Colour;
            PieceId other = covered.Entry.Level.Vehicles.Where(vehicle => vehicle.StartsCovered).Select(vehicle => vehicle.Id).Last();

            Assert.True(mine.ToggleMark(other, colour));
            Assert.True(mine.ToggleMark(other, colour));
            Assert.True(mine.ToggleMark(other, colour));
            Assert.True(mine.UseInsight(cover));
            Assert.True(carried.CarryInsight(cover));
            PlayLog log = NewLog().AttemptEnded(mine, EndedBy.Quit, At(5)).AttemptEnded(carried, EndedBy.Retry, At(6));
            IReadOnlyList<JsonObject> events = log.Outbox.Batches[0].Events;

            Assert.Equal(2, mine.MarksPlaced.Value);
            Assert.Equal("0", Field(events[1], "moves"));
            Assert.Equal("2", Field(events[2], "count"));
            Assert.Equal("1", Field(events[3], "count"));
            Assert.Equal("0", Field(events[6], "count"));
            Assert.True(carried.InsightUsed);
            Assert.False(carried.InsightUsedByPlayer);
            Assert.Equal(2, log.Outbox.Batches[0].Records.Count);
        }

        [Fact]
        public void The_Example_is_never_logged()
        {
            CatalogueEntry example = ShippedCatalogue.Example();
            PlayLog log = NewLog();

            Assert.Same(log, log.AttemptStarted(example, At(1)));
            Assert.Same(log, log.AttemptEnded(new GameSession(example), EndedBy.Quit, At(2)));
        }

        [Fact]
        public void A_log_begins_only_from_the_choice_to_send_with_its_session_open_and_the_choice_in_its_header()
        {
            var sending = new PlayDataConsent.Sending(Parsed(NoticeVersion.Parse("greybox-1")), At(-100));
            PlayLog log = PlayLog.Begin(sending, Parsed(BuildName.Parse("0.12.0")), Parsed(TesterId.Parse("owner")), Outbox.Empty, AttemptCounts.None, new GameSessionNumber(3), Option.None<SessionEnd>(), At(0));
            Outbox later = log.Outbox.Opened(new GameSessionNumber(5), log.Header, At(9_000));

            Assert.Equal(new[] { "session_start" }, Names(log.Outbox.Batches[0]));
            Assert.Equal(new GameSessionNumber(3), log.Outbox.Batches[0].Session);
            Assert.Equal(sending.Notice, log.Header.Notice);
            Assert.Equal(sending.At, log.Header.ConsentGivenAt);
            Assert.Equal("owner", log.Header.Tester.Text);
            Assert.Equal(GameKind.Jam, log.Header.Game);
            Assert.Throws<ArgumentException>(() => PlayLog.Begin(sending, Parsed(BuildName.Parse("0.12.0")), Parsed(TesterId.Parse("owner")), later, AttemptCounts.None, new GameSessionNumber(4), Option.None<SessionEnd>(), At(9_001)));
        }

        [Fact]
        public void A_think_level_start_gives_its_kind_its_grades_its_mode_and_its_packs_version_and_seed()
        {
            ListedLevel think = ShippedCatalogue.Listed().First(level => level.Presentation.Grade.Kind == PuzzleCore.Search.LevelKind.Think);
            PlayLog log = NewLog().AttemptStarted(think.Entry, At(1));
            JsonObject start = log.Outbox.Batches[0].Events[1];

            Assert.Equal("\"think\"", Field(start, "kind"));
            Assert.Equal("\"campaign\"", Field(start, "mode"));
            Assert.Equal("\"jam\"", Field(start, "game"));
            Assert.Equal("\"clue\"", Field(start, "set"));
            Assert.Equal("1", Field(start, "pack_version"));
            Assert.Equal("\"" + PuzzleCore.Randomness.Seed.ForPack(TestForms.PackOf(TestForm.A)).ToString() + "\"", Field(start, "seed"));
            Assert.StartsWith("{\"rung\":\"D", Field(start, "deduction_grade"), StringComparison.Ordinal);
            Assert.Contains("\"peak_par\":", Field(start, "plan_grade"), StringComparison.Ordinal);
        }

        [Fact]
        public void A_refused_insight_is_not_the_players()
        {
            ListedLevel covered = ShippedCatalogue.Listed().First(level => level.Entry.Level.Vehicles.Any(vehicle => vehicle.StartsCovered));
            var session = new GameSession(covered.Entry, new ManualClock(0), ended: _ => { });
            PieceId open = covered.Entry.Level.Vehicles.First(vehicle => !vehicle.StartsCovered).Id;

            Assert.False(session.UseInsight(open));
            Assert.False(session.InsightUsedByPlayer);
            Assert.Equal("0", Field(NewLog().AttemptEnded(session, EndedBy.Quit, At(1)).Outbox.Batches[0].Events[3], "count"));
        }

        [Fact]
        public void Opening_another_level_or_switching_packs_from_play_ends_the_attempt_as_quit()
        {
            var attempts = new RecordingLog();
            var navigator = new Navigator(new MemorySaves(TestSave.Of(new TestPlayer.Owner(TestForm.A), new LevelNumber(1))), form => LevelCatalogue.Load(new DiskLevelTexts(), form), TestOwner, StoppedClock.Instance, attempts);

            navigator.Open(1);
            GameSession first = Playing(navigator);
            navigator.Open(2);
            GameSession second = Playing(navigator);
            navigator.SwitchPack();

            Assert.Equal(new[] { "start " + Id(first), "end " + Id(first) + " quit", "start " + Id(second), "end " + Id(second) + " quit" }, attempts.Told);
            Assert.IsType<AppScreen.LevelList>(navigator.Screen);
        }

        [Fact]
        public void A_session_the_screen_has_left_is_no_longer_logged()
        {
            var attempts = new RecordingLog();
            var navigator = new Navigator(new MemorySaves(TestSave.Of(new TestPlayer.Owner(TestForm.A), new LevelNumber(1))), form => LevelCatalogue.Load(new DiskLevelTexts(), form), TestOwner, StoppedClock.Instance, attempts);
            navigator.Open(1);
            GameSession left = Playing(navigator);
            navigator.Again();
            GameSession shown = Playing(navigator);

            foreach (Exit exit in ParPathOf(left.Entry))
            {
                _ = left.Tap(exit.Piece);
            }

            Assert.Equal(new Outcome.Won(), left.Outcome);
            Assert.Equal(new[] { "start " + Id(left), "end " + Id(left) + " retry", "start " + Id(shown) }, attempts.Told);
        }

        [Fact]
        public void A_testers_in_order_play_is_logged_from_level_to_level()
        {
            var attempts = new RecordingLog();
            TesterCode code = TesterCode.Parse("K7Q2MU").TryGet(out TesterCode? parsed) ? parsed : throw new XunitException("no code");
            var navigator = new Navigator(new MemorySaves(TestSave.Of(new TestPlayer.Tester(code), new LevelNumber(1))), form => LevelCatalogue.Load(new DiskLevelTexts(), form), TestOwner, StoppedClock.Instance, attempts);

            navigator.Play();
            GameSession one = Playing(navigator);
            foreach (Exit exit in ParPathOf(one.Entry))
            {
                _ = one.Tap(exit.Piece);
            }

            _ = navigator.Next();
            GameSession two = Playing(navigator);
            navigator.BackToList();

            Assert.Equal(new[] { "start " + Id(one), "end " + Id(one) + " won", "start " + Id(two), "end " + Id(two) + " quit" }, attempts.Told);
            Assert.IsType<AppScreen.Home>(navigator.Screen);
        }

        [Fact]
        public void A_stall_at_a_listed_level_is_logged_and_one_at_the_Example_is_not()
        {
            CatalogueEntry example = Assert.IsType<CatalogueResult.Ready>(LevelCatalogue.Load(new DiskLevelTexts(), TestForm.A)).Entries[0];
            PlayLog log = NewLog();

            PlayLog stalled = log.Stalled(ShippedCatalogue.Listed()[0].Entry, At(25));

            Assert.Equal(new[] { "session_start", "stall" }, Names(stalled.Outbox.Batches[0]));
            Assert.False(example.Listing.HasValue);
            Assert.Same(log, log.Stalled(example, At(25)));
        }

        [Fact]
        public void The_navigator_tells_its_log_each_attempt_it_starts_and_how_each_ends()
        {
            var attempts = new RecordingLog();
            var navigator = new Navigator(new MemorySaves(TestSave.Of(new TestPlayer.Owner(TestForm.A), new LevelNumber(1))), form => LevelCatalogue.Load(new DiskLevelTexts(), form), TestOwner, StoppedClock.Instance, attempts);

            navigator.Open(1);
            GameSession first = Playing(navigator);
            navigator.Again();
            GameSession second = Playing(navigator);
            foreach (Exit exit in ParPathOf(second.Entry))
            {
                _ = second.Tap(exit.Piece);
            }

            navigator.Again();
            GameSession third = Playing(navigator);
            _ = navigator.Next();
            GameSession fourth = Playing(navigator);
            navigator.BackToList();
            navigator.Open(1);
            GameSession fifth = Playing(navigator);
            foreach (byte piece in LevelOneLosingOrder)
            {
                _ = fifth.Tap(new PieceId(piece));
            }

            navigator.BackToList();

            Assert.Equal(
                new[]
                {
                    "start " + Id(first), "end " + Id(first) + " retry",
                    "start " + Id(second), "end " + Id(second) + " won",
                    "start " + Id(third), "end " + Id(third) + " quit",
                    "start " + Id(fourth), "end " + Id(fourth) + " quit",
                    "start " + Id(fifth), "end " + Id(fifth) + " slots_full",
                },
                attempts.Told);
            Assert.Equal(5, new[] { first, second, third, fourth, fifth }.Distinct().Count());
        }

        /// <summary>A losing order of Level 1: the blue 0, the reds 5 and 6, the yellow 8, then the yellow 3 fill the five bays.</summary>
        private static readonly byte[] LevelOneLosingOrder = { 0, 5, 6, 8, 3 };

        /// <summary>A log begun for tester K7Q2MU, who chose to send, with game session 1 open since <see cref="Start"/>.</summary>
        private static PlayLog NewLog() =>
            PlayLog.Begin(
                new PlayDataConsent.Sending(Parsed(NoticeVersion.Parse("greybox-1")), At(-100)),
                Parsed(BuildName.Parse("0.12.0")),
                Parsed(TesterId.Parse("K7Q2MU")),
                Outbox.Empty,
                AttemptCounts.None,
                new GameSessionNumber(1),
                Option.None<SessionEnd>(),
                At(0));

        private static ActionRecord<Exit> Record(GameSession session) =>
            session.Record.TryGet(out ActionRecord<Exit>? record) ? record : throw new XunitException("No record.");

        private static ReadOnlyArray<Exit> ParPathOf(CatalogueEntry entry) =>
            LotSolver.PeakPar(entry.Level, entry.Level.Bays.AsCapacity, LotBudgets.PeakPar) is PeakParResult.Found found
                ? found.Path
                : throw new XunitException("No par path.");

        private static GameSession Playing(Navigator navigator) => Assert.IsType<AppScreen.Playing>(navigator.Screen).Session;

        private static string Id(GameSession session) => Record(session).Level.Level.Value;

        /// <summary>A log that writes down what the navigator tells it, with the level's id.</summary>
        private sealed class RecordingLog : IAttemptLog
        {
            public List<string> Told { get; } = new();

            public void Started(GameSession session) => Told.Add("start " + Id(session));

            public void Won(WonAttempt won) => Told.Add("end " + Id(won.Session) + " won");

            public void Ended(GameSession session, EndedBy endedBy) => Told.Add("end " + Id(session) + " " + EventWords.Of(endedBy));

            public void FailShown(GameSession session, OfferFacts facts) => Told.Add("fail shown " + Id(session));
        }
    }
}
