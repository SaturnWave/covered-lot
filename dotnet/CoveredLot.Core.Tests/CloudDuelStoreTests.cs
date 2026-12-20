using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Threading.Tasks;
using CoveredLot.Core.Online;
using CoveredLot.Core.Tests.Support;
using CoveredLotCloud;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using PuzzleCore;
using Unity.Services.CloudCode.Shared;
using Unity.Services.CloudSave.Model;
using Xunit;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The duels' store in Cloud Save (docs/duel-server.md section 1), as it calls the SDK for the players' duel items. A
    /// delete of a player's item that Cloud Save answers with 404 is done, since what it deletes is gone, so that
    /// DeleteMyData works for a player who never duelled and a second time; any other refusal still fails the call with the
    /// SDK's exception. A record and the row of the rating board it gives are written in one batch, under the record's lock,
    /// the row only when the change gives another one, and a rating of 0 in its place once the player leaves the board. Both
    /// searches of the board name the index's two keys in its order, and give back only the players on the board.
    /// </summary>
    public sealed class CloudDuelStoreTests
    {
        private const string Player = "player-1";

        private static readonly DateTimeOffset Noon = new(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);

        [Fact]
        public async Task A_delete_of_a_player_s_record_Cloud_Save_answers_with_404_is_done_since_the_record_is_gone()
        {
            var cloudSave = new RefusingCloudSave(HttpStatusCode.NotFound);

            await new CloudDuelStore(cloudSave.Client, cloudSave.Context).DeleteRecordAsync(Player);

            Assert.Equal(new[] { "DeletePrivateCustomItemsAsync test-duel-player-" + Player }, cloudSave.Calls);
        }

        [Theory]
        [InlineData(HttpStatusCode.Forbidden)]
        [InlineData(HttpStatusCode.Conflict)]
        [InlineData(HttpStatusCode.TooManyRequests)]
        [InlineData(HttpStatusCode.ServiceUnavailable)]
        public async Task A_delete_of_a_player_s_record_Cloud_Save_refuses_otherwise_fails_with_the_SDK_s_exception(HttpStatusCode status)
        {
            var cloudSave = new RefusingCloudSave(status);

            ApiException refused = await Assert.ThrowsAsync<ApiException>(
                () => new CloudDuelStore(cloudSave.Client, cloudSave.Context).DeleteRecordAsync(Player));

            Assert.Equal(status, refused.Response.StatusCode);
            Assert.Single(cloudSave.Calls);
        }

        [Fact]
        public async Task A_record_is_written_under_its_lock_in_one_batch_with_the_row_it_gives_when_that_changed()
        {
            DuelRecord unsettled = Rated(1830, 75.5, Noon.AddHours(-2));
            DuelRecord settled = Rated(1840, 74.5, Noon);
            DuelRecord blocking = settled.Blocking("player-2");
            DuelRecord laterUnsettled = Rated(1840, 76, Noon);

            Assert.Equal(
                new[] { "record under lock-1", "rating 1840", "last-duel " + Seconds(Noon), "name [3,21]" },
                await WrittenAsync(new Stored<DuelRecord>(unsettled, "lock-1"), settled));
            Assert.Equal(new[] { "record under lock-2" }, await WrittenAsync(new Stored<DuelRecord>(settled, "lock-2"), blocking));
            Assert.Equal(new[] { "record under lock-3", "rating 0" }, await WrittenAsync(new Stored<DuelRecord>(settled, "lock-3"), laterUnsettled));
            Assert.Equal(new[] { "record" }, await WrittenAsync(new Stored<DuelRecord>(DuelRecord.New, null), unsettled));
        }

        [Fact]
        public async Task The_searches_of_the_board_name_the_index_s_two_keys_in_its_order_and_give_back_its_players_alone()
        {
            QueryIndexResponseResultsInner[] found =
            {
                Found("test-duel-player-" + Player, ("name", new JArray(3, 21)), ("last-duel", Noon.ToUnixTimeSeconds()), ("rating", 1840)),
                Found("test-duel-player-off-the-board", ("rating", 0), ("last-duel", Noon.ToUnixTimeSeconds()), ("name", new JArray(1, 1))),
                Found("test-duel-0123456789abcdef0123456789abcdef", ("rating", 1700), ("last-duel", Noon.ToUnixTimeSeconds()), ("name", new JArray(1, 1))),
            };

            (string upTo, IReadOnlyList<RatedPlayer> below) = await SearchedAsync(found, store => store.RatedUpToAsync(1840, Noon.AddDays(-7), 6));
            (string above, _) = await SearchedAsync(found, store => store.RatedAboveAsync(1840, Noon.AddDays(-7), 5));

            string since = Seconds(Noon.AddDays(-7));
            Assert.Equal("rating LE 1840 descending, last-duel GE " + since + " descending; gives rating, last-duel, name; at most 6", upTo);
            Assert.Equal("rating GT 1840 ascending, last-duel GE " + since + " ascending; gives rating, last-duel, name; at most 5", above);
            Assert.Equal(new[] { new RatedPlayer(Player, new BoardRow(new LeagueName(3, 21), 1840, Noon)) }, below);
        }

        /// <summary>What the write of the changed record sends: each key in the batch, the record with its lock and the others with their values.</summary>
        private static async Task<IReadOnlyList<string>> WrittenAsync(Stored<DuelRecord> read, DuelRecord changed)
        {
            SetItemBatchBody? sent = null;
            var cloudSave = new AnsweringCloudSave((method, arguments) =>
            {
                Assert.Equal("SetPrivateCustomItemBatchAsync", method.Name);
                Assert.Contains("test-duel-player-" + Player, arguments);
                sent = arguments.OfType<SetItemBatchBody>().Single();
                return AnsweringCloudSave.Answered(
                    new SetItemBatchResponse(sent.Data.Select(item => new SetItemBatchResponseResultsInner(item.Key, "lock-of-" + item.Key)).ToList()));
            });

            Option<Stored<DuelRecord>> written = await new CloudDuelStore(cloudSave.Client, cloudSave.Context).TryWriteRecordAsync(Player, read, changed);

            Assert.Equal(Option.Some(new Stored<DuelRecord>(changed, "lock-of-record")), written);
            return (sent ?? throw new XunitException("The write sent no batch.")).Data
                .Select(item => item.Key == "record"
                    ? item.Key + (item.WriteLock is null ? string.Empty : " under " + item.WriteLock)
                    : item.Key + " " + JsonConvert.SerializeObject(item.Value) + (item.WriteLock is null ? string.Empty : " under " + item.WriteLock))
                .ToList();
        }

        /// <summary>What the search asks Cloud Save for, as text, and what it gives back for the results found.</summary>
        private static async Task<(string Asked, IReadOnlyList<RatedPlayer> Found)> SearchedAsync(
            IEnumerable<QueryIndexResponseResultsInner> found, Func<CloudDuelStore, Task<IReadOnlyList<RatedPlayer>>> search)
        {
            QueryIndexBody? asked = null;
            var cloudSave = new AnsweringCloudSave((method, arguments) =>
            {
                Assert.Equal("QueryPrivateCustomDataAsync", method.Name);
                asked = arguments.OfType<QueryIndexBody>().Single();
                return AnsweringCloudSave.Answered(new QueryIndexResponse(found.ToList()));
            });

            IReadOnlyList<RatedPlayer> players = await search(new CloudDuelStore(cloudSave.Client, cloudSave.Context));

            QueryIndexBody body = asked ?? throw new XunitException("The search asked for nothing.");
            string fields = string.Join(", ", body.Fields.Select(field =>
                field.Key + " " + field.Op + " " + JsonConvert.SerializeObject(field.Value) + (field.Asc ? " ascending" : " descending")));
            return (fields + "; gives " + string.Join(", ", body.ReturnKeys) + "; at most " + body.Limit.ToString(CultureInfo.InvariantCulture), players);
        }

        /// <summary>A custom item a search found, its keys with their values as the SDK gives them back.</summary>
        private static QueryIndexResponseResultsInner Found(string customId, params (string Key, JToken Value)[] keys) =>
            new(
                new QueryIndexResponseResultsInnerId(customId),
                keys.Select(key => new Item(key.Key, MemoryDuelCloud.GivenBack(key.Value), "lock", AnyMoment, AnyMoment)).ToList());

        /// <summary>When an item was made and changed, which the SDK asks for and the store does not read.</summary>
        private static ModifiedMetadata AnyMoment => new(Noon.UtcDateTime);

        /// <summary>A record of a player rated so with the deviation, whose rating last changed at the moment.</summary>
        private static DuelRecord Rated(int value, double deviation, DateTimeOffset changed) => DuelRecord.FromJson(MemoryDuelCloud.GivenBack(new JObject
        {
            ["v"] = 1,
            ["rating"] = new JObject { ["value"] = (double)value, ["deviation"] = deviation, ["volatility"] = 0.06 },
            ["changed"] = changed.ToUnixTimeSeconds(),
            ["name"] = new JArray(3, 21),
            ["waiting"] = new JArray(),
            ["results"] = new JArray(),
            ["blocked"] = new JArray(),
        }));

        private static string Seconds(DateTimeOffset moment) => moment.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture);
    }
}
