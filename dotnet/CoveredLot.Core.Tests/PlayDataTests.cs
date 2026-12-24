using System;
using System.Linq;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Data;
using CoveredLot.Core.Session;
using CoveredLot.Core.Testing;
using CoveredLot.Core.Tests.Support;
using PuzzleCore;
using SharedClient;
using SharedClient.Analytics;
using Xunit;
using Xunit.Sdk;
using static CoveredLot.Core.Tests.Support.PlayDataSamples;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The play data the game keeps (P12 item 8): the game-session counts at a launch and as the app goes to the
    /// background and back; the log begun only for a player who chose to send, over the outbox the files kept; a new
    /// game session ending the last one in the log at the moment play in it stopped; play logged with the counts' latest
    /// moment moved on; and counts that were lost moved past the outbox, so no batch reopens.
    /// </summary>
    public sealed class PlayDataTests
    {
        /// <summary>A game session ends after 30 minutes in the background.</summary>
        private const long HalfAnHour = 30 * 60;

        [Fact]
        public void A_first_launch_counts_from_the_first_session_and_logs_nothing_until_asked()
        {
            PlayData data = PlayData.Launched(Option.None<PlayCounters>(), Option.None<PlayDataConsent>(), At(0));

            Assert.Equal(GameSessionNumber.First, data.Counters.Session);
            Assert.False(data.Counters.BackgroundSince.HasValue);
            Assert.False(data.AwaitsLog);
            Assert.False(data.Log.HasValue);
            Assert.False(data.LastEnd.HasValue);
            Assert.Same(data, data.Begun(Build, Tester, Outbox.Empty, AttemptCounts.None, At(1)));
        }

        [Theory]
        [InlineData(HalfAnHour - 1, 1)]
        [InlineData(HalfAnHour, 2)]
        public void A_launch_after_half_an_hour_in_the_background_starts_a_new_session(long away, int session)
        {
            PlayCounters kept = PlayCounters.FirstLaunch(At(0)).Backgrounded(At(100));

            PlayData data = PlayData.Launched(Option.Some(kept), Option.None<PlayDataConsent>(), At(100 + away));

            Assert.Equal(new GameSessionNumber(session), data.Counters.Session);
            Assert.Equal(session == 2, data.LastEnd.HasValue);
        }

        [Fact]
        public void A_launch_after_a_stop_without_the_background_counts_the_time_away_from_the_last_event()
        {
            PlayCounters kept = PlayCounters.FirstLaunch(At(0)).Foregrounded(At(500));

            PlayData data = PlayData.Launched(Option.Some(kept), Option.None<PlayDataConsent>(), At(500 + HalfAnHour));
            SessionEnd end = Parsed(data.LastEnd);

            Assert.Equal(new GameSessionNumber(2), data.Counters.Session);
            Assert.Equal(GameSessionNumber.First, end.Session);
            Assert.Equal(At(500), end.At);
        }

        [Fact]
        public void Only_the_choice_to_send_awaits_a_log()
        {
            Option<PlayDataConsent>[] answers =
            {
                Option.None<PlayDataConsent>(),
                Option.Some<PlayDataConsent>(new PlayDataConsent.NotSending(Sending.Notice, At(-5))),
                Option.Some<PlayDataConsent>(new PlayDataConsent.Withdrawn(At(-5))),
                Option.Some<PlayDataConsent>(Sending),
            };

            bool[] awaits = answers.Select(answer => PlayData.Launched(Option.None<PlayCounters>(), answer, At(0)).AwaitsLog).ToArray();
            PlayData begun = PlayData.Launched(Option.None<PlayCounters>(), answers[3], At(0)).Begun(Build, Tester, Outbox.Empty, AttemptCounts.None, At(1));

            Assert.Equal(new[] { false, false, false, true }, awaits);
            Assert.False(begun.AwaitsLog);
            Assert.Same(begun, begun.Begun(Build, Tester, Outbox.Empty, AttemptCounts.None, At(2)));
            Assert.Equal(new[] { "session_start" }, Names(Log(begun).Outbox.Batches.Single()));
            Assert.Equal(Tester, Log(begun).Header.Tester);
            Assert.Equal(Sending.At, Log(begun).Header.ConsentGivenAt);
        }

        [Fact]
        public void A_log_begun_at_a_launch_inside_its_session_goes_on_with_its_batch()
        {
            PlayData before = Begun();
            PlayCounters kept = before.Counters.Backgrounded(At(60));

            PlayData data = SendingLaunch(Option.Some(kept), At(600)).Begun(Build, Tester, Log(before).Outbox, Log(before).Attempts, At(600));

            Assert.Equal(new[] { "session_start" }, Names(Log(data).Outbox.Batches.Single()));
            Assert.Equal(BatchState.Open, Log(data).Outbox.Batches.Single().State);
        }

        [Fact]
        public void A_log_begun_at_a_launch_that_started_a_new_session_ends_the_last_one_where_play_stopped()
        {
            PlayData before = Begun();
            PlayCounters kept = before.Counters.Backgrounded(At(60));

            PlayData data = SendingLaunch(Option.Some(kept), At(60 + HalfAnHour)).Begun(Build, Tester, Log(before).Outbox, Log(before).Attempts, At(60 + HalfAnHour));
            OutboxBatch ended = Log(data).Outbox.Batches[0];

            Assert.Equal(new[] { "session_start", "session_end" }, Names(ended));
            Assert.Equal((Start + 60).ToString(System.Globalization.CultureInfo.InvariantCulture), Field(ended.Events[1], AnalyticsEvent.TimeMember));
            Assert.Equal(BatchState.Closed, ended.State);
            Assert.Equal(new GameSessionNumber(2), Log(data).Outbox.Batches[1].Session);
        }

        [Fact]
        public void Counts_that_were_lost_move_past_the_outbox_so_no_batch_reopens()
        {
            Outbox atSessionFive = Log(Begun()).InSession(new GameSessionNumber(5), Option.None<SessionEnd>(), At(9_000)).Outbox;

            PlayData data = SendingLaunch(Option.None<PlayCounters>(), At(9_500)).Begun(Build, Tester, atSessionFive, AttemptCounts.None, At(9_500));
            Outbox outbox = Log(data).Outbox;

            Assert.Equal(new GameSessionNumber(6), data.Counters.Session);
            Assert.Equal(new[] { 1, 5, 6 }, outbox.Batches.Select(batch => batch.Session.Value));
            Assert.Equal(new[] { "session_start" }, Names(outbox.Batches[1]));
            Assert.Equal(BatchState.Closed, outbox.Batches[1].State);
            Assert.Equal(new[] { "session_start" }, Names(outbox.Batches[2]));
        }

        [Fact]
        public void A_return_after_half_an_hour_ends_the_session_in_the_log_and_starts_the_next()
        {
            PlayData data = Begun().Backgrounded(At(200));

            PlayData soon = data.Foregrounded(At(200 + HalfAnHour - 1));
            PlayData late = data.Foregrounded(At(200 + HalfAnHour));

            Assert.Same(Log(data).Outbox, Log(soon).Outbox);
            Assert.Equal(GameSessionNumber.First, soon.Counters.Session);
            Assert.Equal(new[] { "session_start", "session_end" }, Names(Log(late).Outbox.Batches[0]));
            Assert.Equal((Start + 200).ToString(System.Globalization.CultureInfo.InvariantCulture), Field(Log(late).Outbox.Batches[0].Events[1], AnalyticsEvent.TimeMember));
            Assert.Equal(new[] { "session_start" }, Names(Log(late).Outbox.Batches[1]));
            Assert.Equal(At(200), Parsed(late.LastEnd).At);
        }

        [Fact]
        public void A_sessions_end_is_when_the_app_first_went_to_the_background()
        {
            PlayData data = Begun().Backgrounded(At(100)).Backgrounded(At(200));

            PlayData back = data.Foregrounded(At(100 + HalfAnHour));

            Assert.Equal(At(200), data.Counters.LastEventAt);
            Assert.Equal(At(100), Parsed(back.LastEnd).At);
            Assert.Equal((Start + 100).ToString(System.Globalization.CultureInfo.InvariantCulture), Field(Log(back).Outbox.Batches[0].Events[1], AnalyticsEvent.TimeMember));
        }

        [Fact]
        public void Play_moves_the_counts_on_and_goes_into_the_log()
        {
            ListedLevel level = ShippedCatalogue.Listed()[0];
            var session = new GameSession(level.Entry, new ManualClock(0), ended: _ => { });

            PlayData data = Begun().AttemptStarted(level.Entry, At(10)).Stalled(level.Entry, At(40)).AttemptEnded(session, EndedBy.Quit, At(70));

            Assert.Equal(new[] { "session_start", "level_start", "stall", "level_end", "pencil_marks", "insight_used" }, Names(Log(data).Outbox.Batches.Single()));
            Assert.Single(Log(data).Outbox.Batches.Single().Records);
            Assert.Equal(At(70), data.Counters.LastEventAt);
            Assert.Equal(1, Log(data).Attempts.StartedAt(level.Presentation.Level));
        }

        [Fact]
        public void Without_a_log_play_only_moves_the_counts_on()
        {
            ListedLevel level = ShippedCatalogue.Listed()[0];
            PlayData data = PlayData.Launched(Option.None<PlayCounters>(), Option.None<PlayDataConsent>(), At(0));

            PlayData after = data.AttemptStarted(level.Entry, At(10)).Stalled(level.Entry, At(40));

            Assert.False(after.Log.HasValue);
            Assert.Equal(At(40), after.Counters.LastEventAt);
            Assert.Same(after, after.WithOutbox(Outbox.Empty));
        }

        [Fact]
        public void Play_told_in_the_background_leaves_the_time_away_as_it_was()
        {
            PlayData data = Begun().Backgrounded(At(100)).Stalled(ShippedCatalogue.Listed()[0].Entry, At(900));

            Assert.Equal(At(100), Parsed(data.Counters.BackgroundSince));
            Assert.Equal(At(100), data.Counters.LastEventAt);
        }

        [Fact]
        public void An_attempt_in_play_when_a_new_session_starts_ends_in_the_new_sessions_batch()
        {
            ListedLevel level = ShippedCatalogue.Listed()[0];
            var session = new GameSession(level.Entry, new ManualClock(0), ended: _ => { });

            PlayData data = Begun().AttemptStarted(level.Entry, At(10)).Backgrounded(At(20)).Foregrounded(At(20 + HalfAnHour)).AttemptEnded(session, EndedBy.Quit, At(3_000));
            Outbox outbox = Log(data).Outbox;

            Assert.Equal(new[] { "session_start", "level_start", "session_end" }, Names(outbox.Batches[0]));
            Assert.Equal(new[] { "session_start", "level_end", "pencil_marks", "insight_used" }, Names(outbox.Batches[1]));
            Assert.Single(outbox.Batches[1].Records);
        }

        [Fact]
        public void No_log_begins_over_an_outbox_at_the_last_session_numbers()
        {
            Outbox last = Log(Begun()).InSession(new GameSessionNumber(PlayCountersText.MostSessions), Option.None<SessionEnd>(), At(50)).Outbox;
            PlayData launched = SendingLaunch(Option.None<PlayCounters>(), At(100));

            Assert.Same(launched, launched.Begun(Build, Tester, last, AttemptCounts.None, At(100)));
        }

        [Fact]
        public void An_answer_is_kept_and_only_the_choice_to_send_keeps_the_log()
        {
            PlayData data = Begun();

            PlayData notSending = data.Answered(new PlayDataConsent.NotSending(Sending.Notice, At(5)));
            PlayData withdrawn = data.Answered(new PlayDataConsent.Withdrawn(At(5)));
            PlayData sendingAgain = data.Answered(Sending);

            Assert.False(notSending.Log.HasValue);
            Assert.False(notSending.IsWithdrawn);
            Assert.False(withdrawn.Log.HasValue);
            Assert.True(withdrawn.IsWithdrawn);
            Assert.IsType<PlayDataConsent.Withdrawn>(Parsed(withdrawn.Consent));
            Assert.Same(Log(data), Log(sendingAgain));
            Assert.Same(data.Counters, withdrawn.Counters);
        }

        [Fact]
        public void A_withdrawal_is_final()
        {
            PlayData withdrawn = Begun().Answered(new PlayDataConsent.Withdrawn(At(5)));

            Assert.Same(withdrawn, withdrawn.Answered(Sending));
            Assert.False(withdrawn.AwaitsLog);
        }

        [Fact]
        public void Choosing_to_send_during_a_run_awaits_a_log()
        {
            PlayData data = PlayData.Launched(Option.None<PlayCounters>(), Option.None<PlayDataConsent>(), At(0));

            PlayData sending = data.Answered(Sending);

            Assert.False(data.AwaitsLog);
            Assert.True(sending.AwaitsLog);
            Assert.True(sending.Begun(Build, Tester, Outbox.Empty, AttemptCounts.None, At(1)).Log.HasValue);
        }

        [Fact]
        public void The_owners_play_is_logged_as_owner_a_testers_under_the_code_and_a_store_players_not_at_all()
        {
            TesterCode code = Parsed(TesterCode.Parse("K7Q2MU"));

            Assert.Equal("owner", Parsed(PlayData.TesterIdOf(new TestPlayer.Owner(TestForm.B))).Text);
            Assert.Equal("K7Q2MU", Parsed(PlayData.TesterIdOf(new TestPlayer.Tester(code))).Text);
            Assert.False(PlayData.TesterIdOf(new TestPlayer.StorePlayer()).HasValue);
            Assert.Equal(20, PlayData.WritesPerDay.Value);
        }

        [Fact]
        public void A_fail_is_taken_for_the_log_only_while_there_is_one()
        {
            var session = new GameSession(ShippedCatalogue.Listed()[0].Entry, new ManualClock(0), ended: _ => { });
            foreach (byte piece in new byte[] { 0, 5, 6, 8, 3 })
            {
                _ = session.Tap(new PieceId(piece));
            }

            PlayData unasked = PlayData.Launched(Option.None<PlayCounters>(), Option.None<PlayDataConsent>(), At(0));

            Assert.IsType<PuzzleCore.Rules.Outcome.Failed>(session.Outcome);
            Assert.False(unasked.FailToLog(session, EndedBy.SlotsFull).HasValue);
            Assert.True(Begun().FailToLog(session, EndedBy.SlotsFull).HasValue);
            Assert.False(Begun().FailToLog(session, EndedBy.Quit).HasValue);
        }

        /// <summary>The data of a launch with the counts given, by a player who chose to send.</summary>
        private static PlayData SendingLaunch(Option<PlayCounters> kept, UtcInstant at) =>
            PlayData.Launched(kept, Option.Some<PlayDataConsent>(Sending), at);

        /// <summary>A first launch's data with the log begun at once, at <see cref="PlayDataSamples.Start"/>.</summary>
        private static PlayData Begun() =>
            SendingLaunch(Option.None<PlayCounters>(), At(0)).Begun(Build, Tester, Outbox.Empty, AttemptCounts.None, At(0));

        private static PlayLog Log(PlayData data) => data.Log.TryGet(out PlayLog? log) ? log : throw new XunitException("No log.");
    }
}
