using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using CoveredLot.Client;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Data;
using CoveredLot.Core.Session;
using CoveredLot.Core.Testing;
using CoveredLot.Tests.Support;
using NUnit.Framework;
using PuzzleCore;
using PuzzleCore.Jam;
using PuzzleCore.Json;
using PuzzleCore.Records;
using PuzzleCore.Rules;
using PuzzleMeta;
using SharedClient;
using SharedClient.Analytics;
using UnityEngine;
using UnityEngine.TestTools;

namespace CoveredLot.Tests.EditMode
{
    /// <summary>
    /// The game's play data on the phone (P12 item 8), in a folder of each test's own, on clocks the tests set by hand and
    /// with a sink that writes down what it is given. Before the player chooses to send, only the game-session counts are
    /// kept. Once the player sends and the save names who plays, the outbox's file holds each attempt's events and record
    /// at once; going to the background sends every pending batch; a return after half an hour ends the session in the
    /// log; a write not done keeps its batch for the next time; at most twenty writes start on a UTC day; a stall is
    /// logged once for each idle spell, on a play clock that stands still in the background, and an attempt left is
    /// watched no more; an attempt starts the play clock that a lost focus left standing; an outbox file that cannot be
    /// read is never written over; the counts outlive the app; and a version that names no build logs nothing. A fail is
    /// logged once its analysis is done, with its detail after its end, or at the failing tap when it is done by then;
    /// an attempt's start or end, the app going to the background, the player's answer or their answer to whose fault a
    /// fail was (P12 item 8), while the analysis runs, waits for it and comes after the fail; and an analysis that
    /// threw leaves its end unlogged and rethrows at the next frame, while play goes on. A fail whose card shows has
    /// its cause worked out beside the fail screen's facts while the player chooses, and its end takes that analysis,
    /// also when the level is given up on the card (P12 item 6); an attempt that went on from it is analysed afresh at
    /// the fail it ends at. Choosing to send during a run begins the log at once; withdrawal deletes the play data on
    /// the phone and asks the sink to delete everything, once no write is out, and again at each launch. The sink tied
    /// to no destination keeps each batch under its key, a later write in place of the earlier, and deletes everything.
    /// </summary>
    [HostileCulture]
    public sealed class PlayDataKeeperTests
    {
        private const long Start = 1_796_000_000;
        private const long HalfAnHour = 30 * 60;
        private const string Code = "K7Q2MU";

        /// <summary>Form A's Level 1, once a test has loaded it.</summary>
        private static CatalogueEntry? _levelOne;

        private string _folder = string.Empty;
        private long _steadyMs;
        private long _seconds;
        private RecordingSink _sink = new RecordingSink();

