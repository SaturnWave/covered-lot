using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using CoveredLot.Core.Tests.Support;
using CoveredLotCloud;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The deletions that players have asked for (Q115, docs/online-data.md): an hourly run deletes the data of each player whose
    /// request has fallen due, the longest due first, and only then closes the request; one that is not due yet waits, since a
    /// token of the deleted account may still reach the module. A deletion that fails leaves its request open for the next
    /// run, and a run starts none once its 8 seconds are spent. The module and tools/cloud-delete-player.sh write the same
    /// request, under the player's id in the same item, with the same wait, and any other shape is refused.
    /// </summary>
    public sealed class RequestedDeletionsTests
    {
        private static readonly DateTimeOffset Noon = new(2026, 12, 24, 12, 0, 0, TimeSpan.Zero);

        private static readonly TimeSpan Minute = TimeSpan.FromMinutes(1);

        [Fact]
        public async Task A_run_deletes_each_player_whose_request_is_due_the_longest_due_first_and_closes_it_after()
        {
            var requests = new MemoryRequests(("early", Noon - Minute), ("waits", Noon + Minute), ("earliest", Noon - (2 * Minute)), ("just-due", Noon));

            await RunAsync(requests, new MovingTimeProvider(Noon));

            Assert.Equal(
                new[] { "read", "delete earliest", "close earliest", "delete early", "close early", "delete just-due", "close just-due" },
                requests.Steps);
            Assert.Equal(new[] { "waits" }, requests.Open);
        }

        [Fact]
        public async Task A_run_with_nothing_due_deletes_nobody()
        {
            var requests = new MemoryRequests(("waits", Noon + Minute));

            await RunAsync(requests, new MovingTimeProvider(Noon));

            Assert.Equal(new[] { "read" }, requests.Steps);
        }

        [Fact]
        public async Task A_deletion_that_fails_leaves_its_request_open_for_the_next_run()
        {
            var requests = new MemoryRequests(("one", Noon - Minute), ("two", Noon)) { FailsOn = "one" };

            InvalidOperationException failure = await Assert.ThrowsAsync<InvalidOperationException>(() => RunAsync(requests, new MovingTimeProvider(Noon)));
            string[] openAfterIt = requests.Open.ToArray();
            requests.FailsOn = string.Empty;
            await RunAsync(requests, new MovingTimeProvider(Noon));

            Assert.Equal(MemoryRequests.Failure, failure.Message);
            Assert.Equal(new[] { "one", "two" }, openAfterIt);
            Assert.Empty(requests.Open);
        }

        [Fact]
        public async Task A_run_starts_no_deletion_once_its_budget_is_spent_and_the_next_run_goes_on_with_what_is_left()
        {
            var clock = new MovingTimeProvider(Noon);
            var requests = new MemoryRequests(("one", Noon), ("two", Noon), ("three", Noon), ("four", Noon))
            {
                OnEachDeletion = () => clock.Advance(TimeSpan.FromSeconds(4)),
            };

            await RunAsync(requests, clock);
            string[] openAfterTheFirst = requests.Open.ToArray();
            await RunAsync(requests, clock);

            Assert.Equal(new[] { "three", "four" }, openAfterTheFirst);
            Assert.Empty(requests.Open);
        }

        [Fact]
        public void The_script_writes_a_request_as_the_module_does_in_the_same_items_and_with_the_same_wait()
        {
            string script = File.ReadAllText(RepositoryLayout.FullPath("tools/cloud-delete-player.sh"));
            const string ValueStart = "--value \"";
            int start = script.IndexOf(ValueStart, StringComparison.Ordinal) + ValueStart.Length;
            string value = script[start..script.IndexOf("}\"", start, StringComparison.Ordinal)] + "}";
            string written = value.Replace("\\\"", "\"", StringComparison.Ordinal).Replace("$due", "1798128000", StringComparison.Ordinal);

            var request = new DeletionRequest("player-1", DateTimeOffset.FromUnixTimeSeconds(1_798_128_000));
            Assert.Equal(written, request.ToJson().ToString(Formatting.None));
            Assert.Equal(request, DeletionRequest.FromJson("player-1", JToken.Parse(written)));
            Assert.Contains("\nreadonly REQUESTS_ITEMS=(" + DeletionRequest.Item + " " + DeletionRequest.OtherItem + ")\n", script, StringComparison.Ordinal);
            Assert.Contains("\nreadonly WAIT_SECONDS=" + SampleCopies.Number((int)DeletionRequest.Wait.TotalSeconds) + "\n", script, StringComparison.Ordinal);
        }

        [Theory]
        [InlineData("""{"v":1}""")]
        [InlineData("""{"v":2,"due":1798128000}""")]
        [InlineData("""{"v":1,"due":"1798128000"}""")]
        [InlineData("""{"v":1,"due":-1}""")]
        [InlineData("""{"v":1,"due":1798128000,"player":"player-1"}""")]
        [InlineData("1798128000")]
        public void A_request_of_any_other_shape_is_refused(string stored)
        {
            Assert.Throws<FormatException>(() => DeletionRequest.FromJson("player-1", JToken.Parse(stored)));
        }

        private static Task RunAsync(MemoryRequests requests, TimeProvider clock) =>
            new RequestedDeletions(requests, requests.DeletePlayerAsync, clock).RunAsync();

        /// <summary>The open requests in memory, and the players' deletion, which note what a run does in turn.</summary>
        private sealed class MemoryRequests : IDeletionRequests
        {
            public const string Failure = "The deletion of the test failed.";

            private readonly List<DeletionRequest> _open;

            public MemoryRequests(params (string Player, DateTimeOffset DueAt)[] open) =>
                _open = open.Select(request => new DeletionRequest(request.Player, request.DueAt)).ToList();

            public List<string> Steps { get; } = new();

            public IEnumerable<string> Open => _open.Select(request => request.Player);

            /// <summary>The player whose deletion fails; nobody's when empty.</summary>
            public string FailsOn { get; set; } = string.Empty;

            public Action OnEachDeletion { get; init; } = () => { };

            public Task AskAsync(DeletionRequest request) => throw new NotSupportedException("A run asks for no deletion.");

            public Task<IReadOnlyList<DeletionRequest>> OpenAsync()
            {
                Steps.Add("read");
                return Task.FromResult<IReadOnlyList<DeletionRequest>>(_open.ToList());
            }

            public Task DeletePlayerAsync(string player)
            {
                Steps.Add("delete " + player);
                OnEachDeletion();
                return player == FailsOn ? Task.FromException(new InvalidOperationException(Failure)) : Task.CompletedTask;
            }

            public Task CloseAsync(string player)
            {
                Steps.Add("close " + player);
                _ = _open.RemoveAll(request => request.Player == player);
                return Task.CompletedTask;
            }
        }
    }
}
