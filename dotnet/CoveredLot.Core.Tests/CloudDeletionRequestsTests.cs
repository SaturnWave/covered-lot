using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using CoveredLot.Core.Tests.Support;
using CoveredLotCloud;
using Newtonsoft.Json.Linq;
using Unity.Services.CloudCode.Shared;
using Unity.Services.CloudSave.Model;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The open deletion requests in Cloud Save (docs/online-data.md), as the store calls the SDK: a key each, the player's id,
    /// in the Private custom item test-deletions, written over the player's earlier one and read a page at a time. Each request
    /// is left with the players' module too, in live-deletions, which only that one reads and closes. An item no request was
    /// ever written to holds none, and the close of a request that is gone is done; any other refusal fails the call with the
    /// SDK's exception.
    /// </summary>
    public sealed class CloudDeletionRequestsTests
    {
        private const string Player = "player-1";

        private static readonly DateTimeOffset Due = new(2026, 12, 24, 12, 0, 0, TimeSpan.Zero);

        [Fact]
        public async Task A_request_is_left_with_both_modules_under_the_player_s_id_whatever_is_there()
        {
            var written = new List<SetItemBody>();
            var calls = new List<string>();
            var cloudSave = new AnsweringCloudSave((method, arguments) =>
            {
                calls.Add(AnsweringCloudSave.Described(method, arguments));
                written.AddRange(arguments.OfType<SetItemBody>());
                return AnsweringCloudSave.Answered(new SetItemResponse("lock"));
            });

            await new CloudDeletionRequests(cloudSave.Client, cloudSave.Context).AskAsync(new DeletionRequest(Player, Due));

            Assert.Equal(new[] { "SetPrivateCustomItemAsync test-deletions", "SetPrivateCustomItemAsync live-deletions" }, calls);
            Assert.All(written, body =>
            {
                Assert.Equal((Player, null), (body.Key, body.WriteLock));
                Assert.Equal(new DeletionRequest(Player, Due), DeletionRequest.FromJson(body.Key, JToken.FromObject(body.Value)));
            });
        }

        [Fact]
        public async Task The_open_requests_are_read_with_the_players_ids_as_their_keys()
        {
            var calls = new List<string>();
            var cloudSave = new AnsweringCloudSave((method, arguments) =>
            {
                calls.Add(AnsweringCloudSave.Described(method, arguments));
                return AnsweringCloudSave.Answered(new GetItemsResponse(
                    new[] { Player, "player-2" }.Select(StoredRequest).ToList(), new GetItemsResponseLinks(string.Empty)));
            });

            IReadOnlyList<DeletionRequest> open = await new CloudDeletionRequests(cloudSave.Client, cloudSave.Context).OpenAsync();

            Assert.Equal(new[] { new DeletionRequest(Player, Due), new DeletionRequest("player-2", Due) }, open);
            Assert.Equal(new[] { "GetPrivateCustomItemsAsync test-deletions" }, calls);
        }

        [Fact]
        public async Task An_item_that_is_not_there_holds_no_request_and_a_request_that_is_gone_is_closed()
        {
            var cloudSave = new RefusingCloudSave(HttpStatusCode.NotFound);
            var requests = new CloudDeletionRequests(cloudSave.Client, cloudSave.Context);

            Assert.Empty(await requests.OpenAsync());
            await requests.CloseAsync(Player);

            Assert.Equal(new[] { "GetPrivateCustomItemsAsync test-deletions", "DeletePrivateCustomItemAsync test-deletions " + Player }, cloudSave.Calls);
        }

        [Theory]
        [InlineData(HttpStatusCode.Forbidden)]
        [InlineData(HttpStatusCode.TooManyRequests)]
        [InlineData(HttpStatusCode.InternalServerError)]
        public async Task Any_other_refusal_fails_the_call(HttpStatusCode status)
        {
            var cloudSave = new RefusingCloudSave(status);
            var requests = new CloudDeletionRequests(cloudSave.Client, cloudSave.Context);

            Assert.Equal(status, (await Assert.ThrowsAsync<ApiException>(() => requests.AskAsync(new DeletionRequest(Player, Due)))).Response.StatusCode);
            Assert.Equal(status, (await Assert.ThrowsAsync<ApiException>(requests.OpenAsync)).Response.StatusCode);
            Assert.Equal(status, (await Assert.ThrowsAsync<ApiException>(() => requests.CloseAsync(Player))).Response.StatusCode);
        }

        private static Item StoredRequest(string player) => new(
            player,
            MemoryDuelCloud.GivenBack(new DeletionRequest(player, Due).ToJson()),
            "lock",
            new ModifiedMetadata(Due.UtcDateTime),
            new ModifiedMetadata(Due.UtcDateTime));
    }
}