        [SetUp]
        public void MakeAFolderOfItsOwn()
        {
            _folder = Path.Combine(Path.GetTempPath(), "covered-lot-play-data-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_folder);
            _steadyMs = 0;
            _seconds = Start;
            _sink = new RecordingSink();
        }

        [TearDown]
        public void DeleteTheFolder()
        {
            if (Directory.Exists(_folder))
            {
                Directory.Delete(_folder, recursive: true);
            }
        }

        [Test]
        public void Before_the_player_chooses_to_send_only_the_counts_are_kept()
        {
            KeepTheSave();
            PlayDataKeeper keeper = Open();

            keeper.Ended(Play(keeper), EndedBy.Quit);
            keeper.Paused(true);

            Assert.That(FileNames(), Is.EqualTo(new[] { PlayDataKeeper.CountersFileName, FileTestSaves.FileName }), "the files in the folder");
            Assert.That(keeper.Data.Log.HasValue, Is.False, "a log");
            Assert.That(_sink.Written, Is.Empty, "the writes the sink was given");
        }

        [Test]
        public void A_player_who_sends_has_each_attempt_kept_in_the_outbox_file_at_once()
        {
            KeepTheSave();
            KeepTheChoiceToSend();
            PlayDataKeeper keeper = Open();

            GameSession session = Play(keeper);
            IReadOnlyList<string> started = Names(KeptOutbox().Batches.Single());
            keeper.Ended(session, EndedBy.Retry);
            OutboxBatch ended = KeptOutbox().Batches.Single();

            Assert.That(started, Is.EqualTo(new[] { "session_start", "level_start" }), "the events kept once the attempt started");
            Assert.That(Names(ended), Is.EqualTo(new[] { "session_start", "level_start", "level_end", "pencil_marks", "insight_used" }), "the events kept once it ended");
            Assert.That(ended.Records.Count, Is.EqualTo(1), "the records kept");
            Assert.That(ended.Header.Tester.Text, Is.EqualTo(Code), "the tester the batch is sent under");
            Assert.That(File.ReadAllText(PathOf(PlayDataKeeper.AttemptsFileName)), Does.EndWith(" 1\n"), "the attempt counts' file");
            Assert.That(_sink.Written, Is.Empty, "the writes before the app goes to the background");
        }

        [Test]
        public void A_win_is_kept_in_the_outbox_file_with_the_gold_it_paid()
        {
            KeepTheSave();
            KeepTheChoiceToSend();
            PlayDataKeeper keeper = Open();
            GameSession session = PlayToAWin(keeper);

            keeper.Won(new WonAttempt(session, new Gold(5)));
            OutboxBatch batch = KeptOutbox().Batches.Single();

            Assert.That(Names(batch), Is.EqualTo(new[] { "session_start", "level_start", "level_end", "pencil_marks", "insight_used" }), "the events kept once the level is won");
            Assert.That(batch.Events[2].Find("gold_earned") is JsonInteger gold ? gold.Value : -1L, Is.EqualTo(5L), "the gold its level_end tells");
        }

        [Test]
        public void A_log_awaited_at_the_launch_begins_at_the_first_attempt_once_the_save_names_who_plays()
        {
            KeepTheChoiceToSend();
            PlayDataKeeper keeper = Open();
            bool awaitedAtTheLaunch = keeper.Data.AwaitsLog;
            bool outboxAtTheLaunch = File.Exists(PathOf(PlayDataKeeper.OutboxFileName));

            KeepTheSave();
            _seconds += 30;
            _ = Play(keeper);
            OutboxBatch batch = KeptOutbox().Batches.Single();

            Assert.That(awaitedAtTheLaunch, Is.True, "whether the log awaited a player at the launch");
            Assert.That(outboxAtTheLaunch, Is.False, "whether the outbox's file existed at the launch");
            Assert.That(Names(batch), Is.EqualTo(new[] { "session_start", "level_start" }), "the events kept once the attempt started");
            Assert.That(batch.OpenedAt, Is.EqualTo(new UtcInstant(Start + 30)), "when the batch opened");
        }

        [Test]
        public void Going_to_the_background_sends_the_pending_batch_and_a_return_after_half_an_hour_ends_its_session()
        {
            KeepTheSave();
            KeepTheChoiceToSend();
            PlayDataKeeper keeper = Open();
            keeper.Ended(Play(keeper), EndedBy.Quit);

            _seconds += 60;
            keeper.Paused(true);
            OutboxBatch sent = KeptOutbox().Batches.Single();
            _seconds += HalfAnHour;
            keeper.Paused(false);
            IReadOnlyList<OutboxBatch> back = KeptOutbox().Batches;
            _seconds += 10;
            keeper.Paused(true);

            Assert.That(_sink.Written.Select(write => write.Key), Is.EqualTo(new[] { Key(1, Start), Key(1, Start), Key(2, Start + 60 + HalfAnHour) }), "the batches written, in order");
            Assert.That(_sink.Written[0].Body, Does.Contain("\"level_start\""), "the first write");
            Assert.That(sent.IsWritePending, Is.False, "whether the batch sent still has changes to write");
            Assert.That(Names(back[0]), Is.EqualTo(new[] { "session_start", "level_start", "level_end", "pencil_marks", "insight_used", "session_end" }), "the ended session's events");
            Assert.That(back[0].State, Is.EqualTo(BatchState.Closed), "the ended session's batch");
            Assert.That(KeptOutbox().Batches.Select(batch => batch.Session.Value), Is.EqualTo(new[] { 2 }), "the sessions left in the outbox once both were written");
        }

        [Test]
        public void A_write_not_done_keeps_its_batch_for_the_next_time()
        {
            KeepTheSave();
            KeepTheChoiceToSend();
            PlayDataKeeper keeper = Open();
            _sink.Answer = SinkResult.Unreachable;

            keeper.Paused(true);
            bool pendingAfterTheFirst = KeptOutbox().Batches.Single().IsWritePending;
            _sink.Answer = SinkResult.Done;
            keeper.Paused(false);
            keeper.Paused(true);

            Assert.That(pendingAfterTheFirst, Is.True, "whether the batch is pending after a write not done");
            Assert.That(KeptOutbox().Batches.Single().IsWritePending, Is.False, "whether it is pending after a write done");
            Assert.That(_sink.Written.Count, Is.EqualTo(2), "the writes the sink was given");
        }

        [Test]
        public void A_stall_is_logged_once_for_each_idle_spell_and_the_play_clock_stands_still_in_the_background()
        {
            KeepTheSave();
            KeepTheChoiceToSend();
            PlayDataKeeper keeper = Open();
            GameSession session = Play(keeper);

            _steadyMs = GameSession.StallAfterMs + 1;
            keeper.EachFrame();
            keeper.EachFrame();
            int stallsAfterTheFirstSpell = Stalls();
            keeper.Paused(true);
            _steadyMs += 500_000;
            keeper.Paused(false);
            long playTimeAfterTheBackground = keeper.Clock.Elapsed.Value;
            keeper.Focused(false);
            _steadyMs += 500_000;
            keeper.Focused(true);
            keeper.EachFrame();
            _ = session.ToggleMark(session.Entry.Level.Vehicles[0].Id, session.Entry.Level.Vehicles[0].Colour);
            _steadyMs += GameSession.StallAfterMs + 1;
            keeper.EachFrame();

            Assert.That(stallsAfterTheFirstSpell, Is.EqualTo(1), "the stalls logged in the first idle spell");
            Assert.That(playTimeAfterTheBackground, Is.EqualTo(GameSession.StallAfterMs + 1), "the play time after the background");
            Assert.That(keeper.Clock.Elapsed.Value, Is.EqualTo((2 * GameSession.StallAfterMs) + 2), "the play time at the end");
            Assert.That(Stalls(), Is.EqualTo(2), "the stalls logged after a touch and another spell");
        }

        [Test]
        public void A_fail_whose_card_never_showed_its_facts_is_logged_once_analysed_at_its_end_its_detail_first()
        {
            KeepTheSave();
            KeepTheChoiceToSend();
            var analysis = new TaskCompletionSource<FailFacts>();
            FailedAttempt? given = null;
            PlayDataKeeper keeper = Open(failed =>
            {
                given = failed;
                return analysis.Task;
            });

            keeper.Ended(PlayToAFail(keeper), EndedBy.SlotsFull);
            IReadOnlyList<string> atTheTap = Names(KeptOutbox().Batches.Single());
            keeper.EachFrame();
            IReadOnlyList<string> whileItRuns = Names(KeptOutbox().Batches.Single());
            analysis.SetResult(AnalysisOf(given));
            keeper.EachFrame();

            Assert.That(atTheTap, Is.EqualTo(new[] { "session_start", "level_start" }), "the events kept at the failing tap");
            Assert.That(whileItRuns, Is.EqualTo(atTheTap), "the events kept while the analysis runs");
            Assert.That(Names(KeptOutbox().Batches.Single()), Is.EqualTo(new[] { "session_start", "level_start", "fail_detail", "level_end", "pencil_marks", "insight_used" }), "the events kept once it is done");
        }

        [Test]
        public void A_fail_analysed_at_once_is_logged_at_the_failing_tap()
        {
            KeepTheSave();
            KeepTheChoiceToSend();
            PlayDataKeeper keeper = Open();

            keeper.Ended(PlayToAFail(keeper), EndedBy.SlotsFull);

            Assert.That(Names(KeptOutbox().Batches.Single()), Is.EqualTo(new[] { "session_start", "level_start", "fail_detail", "level_end", "pencil_marks", "insight_used" }), "the events kept at the failing tap");
        }

        [Test]
        public void An_end_told_while_a_fail_is_in_analysis_is_logged_after_it()
        {
            KeepTheSave();
            KeepTheChoiceToSend();
            PlayDataKeeper keeper = Open(AnalyseAfterAWhile);

            keeper.Ended(PlayToAFail(keeper), EndedBy.SlotsFull);
            IReadOnlyList<string> atTheTap = Names(KeptOutbox().Batches.Single());
            keeper.Ended(new GameSession(LevelOne(), keeper.Clock, ended: _ => { }), EndedBy.Quit);

            Assert.That(atTheTap, Is.EqualTo(new[] { "session_start", "level_start" }), "the events kept at the failing tap");
            Assert.That(Names(KeptOutbox().Batches.Single()), Is.EqualTo(new[] { "session_start", "level_start", "fail_detail", "level_end", "pencil_marks", "insight_used", "level_end", "pencil_marks", "insight_used" }), "the events kept");
        }

        [Test]
        public void An_answer_given_while_a_fail_is_in_analysis_comes_after_its_end_in_the_outbox()
        {
            KeepTheSave();
            KeepTheChoiceToSend();
            PlayDataKeeper keeper = Open(AnalyseAfterAWhile);

            keeper.Ended(PlayToAFail(keeper), EndedBy.SlotsFull);
            IReadOnlyList<string> atTheTap = Names(KeptOutbox().Batches.Single());
            keeper.Answered(new PlayDataConsent.NotSending(Parsed(NoticeVersion.Parse("greybox-1")), new UtcInstant(_seconds)));

            Assert.That(atTheTap, Is.EqualTo(new[] { "session_start", "level_start" }), "the events kept at the failing tap");
            Assert.That(keeper.Data.Log.HasValue, Is.False, "whether a log is kept after the answer");
            Assert.That(Names(KeptOutbox().Batches.Single()), Is.EqualTo(new[] { "session_start", "level_start", "fail_detail", "level_end", "pencil_marks", "insight_used" }), "the events the outbox's file kept");
        }

        [Test]
        public void An_answer_to_whose_fault_a_fail_was_told_while_it_is_in_analysis_comes_after_its_end_in_the_outbox()
        {
            KeepTheSave();
            KeepTheChoiceToSend();
            PlayDataKeeper keeper = Open(AnalyseAfterAWhile);

            keeper.Ended(PlayToAFail(keeper), EndedBy.SlotsFull);
            IReadOnlyList<string> atTheTap = Names(KeptOutbox().Batches.Single());
            keeper.Offers.FaultTold(SelfBlameAnswer.Unfair, new PerMille(1000));

            Assert.That(keeper.Offers.LogsPlay, Is.True, "whether the keeper's book logs play");
            Assert.That(atTheTap, Is.EqualTo(new[] { "session_start", "level_start" }), "the events kept at the failing tap");
            Assert.That(Names(KeptOutbox().Batches.Single()), Is.EqualTo(new[] { "session_start", "level_start", "fail_detail", "level_end", "pencil_marks", "insight_used", "self_blame" }), "the events the outbox's file kept once the answer was told");
        }

        [Test]
        public void An_attempt_started_while_a_fail_is_in_analysis_waits_for_it_and_logs_it_first()
        {
            KeepTheSave();
            KeepTheChoiceToSend();
            PlayDataKeeper keeper = Open(AnalyseAfterAWhile);

            keeper.Ended(PlayToAFail(keeper), EndedBy.SlotsFull);
            IReadOnlyList<string> atTheTap = Names(KeptOutbox().Batches.Single());
            _ = Play(keeper);

            Assert.That(atTheTap, Is.EqualTo(new[] { "session_start", "level_start" }), "the events kept at the failing tap");
            Assert.That(Names(KeptOutbox().Batches.Single()), Is.EqualTo(new[] { "session_start", "level_start", "fail_detail", "level_end", "pencil_marks", "insight_used", "level_start" }), "the events kept once the next attempt started");
        }

        [Test]
        public void Going_to_the_background_while_a_fail_is_in_analysis_sends_its_end()
        {
            KeepTheSave();
            KeepTheChoiceToSend();
            PlayDataKeeper keeper = Open(AnalyseAfterAWhile);

            keeper.Ended(PlayToAFail(keeper), EndedBy.SlotsFull);
            IReadOnlyList<string> atTheTap = Names(KeptOutbox().Batches.Single());
            keeper.Paused(true);

            Assert.That(atTheTap, Is.EqualTo(new[] { "session_start", "level_start" }), "the events kept at the failing tap");
            Assert.That(_sink.Written.Count, Is.EqualTo(1), "the writes");
            Assert.That(_sink.Written[0].Body, Does.Contain("\"fail_detail\""), "the batch written");
        }

        [Test]
        public void An_analysis_that_threw_rethrows_at_the_next_frame_its_detail_unlogged_and_play_goes_on()
        {
            KeepTheSave();
            KeepTheChoiceToSend();
            var analysis = new TaskCompletionSource<FailFacts>();
            PlayDataKeeper keeper = Open(_ => analysis.Task);

            keeper.Ended(PlayToAFail(keeper), EndedBy.SlotsFull);
            analysis.SetException(new InvalidOperationException("The analysis broke."));
            InvalidOperationException? thrown = Assert.Throws<InvalidOperationException>(keeper.EachFrame);
            keeper.EachFrame();
            _ = Play(keeper);

            Assert.That(thrown?.Message, Is.EqualTo("The analysis broke."), "the exception rethrown");
            Assert.That(Names(KeptOutbox().Batches.Single()), Is.EqualTo(new[] { "session_start", "level_start", "level_end", "pencil_marks", "insight_used", "level_start" }), "the events kept");
        }

        [Test]
        public void An_analysis_that_threw_while_an_attempt_started_lets_it_start_and_rethrows_at_the_next_frame()
        {
            KeepTheSave();
            KeepTheChoiceToSend();
            var analysis = new TaskCompletionSource<FailFacts>();
            PlayDataKeeper keeper = Open(_ => analysis.Task);

            keeper.Ended(PlayToAFail(keeper), EndedBy.SlotsFull);
            analysis.SetException(new InvalidOperationException("The analysis broke."));
            _ = Play(keeper);
            IReadOnlyList<string> started = Names(KeptOutbox().Batches.Single());
            InvalidOperationException? thrown = Assert.Throws<InvalidOperationException>(keeper.EachFrame);
            keeper.EachFrame();

            Assert.That(started, Is.EqualTo(new[] { "session_start", "level_start", "level_end", "pencil_marks", "insight_used", "level_start" }), "the events kept once the next attempt started");
            Assert.That(thrown?.Message, Is.EqualTo("The analysis broke."), "the exception rethrown");
        }

        [Test]
        public void A_fail_whose_card_shows_has_its_cause_worked_out_while_the_player_chooses_and_its_detail_logged_at_the_fail()
        {
            KeepTheSave();
            KeepTheChoiceToSend();
            int whole = 0;
            var besideTheScreens = new List<OfferFacts>();
            PlayDataKeeper keeper = Open(
                failed =>
                {
                    whole++;
                    return AnalyseAtOnce(failed);
                },
                (failed, facts) =>
                {
                    besideTheScreens.Add(facts);
                    return Task.FromResult(failed.AnalyseWith(facts));
                });
            GameSession session = PlayToAFail(keeper);
            OfferFacts facts = OfferOf(session);

            keeper.FailShown(session, facts);
            IReadOnlyList<string> whileThePlayerChooses = Names(KeptOutbox().Batches.Single());
            keeper.Ended(session, EndedBy.SlotsFull);

            Assert.That(besideTheScreens, Is.EqualTo(new[] { facts }), "the fail screen's facts each cause was worked out beside");
            Assert.That(whole, Is.Zero, "the whole analyses started");
            Assert.That(whileThePlayerChooses, Is.EqualTo(new[] { "session_start", "level_start", "fail_detail" }), "the events kept while the player chooses");
            Assert.That(Names(KeptOutbox().Batches.Single()), Is.EqualTo(new[] { "session_start", "level_start", "fail_detail", "level_end", "pencil_marks", "insight_used" }), "the events kept at the end");
        }

        [Test]
        public void A_fail_given_up_on_its_card_keeps_the_detail_logged_at_the_fail()
        {
            KeepTheSave();
            KeepTheChoiceToSend();
            int whole = 0;
            int besideTheScreens = 0;
            PlayDataKeeper keeper = Open(
                failed =>
                {
                    whole++;
                    return AnalyseAtOnce(failed);
                },
                (failed, facts) =>
                {
                    besideTheScreens++;
                    return Task.FromResult(failed.AnalyseWith(facts));
                });
            GameSession session = PlayToAFail(keeper);
            keeper.FailShown(session, OfferOf(session));

            Assert.That(session.Concede(), Is.True, "the premise: the lost level is given up on its card");
            keeper.Ended(session, EndedBy.Concede);

            Assert.That(besideTheScreens, Is.EqualTo(1), "the causes worked out beside the fail screen's facts");
            Assert.That(whole, Is.Zero, "the whole analyses started");
            Assert.That(Names(KeptOutbox().Batches.Single()), Is.EqualTo(new[] { "session_start", "level_start", "fail_detail", "level_end", "pencil_marks", "insight_used" }), "the events kept at the end");
        }

        [Test]
        public void Each_fail_of_an_attempt_that_went_on_after_a_rewind_has_its_own_detail()
        {
            KeepTheSave();
            KeepTheChoiceToSend();
            int whole = 0;
            int besideTheScreens = 0;
            PlayDataKeeper keeper = Open(
                failed =>
                {
                    whole++;
                    return AnalyseAtOnce(failed);
                },
                (failed, facts) =>
                {
                    besideTheScreens++;
                    return Task.FromResult(failed.AnalyseWith(facts));
                });
            GameSession session = PlayToAFail(keeper);
            keeper.FailShown(session, OfferOf(session));

            Assert.That(session.Rewind(new MoveCount(1)), Is.True, "the premise: the attempt goes on after a rewind of one");
            _ = session.Tap(new PieceId(3));
            Assert.That(session.Outcome, Is.InstanceOf<Outcome.Failed>(), "the premise: the attempt fails again");
            keeper.Ended(session, EndedBy.SlotsFull);

            Assert.That(besideTheScreens, Is.EqualTo(1), "the causes worked out beside a fail screen's facts");
            Assert.That(whole, Is.EqualTo(1), "the whole analyses started: the second fail's, whose card never showed");
            Assert.That(Names(KeptOutbox().Batches.Single()), Is.EqualTo(new[] { "session_start", "level_start", "fail_detail", "fail_detail", "level_end", "pencil_marks", "insight_used" }), "the events kept at the end");
        }

        [Test]
        public void A_fail_rescued_by_the_spare_has_its_detail_kept_at_the_fail_before_its_attempt_ends()
        {
            KeepTheSave();
            KeepTheChoiceToSend();
            var analysis = new TaskCompletionSource<FailFacts>();
            FailedAttempt? given = null;
            PlayDataKeeper keeper = Open(
                AnalyseAtOnce,
                (failed, _) =>
                {
                    given = failed;
                    return analysis.Task;
                });
            GameSession session = PlayToAFail(keeper);
            keeper.FailShown(session, OfferOf(session));

            Assert.That(session.TakeSpare(), Is.True, "the premise: the attempt goes on with the spare");
            keeper.EachFrame();
            IReadOnlyList<string> whileItRuns = Names(KeptOutbox().Batches.Single());
            analysis.SetResult(AnalysisOf(given));
            keeper.EachFrame();
            IReadOnlyList<string> onceDone = Names(KeptOutbox().Batches.Single());
            keeper.Ended(session, EndedBy.Quit);

            Assert.That(whileItRuns, Is.EqualTo(new[] { "session_start", "level_start" }), "the events kept while the analysis runs");
            Assert.That(onceDone, Is.EqualTo(new[] { "session_start", "level_start", "fail_detail" }), "the events kept once it is done, which an app stopped then keeps");
            Assert.That(Names(KeptOutbox().Batches.Single()), Is.EqualTo(new[] { "session_start", "level_start", "fail_detail", "level_end", "pencil_marks", "insight_used" }), "the events kept once the attempt is left");
        }

        [Test]
        public void A_fail_given_up_while_its_analysis_runs_is_logged_behind_it_each_at_its_own_moment()
        {
            KeepTheSave();
            KeepTheChoiceToSend();
            var analysis = new TaskCompletionSource<FailFacts>();
            FailedAttempt? given = null;
            int whole = 0;
            PlayDataKeeper keeper = Open(
                failed =>
                {
                    whole++;
                    return AnalyseAtOnce(failed);
                },
                (failed, _) =>
                {
                    given = failed;
                    return analysis.Task;
                });
            GameSession session = PlayToAFail(keeper);
            long atTheFail = _seconds;
            keeper.FailShown(session, OfferOf(session));

            _seconds += 30;
            Assert.That(session.Concede(), Is.True, "the premise: the lost level is given up on its card");
            keeper.Ended(session, EndedBy.Concede);
            IReadOnlyList<string> givenUp = Names(KeptOutbox().Batches.Single());
            analysis.SetResult(AnalysisOf(given));
            keeper.EachFrame();
            OutboxBatch kept = KeptOutbox().Batches.Single();

            Assert.That(whole, Is.Zero, "the whole analyses started");
            Assert.That(givenUp, Is.EqualTo(new[] { "session_start", "level_start" }), "the events kept once the level is given up while the analysis runs");
            Assert.That(Names(kept), Is.EqualTo(new[] { "session_start", "level_start", "fail_detail", "level_end", "pencil_marks", "insight_used" }), "the events kept once it is done");
            Assert.That(Times(kept)[2], Is.EqualTo(atTheFail), "the moment of the detail: the card's");
            Assert.That(Times(kept)[3], Is.EqualTo(atTheFail + 30), "the moment of the end");
        }

        [Test]
        public void A_second_fail_s_card_waits_for_the_first_fail_s_analysis_so_each_detail_comes_in_the_order_of_play()
        {
            KeepTheSave();
            KeepTheChoiceToSend();
            int whole = 0;
            PlayDataKeeper keeper = Open(
                failed =>
                {
                    whole++;
                    return AnalyseAtOnce(failed);
                },
                AnalyseWithAfterAWhile);
            GameSession session = PlayToAFail(keeper);
            keeper.FailShown(session, OfferOf(session));
            IReadOnlyList<string> atTheFirstCard = Names(KeptOutbox().Batches.Single());

            Assert.That(session.Rewind(new MoveCount(1)), Is.True, "the premise: the attempt goes on after a rewind of one");
            _ = session.Tap(new PieceId(3));
            Assert.That(session.Outcome, Is.InstanceOf<Outcome.Failed>(), "the premise: the attempt fails again");
            keeper.FailShown(session, OfferOf(session));
            IReadOnlyList<string> atTheSecondCard = Names(KeptOutbox().Batches.Single());
            keeper.Ended(session, EndedBy.SlotsFull);
            _ = Play(keeper);

            Assert.That(whole, Is.Zero, "the whole analyses started");
            Assert.That(atTheFirstCard, Is.EqualTo(new[] { "session_start", "level_start" }), "the events kept at the first card");
            Assert.That(atTheSecondCard, Is.EqualTo(new[] { "session_start", "level_start", "fail_detail" }), "the events kept at the second card");
            Assert.That(Names(KeptOutbox().Batches.Single()), Is.EqualTo(new[] { "session_start", "level_start", "fail_detail", "fail_detail", "level_end", "pencil_marks", "insight_used", "level_start" }), "the events kept once the next attempt started");
        }

        [Test]
        public void At_most_twenty_writes_start_on_a_UTC_day()
        {
            KeepTheSave();
            KeepTheChoiceToSend();
            PlayDataKeeper keeper = Open();

            for (int round = 0; round < 21; round++)
            {
                keeper.Ended(Play(keeper), EndedBy.Quit);
                keeper.Paused(true);
                keeper.Paused(false);
            }

            int writesOnTheDay = _sink.Written.Count;
            bool pendingAtTheEnd = KeptOutbox().Batches.Single().IsWritePending;
            _seconds += 24 * 60 * 60;
            keeper.Paused(true);

            Assert.That(writesOnTheDay, Is.EqualTo(PlayData.WritesPerDay.Value), "the writes started on the first day");
            Assert.That(pendingAtTheEnd, Is.True, "whether the last round's changes wait for the next day");
            Assert.That(_sink.Written.Count, Is.EqualTo(PlayData.WritesPerDay.Value + 1), "the writes once the next day came");
        }

        [Test]
        public void An_attempt_left_for_the_list_is_watched_no_more()
        {
            KeepTheSave();
            KeepTheChoiceToSend();
            PlayDataKeeper keeper = Open();

            keeper.Ended(Play(keeper), EndedBy.Quit);
            _steadyMs = GameSession.StallAfterMs + 1;
            keeper.EachFrame();

            Assert.That(Stalls(), Is.EqualTo(0), "the stalls logged");
        }

        [Test]
        public void An_attempt_starts_the_play_clock_that_a_lost_focus_or_a_forgotten_cover_left_standing()
        {
            KeepTheSave();
            PlayDataKeeper keeper = Open();

            keeper.Focused(false);
            keeper.Clock.BoardCovered(true);
            _steadyMs = 5_000;
            _ = Play(keeper);
            _steadyMs = 7_000;

            Assert.That(keeper.Clock.Elapsed.Value, Is.EqualTo(2_000), "the play time since the attempt started");
        }

        [Test]
        public void An_outbox_file_that_cannot_be_read_is_not_written_over_and_the_log_begins_once_it_can_be()
        {
            KeepTheSave();
            KeepTheChoiceToSend();
            Open().Paused(true);
            string kept = File.ReadAllText(PathOf(PlayDataKeeper.OutboxFileName));
            PlayDataKeeper again;

            using (new FileStream(PathOf(PlayDataKeeper.OutboxFileName), FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            {
                LogAssert.Expect(LogType.Error, new Regex("could not be read"));
                again = Open();
            }

            bool awaitedWhileShut = again.Data.AwaitsLog;
            string afterTheLaunch = File.ReadAllText(PathOf(PlayDataKeeper.OutboxFileName));
            _ = Play(again);

            Assert.That(awaitedWhileShut, Is.True, "whether the log waited while the file was shut");
            Assert.That(afterTheLaunch, Is.EqualTo(kept), "the outbox's file after the launch");
            Assert.That(Names(KeptOutbox().Batches.Single()), Is.EqualTo(new[] { "session_start", "level_start" }), "the events kept once the log began");
        }

        [Test]
        public void The_counts_outlive_the_app_and_a_launch_after_half_an_hour_ends_the_last_session()
        {
            KeepTheSave();
            KeepTheChoiceToSend();
            Open().Paused(true);

            _seconds += HalfAnHour;
            PlayDataKeeper again = Open();
            IReadOnlyList<OutboxBatch> batches = KeptOutbox().Batches;

            Assert.That(again.Data.Counters.Session, Is.EqualTo(new GameSessionNumber(2)), "the session after the launch");
            Assert.That(File.ReadAllText(PathOf(PlayDataKeeper.CountersFileName)), Does.StartWith("covered-lot-greybox-counters 1\nsession 2\n"), "the counts' file");
            Assert.That(Names(batches[0]), Is.EqualTo(new[] { "session_start", "session_end" }), "the last session's events");
            Assert.That(batches.Select(batch => batch.Session.Value), Is.EqualTo(new[] { 1, 2 }), "the sessions in the outbox");
        }

        [Test]
        public void Choosing_to_send_during_a_run_begins_the_log_at_once()
        {
            KeepTheSave();
            PlayDataKeeper keeper = Open();
            bool outboxBefore = File.Exists(PathOf(PlayDataKeeper.OutboxFileName));

            keeper.Answered(new PlayDataConsent.Sending(Parsed(NoticeVersion.Parse("greybox-1")), new UtcInstant(Start)));

            Assert.That(outboxBefore, Is.False, "whether the outbox's file existed before the answer");
            Assert.That(Names(KeptOutbox().Batches.Single()), Is.EqualTo(new[] { "session_start" }), "the events kept once the player chose to send");
            Assert.That(File.ReadAllText(PathOf(PlayDataKeeper.ConsentFileName)), Is.EqualTo("covered-lot-greybox-consent 1\nsending greybox-1 1796000000\n"), "the consent's file");
        }

        [Test]
        public void The_screens_answers_are_kept_under_the_notice_greybox_1_at_the_phone_s_moment()
        {
            KeepTheSave();
            PlayDataKeeper keeper = Open();
            bool unanswered = !keeper.Consent.HasValue;

            _seconds += 5;
            keeper.PlayWithoutSending();
            string notSending = File.ReadAllText(PathOf(PlayDataKeeper.ConsentFileName));
            bool logAfterNotSending = keeper.Data.Log.HasValue;
            _seconds += 5;
            keeper.SendMyPlayData();
            string sending = File.ReadAllText(PathOf(PlayDataKeeper.ConsentFileName));
            bool logAfterSending = keeper.Data.Log.HasValue;
            _seconds += 5;
            keeper.StopAndDelete();

            Assert.That(unanswered, Is.True, "whether the keeper kept an answer before any");
            Assert.That(notSending, Is.EqualTo("covered-lot-greybox-consent 1\nnot-sending greybox-1 1796000005\n"), "the consent's file after Play without sending");
            Assert.That(logAfterNotSending, Is.False, "whether a log began after Play without sending");
            Assert.That(sending, Is.EqualTo("covered-lot-greybox-consent 1\nsending greybox-1 1796000010\n"), "the consent's file after Send my play data");
            Assert.That(logAfterSending, Is.True, "whether a log began after Send my play data");
            Assert.That(File.ReadAllText(PathOf(PlayDataKeeper.ConsentFileName)), Is.EqualTo("covered-lot-greybox-consent 1\nwithdrawn 1796000015\n"), "the consent's file after Stop and delete");
            Assert.That(keeper.Consent.TryGet(out PlayDataConsent? kept) && kept is PlayDataConsent.Withdrawn, Is.True, "the answer the keeper keeps last");
        }

        [Test]
        public void Withdrawal_deletes_the_play_data_on_the_phone_and_at_the_sink_and_nothing_is_logged_after()
        {
            KeepTheSave();
            KeepTheChoiceToSend();
            PlayDataKeeper keeper = Open();
            keeper.Ended(Play(keeper), EndedBy.Quit);
            keeper.Paused(true);
            keeper.Paused(false);

            keeper.Answered(new PlayDataConsent.Withdrawn(new UtcInstant(Start + 50)));
            bool outboxAfter = File.Exists(PathOf(PlayDataKeeper.OutboxFileName));
            bool attemptsAfter = File.Exists(PathOf(PlayDataKeeper.AttemptsFileName));
            keeper.Ended(Play(keeper), EndedBy.Quit);
            keeper.Paused(true);

            Assert.That(outboxAfter, Is.False, "whether the outbox's file is left after the withdrawal");
            Assert.That(attemptsAfter, Is.False, "whether the attempt counts' file is left after the withdrawal");
            Assert.That(_sink.Deletes, Is.EqualTo(1), "the deletions the sink was asked for");
            Assert.That(_sink.Written.Count, Is.EqualTo(1), "the writes, none after the withdrawal");
            Assert.That(File.Exists(PathOf(PlayDataKeeper.OutboxFileName)), Is.False, "whether an outbox's file came back after the withdrawal");
            Assert.That(File.ReadAllText(PathOf(PlayDataKeeper.ConsentFileName)), Is.EqualTo("covered-lot-greybox-consent 1\nwithdrawn 1796000050\n"), "the consent's file");
        }

        [Test]
        public void A_withdrawal_while_a_write_is_out_asks_the_sink_to_delete_once_the_write_is_reported()
        {
            KeepTheSave();
            KeepTheChoiceToSend();
            PlayDataKeeper keeper = Open();
            _sink.Holds = true;
            keeper.Paused(true);
            keeper.Paused(false);

            keeper.Answered(new PlayDataConsent.Withdrawn(new UtcInstant(Start + 50)));
            keeper.Answered(new PlayDataConsent.Withdrawn(new UtcInstant(Start + 60)));
            int deletesWhileOut = _sink.Deletes;
            _sink.ReportHeld();

            Assert.That(deletesWhileOut, Is.EqualTo(0), "the deletions asked for while the write was out, after two withdrawals");
            Assert.That(_sink.Deletes, Is.EqualTo(1), "the deletions asked for once it was reported");
            Assert.That(File.Exists(PathOf(PlayDataKeeper.EraseFileName)), Is.False, "whether an erase is still owed once done");
        }

        [Test]
        public void An_erase_not_done_is_owed_until_a_launch_has_it_done_and_then_no_more()
        {
            KeepTheSave();
            KeepTheChoiceToSend();
            PlayDataKeeper keeper = Open();
            _sink.EraseAnswer = SinkResult.Unreachable;
            LogAssert.Expect(LogType.Warning, new Regex("could not all be deleted yet"));
            keeper.Answered(new PlayDataConsent.Withdrawn(new UtcInstant(Start + 50)));
            bool owedAfterTheRefusal = File.Exists(PathOf(PlayDataKeeper.EraseFileName));

            _sink.EraseAnswer = SinkResult.Done;
            _ = Open();
            bool owedAfterTheSecondLaunch = File.Exists(PathOf(PlayDataKeeper.EraseFileName));
            _ = Open();

            Assert.That(owedAfterTheRefusal, Is.True, "whether the erase is owed after the sink could not do it");
            Assert.That(owedAfterTheSecondLaunch, Is.False, "whether it is owed once a launch had it done");
            Assert.That(_sink.Deletes, Is.EqualTo(2), "the deletions asked for: at the withdrawal and at the launch after it, and no more");
        }

        [Test]
        public void A_withdrawal_is_final_on_the_install()
        {
            KeepTheSave();
            KeepTheChoiceToSend();
            PlayDataKeeper keeper = Open();
            keeper.Answered(new PlayDataConsent.Withdrawn(new UtcInstant(Start + 50)));

            keeper.Answered(new PlayDataConsent.Sending(Parsed(NoticeVersion.Parse("greybox-1")), new UtcInstant(Start + 70)));
            _ = Play(keeper);
            keeper.Paused(true);

            Assert.That(keeper.Data.IsWithdrawn, Is.True, "whether the player is still withdrawn");
            Assert.That(keeper.Data.Log.HasValue, Is.False, "whether a log began");
            Assert.That(File.ReadAllText(PathOf(PlayDataKeeper.ConsentFileName)), Does.StartWith("covered-lot-greybox-consent 1\nwithdrawn "), "the consent's file");
            Assert.That(_sink.Written, Is.Empty, "the writes the sink was given");
        }

        [Test]
        public void A_withdrawal_whose_answer_cannot_be_kept_leaves_no_earlier_answer_to_read()
        {
            KeepTheSave();
            KeepTheChoiceToSend();
            PlayDataKeeper keeper = Open();
            Directory.CreateDirectory(PathOf(PlayDataKeeper.ConsentFileName + ".new"));

            LogAssert.Expect(LogType.Error, new Regex("could not be written"));
            LogAssert.Expect(LogType.Error, new Regex("could not be deleted"));
            keeper.Answered(new PlayDataConsent.Withdrawn(new UtcInstant(Start + 50)));
            Directory.Delete(PathOf(PlayDataKeeper.ConsentFileName + ".new"));
            PlayDataKeeper again = Open();

            Assert.That(File.Exists(PathOf(PlayDataKeeper.ConsentFileName)), Is.False, "whether the earlier answer's file is left");
            Assert.That(again.Data.Consent.HasValue, Is.False, "whether the next launch has an answer");
            Assert.That(again.Data.Log.HasValue, Is.False, "whether the next launch began a log");
        }

        [Test]
        public void A_launch_after_a_withdrawal_stopped_half_way_finishes_it()
        {
            KeepTheSave();
            File.WriteAllText(PathOf(PlayDataKeeper.ConsentFileName), "covered-lot-greybox-consent 1\nwithdrawn 1796000000\n");
            File.WriteAllText(PathOf(PlayDataKeeper.EraseFileName), "covered-lot-greybox-erase 1\n");
            File.WriteAllText(PathOf(PlayDataKeeper.OutboxFileName), "left by a withdrawal stopped half-way");

            PlayDataKeeper keeper = Open();
            _ = Open();

            Assert.That(keeper.Data.IsWithdrawn, Is.True, "whether the player withdrew");
            Assert.That(File.Exists(PathOf(PlayDataKeeper.OutboxFileName)), Is.False, "whether the outbox's file is left");
            Assert.That(File.Exists(PathOf(PlayDataKeeper.EraseFileName)), Is.False, "whether an erase is still owed");
            Assert.That(_sink.Deletes, Is.EqualTo(1), "the deletions the sink was asked for: one, as no erase is owed after it");
        }

        [Test]
        public void Withdrawal_empties_the_sink_tied_to_no_destination()
        {
            KeepTheSave();
            KeepTheChoiceToSend();
            string folder = Path.Combine(_folder, PlayDataKeeper.SinkFolderName);
            var keeper = new PlayDataKeeper(_folder, BuildName.Parse("0.12.0"), new FrontPlayClock(() => _steadyMs), PlayDataRoute.OfTheTest(new PhoneFolderSink(folder)), () => new UtcInstant(_seconds), AnalyseAtOnce);
            keeper.Paused(true);
            int keptBefore = Directory.GetFiles(folder).Length;

            keeper.Answered(new PlayDataConsent.Withdrawn(new UtcInstant(Start + 50)));

            Assert.That(keptBefore, Is.EqualTo(1), "the batches the sink kept before the withdrawal");
            Assert.That(Directory.GetFiles(folder), Is.Empty, "the batches it keeps after");
        }

        [Test]
        public void A_version_that_names_no_build_logs_nothing()
        {
            KeepTheSave();
            KeepTheChoiceToSend();
            var keeper = new PlayDataKeeper(_folder, Option.None<BuildName>(), new FrontPlayClock(() => _steadyMs), PlayDataRoute.OfTheTest(_sink), () => new UtcInstant(_seconds), AnalyseAtOnce);

            keeper.Ended(Play(keeper), EndedBy.Quit);

            Assert.That(keeper.Data.AwaitsLog, Is.True, "whether the log still awaits a build");
            Assert.That(File.Exists(PathOf(PlayDataKeeper.OutboxFileName)), Is.False, "whether the outbox's file exists");
        }

        [Test]
        public void The_sink_tied_to_no_destination_keeps_each_batch_under_its_key_and_deletes_everything()
        {
            string folder = Path.Combine(_folder, PlayDataKeeper.SinkFolderName);
            var sink = new PhoneFolderSink(folder);
            var results = new List<SinkResult>();
            var header = new EnvelopeHeader(GameKind.Jam, Parsed(BuildName.Parse("0.12.0")), Parsed(TesterId.Parse(Code)), Parsed(NoticeVersion.Parse("greybox-1")), new UtcInstant(Start));
            Outbox outbox = Outbox.Empty.Opened(GameSessionNumber.First, header, new UtcInstant(Start)).WithEvent(AnalyticsEvents.SessionStart(new UtcInstant(Start)));
            StartedWrite first = Parsed(outbox.StartWrite(new UtcInstant(Start), new DailyWriteCap(20)));
            Outbox later = first.Outbox.Reported(first.Write, SinkResult.Done).WithEvent(AnalyticsEvents.Stall(new UtcInstant(Start + 5)));
            StartedWrite second = Parsed(later.StartWrite(new UtcInstant(Start + 6), new DailyWriteCap(20)));

            sink.Write(first.Write, results.Add);
            sink.Write(second.Write, results.Add);
            string kept = File.ReadAllText(Path.Combine(folder, Key(1, Start) + ".json"));
            int filesKept = Directory.GetFiles(folder).Length;
            sink.DeleteEverything(results.Add);

            Assert.That(results, Is.EqualTo(new[] { SinkResult.Done, SinkResult.Done, SinkResult.Done }), "the sink's reports");
            Assert.That(kept, Is.EqualTo(second.Write.Body), "the batch's file: its later write");
            Assert.That(filesKept, Is.EqualTo(1), "the files kept for one batch");
            Assert.That(Directory.GetFiles(folder), Is.Empty, "the files left after deleting everything");
        }

        [Test]
        public void A_sink_whose_folder_cannot_be_made_finds_the_destination_unreachable()
        {
            string blocked = Path.Combine(_folder, "blocked");
            File.WriteAllText(blocked, "a file where the folder should be");
            var header = new EnvelopeHeader(GameKind.Jam, Parsed(BuildName.Parse("0.12.0")), Parsed(TesterId.Parse(Code)), Parsed(NoticeVersion.Parse("greybox-1")), new UtcInstant(Start));
            Outbox outbox = Outbox.Empty.Opened(GameSessionNumber.First, header, new UtcInstant(Start)).WithEvent(AnalyticsEvents.SessionStart(new UtcInstant(Start)));
            StartedWrite started = Parsed(outbox.StartWrite(new UtcInstant(Start), new DailyWriteCap(20)));
            var results = new List<SinkResult>();

            LogAssert.Expect(LogType.Error, new Regex("could not be made"));
            new PhoneFolderSink(blocked).Write(started.Write, results.Add);

            Assert.That(results, Is.EqualTo(new[] { SinkResult.Unreachable }), "the sink's report");
        }

        /// <summary>The batch key of the tester's game session opened at the moment given.</summary>
        private static string Key(int session, long openedAt) => Code + "-" + session.ToString(System.Globalization.CultureInfo.InvariantCulture) + "-" + openedAt.ToString(System.Globalization.CultureInfo.InvariantCulture);

        private static IReadOnlyList<string> Names(OutboxBatch batch) =>
            batch.Events.Select(item => item.Find(AnalyticsEvent.NameMember) is JsonString name ? name.Value : "?").ToList();

        /// <summary>The phone's moment each event of the batch was stamped with, in whole seconds since 1970; -1 for an event with none.</summary>
        private static IReadOnlyList<long> Times(OutboxBatch batch) =>
            batch.Events.Select(item => item.Find("client_time_s") is JsonInteger time ? time.Value : -1L).ToList();

        private static T Parsed<T>(Option<T> option) => option.TryGet(out T? value) ? value : throw new AssertionException("Nothing to read.");

        /// <summary>The engine's fail analysis, done before the keeper is given it.</summary>
        private static Task<FailFacts> AnalyseAtOnce(FailedAttempt failed) => Task.FromResult(failed.Analyse());

        /// <summary>
        /// The engine's fail analysis on a worker thread that first waits half a second, so the analysis still runs when
        /// the keeper is next told anything.
        /// </summary>
        private static Task<FailFacts> AnalyseAfterAWhile(FailedAttempt failed) =>
            Task.Run(() =>
            {
                Thread.Sleep(500);
                return failed.Analyse();
            });

        /// <summary>
        /// The fail cause's analysis beside the fail screen's facts, on a worker thread that first waits half a second, so
        /// the analysis still runs when the keeper is next told anything.
        /// </summary>
        private static Task<FailFacts> AnalyseWithAfterAWhile(FailedAttempt failed, OfferFacts facts) =>
            Task.Run(() =>
            {
                Thread.Sleep(500);
                return failed.AnalyseWith(facts);
            });

        /// <summary>The facts of the fail the keeper gave to analyse.</summary>
        private static FailFacts AnalysisOf(FailedAttempt? failed) =>
            failed is null ? throw new AssertionException("No fail was given to analyse.") : failed.Analyse();

        /// <summary>A keeper of the test's folder, on the test's clocks and sink, under build 0.12.0, that has each fail analysed at once.</summary>
        private PlayDataKeeper Open() => Open(AnalyseAtOnce);

        /// <summary>A keeper of the test's folder, on the test's clocks and sink, under build 0.12.0, with the fail analysis given.</summary>
        private PlayDataKeeper Open(Func<FailedAttempt, Task<FailFacts>> analyse) =>
            new PlayDataKeeper(_folder, BuildName.Parse("0.12.0"), new FrontPlayClock(() => _steadyMs), PlayDataRoute.OfTheTest(_sink), () => new UtcInstant(_seconds), analyse);

        /// <summary>
        /// A keeper of the test's folder, on the test's clocks and sink, under build 0.12.0, with the whole fail analysis
        /// given and the cause's analysis beside a fail screen's facts.
        /// </summary>
        private PlayDataKeeper Open(Func<FailedAttempt, Task<FailFacts>> analyse, Func<FailedAttempt, OfferFacts, Task<FailFacts>> analyseWith) =>
            new PlayDataKeeper(_folder, BuildName.Parse("0.12.0"), new FrontPlayClock(() => _steadyMs), PlayDataRoute.OfTheTest(_sink), () => new UtcInstant(_seconds), analyse, analyseWith);

        /// <summary>The fail screen's facts of the session's fail.</summary>
        private static OfferFacts OfferOf(GameSession session) =>
            session.FailToAnalyse().TryGet(out FailedAttempt? failed) ? failed.Offer() : throw new AssertionException("No fail to analyse.");

        /// <summary>An attempt at form A's Level 1, on the keeper's play clock, which the keeper is told has started.</summary>
        private static GameSession Play(PlayDataKeeper keeper)
        {
            var session = new GameSession(LevelOne(), keeper.Clock, ended: _ => { });
            keeper.Started(session);
            return session;
        }

        /// <summary>An attempt at form A's Level 1, which the keeper is told has started, lost to taps that fill its five bays.</summary>
        private static GameSession PlayToAFail(PlayDataKeeper keeper)
        {
            GameSession session = Play(keeper);
            foreach (byte piece in new byte[] { 0, 5, 6, 8, 3 })
            {
                _ = session.Tap(new PieceId(piece));
            }

            Assert.That(session.Outcome, Is.InstanceOf<Outcome.Failed>(), "the attempt's outcome");
            return session;
        }

        /// <summary>An attempt at form A's Level 1, which the keeper is told has started, won along the par search's order.</summary>
        private static GameSession PlayToAWin(PlayDataKeeper keeper)
        {
            GameSession session = Play(keeper);
            LotLevel level = session.Entry.Level;
            if (!(LotSolver.PeakPar(level, level.Bays.AsCapacity, new NodeBudget(200_000)) is PeakParResult.Found found))
            {
                throw new AssertionException("The par search found no winning order.");
            }

            foreach (Exit exit in found.Path)
            {
                _ = session.Tap(exit.Piece);
            }

            Assert.That(session.Outcome, Is.InstanceOf<Outcome.Won>(), "the attempt's outcome");
            return session;
        }

        /// <summary>Form A's Level 1, loaded once.</summary>
        private static CatalogueEntry LevelOne()
        {
            if (_levelOne is null)
            {
                CatalogueResult catalogue = LevelCatalogue.Load(new ResourcesLevelTexts(), TestForm.A);
                _levelOne = catalogue is CatalogueResult.Ready ready ? ready.Entries[1] : throw new AssertionException("Form A did not load.");
            }

            return _levelOne;
        }

        private void KeepTheSave() => new FileTestSaves(_folder).Write(TestSave.Start(new TestPlayer.Tester(Parsed(TesterCode.Parse(Code)))));

        private void KeepTheChoiceToSend() =>
            File.WriteAllText(PathOf(PlayDataKeeper.ConsentFileName), PlayDataConsentText.Write(new PlayDataConsent.Sending(Parsed(NoticeVersion.Parse("greybox-1")), new UtcInstant(Start - 100))));

        private Outbox KeptOutbox() =>
            OutboxText.Read(File.ReadAllText(PathOf(PlayDataKeeper.OutboxFileName))) is FileLoadResult<Outbox>.Loaded loaded
                ? loaded.Value
                : throw new AssertionException("The outbox's file does not read.");

        private int Stalls() => KeptOutbox().Batches.Sum(batch => Names(batch).Count(name => name == "stall"));

        private string[] FileNames() => Directory.GetFiles(_folder).Select(Path.GetFileName).OrderBy(name => name, StringComparer.Ordinal).ToArray();

        private string PathOf(string name) => Path.Combine(_folder, name);

        /// <summary>
        /// A sink that writes down each write and deletion it is given, and answers each at once, or, while it holds, keeps a
        /// write's report until <see cref="ReportHeld"/>.
        /// </summary>
        private sealed class RecordingSink : IAnalyticsSink
        {
            /// <summary>The report held back; null while none is.</summary>
            private Action<SinkResult>? _held;

            public SinkResult Answer { get; set; } = SinkResult.Done;

            public bool Holds { get; set; }

            public List<PendingWrite> Written { get; } = new List<PendingWrite>();

            public int Deletes { get; private set; }

            public SinkResult EraseAnswer { get; set; } = SinkResult.Done;

            public void Write(PendingWrite write, Action<SinkResult> reported)
            {
                Written.Add(write);
                if (Holds)
                {
                    _held = reported;
                }
                else
                {
                    reported(Answer);
                }
            }

            /// <summary>Gives the write held back its report.</summary>
            public void ReportHeld()
            {
                Action<SinkResult> held = _held ?? throw new AssertionException("No write's report is held.");
                _held = null;
                held(Answer);
            }

            public void DeleteEverything(Action<SinkResult> reported)
            {
                Deletes++;
                reported(EraseAnswer);
            }
        }
    }
}
