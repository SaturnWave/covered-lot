using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using CoveredLot.Core.Online;
using CoveredLot.Core.Progress;
using CoveredLot.Core.Tests.Support;
using CoveredLotCloud;
using Newtonsoft.Json.Linq;
using PuzzleCore;
using Unity.Services.CloudCode.Shared;
using Unity.Services.CloudSave.Model;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The copies of players' progress in Cloud Save, as the store calls the SDK: the copy and the league record, which holds the
    /// name, in one read of the player's Protected items; the copy written under the lock it was read with, without one while there
    /// is none. A write that Cloud Save refuses for its lock was beaten by another call; any other refusal fails the call with the
    /// SDK's exception.
    /// </summary>
    public sealed class CloudProgressCopyStoreTests
    {
        private const string Player = "player-1";

        private static readonly DateTimeOffset Noon = new(2026, 12, 25, 12, 0, 0, TimeSpan.Zero);

        private static readonly ProgressCopy Copy = SampleCopies.Read(SampleCopies.Text(next: 2, stars: "32", unaided: "11"));

        [Fact]
        public async Task The_copy_and_the_name_come_back_from_one_read_of_the_player_s_two_items()
        {
            var asked = new List<string>();
            JObject record = LeagueRecord.None.Named(new LeagueName(3, 21)).ToJson();
            var cloudSave = new AnsweringCloudSave((method, arguments) =>
            {
                asked.Add(AnsweringCloudSave.Described(method, arguments) + ": " + string.Join(", ", arguments.OfType<List<string>>().Single()));
                return Answer(Kept(StoredCopy.Key, StoredCopy.ToJson(Copy), "lock-7"), Kept(LeagueRecord.Key, record, "lock-3"));
            });

            CopiedPlayer player = await new CloudProgressCopyStore(cloudSave.Client, cloudSave.Context).PlayerAsync(Player);

            Assert.Equal(new[] { "GetProtectedItemsAsync " + Player + ": test-progress, test-league" }, asked);
            Assert.Equal(ProgressCopyJson.Write(Copy), ProgressCopyJson.Write(player.Copy.Value.Or(SampleCopies.Read(SampleCopies.Text()))));
            Assert.Equal(("lock-7", Option.Some(Badges.Of(3, 21))), (player.Copy.WriteLock, player.Badge));
        }

        [Fact]
        public async Task A_player_with_neither_item_has_no_copy_no_lock_and_no_name()
        {
            var cloudSave = new AnsweringCloudSave((_, _) => Answer());

            CopiedPlayer player = await new CloudProgressCopyStore(cloudSave.Client, cloudSave.Context).PlayerAsync(Player);

            Assert.Equal((false, null, false), (player.Copy.Value.HasValue, player.Copy.WriteLock, player.Badge.HasValue));
        }

        [Fact]
        public async Task A_copy_is_written_under_the_lock_it_was_read_with_and_a_first_one_without()
        {
            var bodies = new List<SetItemBody>();
            var cloudSave = new AnsweringCloudSave((method, arguments) =>
            {
                Assert.Equal("SetProtectedItemAsync " + Player, AnsweringCloudSave.Described(method, arguments));
                bodies.Add(arguments.OfType<SetItemBody>().Single());
                return AnsweringCloudSave.Done(method);
            });
            var store = new CloudProgressCopyStore(cloudSave.Client, cloudSave.Context);

            Assert.True(await store.TryWriteAsync(Player, new Stored<Option<ProgressCopy>>(Option.None<ProgressCopy>(), null), Copy));
            Assert.True(await store.TryWriteAsync(Player, new Stored<Option<ProgressCopy>>(Option.Some(Copy), "lock-7"), Copy));

            Assert.Equal(new[] { StoredCopy.Key, StoredCopy.Key }, bodies.Select(body => body.Key));
            Assert.Equal(new[] { null, "lock-7" }, bodies.Select(body => body.WriteLock));
            Assert.All(bodies, body => Assert.Equal(ProgressCopyJson.Write(Copy), ProgressCopyJson.Write(StoredCopy.FromJson(JToken.FromObject(body.Value)))));
        }

        [Fact]
        public async Task A_write_that_Cloud_Save_refuses_for_its_lock_was_beaten_by_another_call()
        {
            var cloudSave = new RefusingCloudSave(HttpStatusCode.Conflict);

            Assert.False(await new CloudProgressCopyStore(cloudSave.Client, cloudSave.Context)
                .TryWriteAsync(Player, new Stored<Option<ProgressCopy>>(Option.Some(Copy), "lock-7"), Copy));

            Assert.Equal(new[] { "SetProtectedItemAsync " + Player }, cloudSave.Calls);
        }

        [Theory]
        [InlineData(HttpStatusCode.Forbidden)]
        [InlineData(HttpStatusCode.TooManyRequests)]
        [InlineData(HttpStatusCode.InternalServerError)]
        public async Task Any_other_refusal_fails_the_call(HttpStatusCode status)
        {
            var cloudSave = new RefusingCloudSave(status);
            var store = new CloudProgressCopyStore(cloudSave.Client, cloudSave.Context);

            Assert.Equal(status, (await Assert.ThrowsAsync<ApiException>(() => store.PlayerAsync(Player))).Response.StatusCode);
            Assert.Equal(status, (await Assert.ThrowsAsync<ApiException>(
                () => store.TryWriteAsync(Player, new Stored<Option<ProgressCopy>>(Option.Some(Copy), "lock-7"), Copy))).Response.StatusCode);
        }

        private static object Answer(params Item[] items) =>
            AnsweringCloudSave.Answered(new GetItemsResponse(items.ToList(), new GetItemsResponseLinks(string.Empty)));

        private static Item Kept(string key, JToken value, string writeLock) =>
            new(key, MemoryDuelCloud.GivenBack(value), writeLock, new ModifiedMetadata(Noon.UtcDateTime), new ModifiedMetadata(Noon.UtcDateTime));
    }
}
