using System.Linq;
using CoveredLot.Core.Data;
using PuzzleCore;
using PuzzleCore.Json;
using SharedClient;
using SharedClient.Analytics;
using Xunit;
using static CoveredLot.Core.Tests.Support.PlayDataSamples;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// An exception that nothing caught, in the play data (Q113): its type, the build and a hash of where it came from, none of
    /// its words. Each is logged once a game session, and five at most.
    /// </summary>
    public sealed class PlayLogErrorTests
    {
        private const string Logged = "NullReferenceException: Object reference not set to an instance of an object";
        private const string Trace = "CoveredLot.Client.HomeView.Print ()\nCoveredLot.Client.GameRoot.Update ()";

        [Fact]
        public void An_error_logs_its_type_the_build_and_a_hash_of_its_trace()
        {
            OutboxBatch batch = NewestBatch(Begun().Erred(UncaughtError.Of(Logged, Trace), At(5)));

            Assert.Equal(new[] { "session_start", "game_error" }, Names(batch));
            Assert.Equal(
                "{\"build\":\"0.12.0\",\"client_time_s\":1796000005,\"error_type\":\"NullReferenceException\",\"event\":\"game_error\",\"stack_hash\":\""
                    + JsonWriter.Fingerprint(new JsonString(Trace)) + "\"}",
                JsonWriter.Canonical(batch.Events[1]));
        }

        [Theory]
        [InlineData(Logged, "NullReferenceException")]
        [InlineData("AndroidJavaException: java.lang.IllegalStateException: No window", "AndroidJavaException")]
        [InlineData("TimeoutException", "TimeoutException")]
        [InlineData("The words alone", "Unknown")]
        [InlineData("", "Unknown")]
        public void Its_type_is_the_name_that_its_line_in_the_log_begins_with(string logged, string type) =>
            Assert.Equal(type, UncaughtError.Of(logged, Trace).Type.Text);

        [Fact]
        public void The_words_of_an_exception_that_came_of_it_are_no_part_of_its_trace()
        {
            UncaughtError error = UncaughtError.Of(Logged, "First ()\nRethrow as InvalidOperationException: Level 12 is lost\nSecond ()");

            Assert.Equal("First ()\nSecond ()", error.StackTrace);
        }

        [Fact]
        public void The_same_error_is_logged_once_and_again_in_the_next_game_session()
        {
            UncaughtError error = UncaughtError.Of(Logged, Trace);
            PlayData once = Begun().Erred(error, At(5));

            PlayData again = once.Erred(error, At(6));
            PlayData others = again.Erred(UncaughtError.Of(Logged, "Elsewhere ()"), At(7)).Erred(UncaughtError.Of("TimeoutException", Trace), At(8));
            PlayData later = others.Backgrounded(At(10)).Foregrounded(At(3_610)).Erred(error, At(3_620));

            Assert.Same(NewestBatch(once), NewestBatch(again));
            Assert.Equal(new[] { "session_start", "game_error", "game_error", "game_error" }, Names(NewestBatch(others)));
            Assert.Equal(new[] { "session_start", "game_error" }, Names(NewestBatch(later)));
        }

        [Fact]
        public void A_game_session_logs_five_errors_at_most()
        {
            PlayData data = Enumerable.Range(1, 7).Aggregate(Begun(), (before, place) => before.Erred(UncaughtError.Of(Logged, "Place" + place + " ()"), At(place)));

            Assert.Equal(5, Names(NewestBatch(data)).Count(name => name == "game_error"));
        }

        [Fact]
        public void One_that_the_full_outbox_has_no_room_for_changes_nothing()
        {
            PlayData begun = Begun();
            Outbox outbox = begun.Log.TryGet(out PlayLog? log) ? log.Outbox : Outbox.Empty;
            PlayData full = begun.WithOutbox(outbox.WithRecord(new string('x', Outbox.MaxContentBytes - outbox.ContentBytes - 2)));

            PlayData after = full.Erred(UncaughtError.Of(Logged, Trace), At(5));

            Assert.Single(NewestBatch(full).Records);
            Assert.Same(NewestBatch(full), NewestBatch(after));
        }

        [Fact]
        public void An_error_moves_no_count_and_without_a_log_nothing_at_all()
        {
            PlayData begun = Begun();
            PlayData without = PlayData.Launched(Option.None<PlayCounters>(), Option.None<PlayDataConsent>(), At(0));
            UncaughtError error = UncaughtError.Of(Logged, Trace);

            Assert.Same(begun.Counters, begun.Erred(error, At(5)).Counters);
            Assert.Same(without, without.Erred(error, At(5)));
        }
    }
}
