using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Threading.Tasks;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Online;
using CoveredLot.Core.Session;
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
    /// The duels' store in Cloud Save (docs/duel-server.md section 1), as it calls the SDK. A delete, of a player's item, a
    /// duel's, a friend's code or a seat's record, that Cloud Save answers with 404 is done, since what it deletes is gone, so
    /// that DeleteMyData works for a player who never duelled and a second time, and the cleanup when it runs twice; any
    /// other refusal still fails the call with the SDK's exception. A duel is written in one batch with the two keys its
    /// searches read and the record sent with it, its state under its lock. A player's record and the row of the rating board it
    /// gives are written in one batch, under the record's lock, the row only when the change gives another one, and a rating of
    /// 0 in its place once the player leaves the board. A search for duels names its index's one key and gives back each duel's
    /// state with its lock; both searches of the board name their index's two keys in its order, and give back only the players
    /// on the board.
    /// </summary>
    public sealed class CloudDuelStoreTests
    {
        private const string Player = "player-1";
        private const string DuelHex = "0123456789abcdef0123456789abcdef";
        private const string CodeText = "7KQ4MXT9";

        private static readonly DateTimeOffset Noon = new(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);

        private static readonly DuelId Duel = Some(DuelId.Parse(DuelHex));

        private static readonly FriendCode Code = Some(FriendCode.Parse(CodeText));

        /// <summary>A rated duel its first player opened at noon.</summary>
        private static readonly DuelState Opened = DuelState.OpenedRated(new DuelSide(Player, Badges.Of(3, 21), DuelRatings.Start), Noon);

        /// <summary>What the store deletes, each with one call.</summary>
        public enum Deletion
        {
            PlayerRecord,
            Duel,
            FriendCode,
            SentRecord,
        }

        [Theory]
        [InlineData(Deletion.PlayerRecord, "DeletePrivateCustomItemsAsync test-duel-player-" + Player)]
        [InlineData(Deletion.Duel, "DeletePrivateCustomItemsAsync test-duel-" + DuelHex)]
        [InlineData(Deletion.FriendCode, "DeletePrivateCustomItemsAsync test-duel-code-" + CodeText)]
        [InlineData(Deletion.SentRecord, "DeletePrivateCustomItemAsync test-duel-" + DuelHex + " record-second")]
        public async Task A_delete_Cloud_Save_answers_with_404_is_done_since_what_it_deletes_is_gone(Deletion what, string call)
        {
            var cloudSave = new RefusingCloudSave(HttpStatusCode.NotFound);

            await DeleteAsync(new CloudDuelStore(cloudSave.Client, cloudSave.Context), what);

            Assert.Equal(new[] { call }, cloudSave.Calls);
        }

        [Theory]
        [InlineData(HttpStatusCode.Forbidden)]
        [InlineData(HttpStatusCode.Conflict)]
        [InlineData(HttpStatusCode.TooManyRequests)]
        [InlineData(HttpStatusCode.ServiceUnavailable)]
        public async Task A_delete_Cloud_Save_refuses_otherwise_fails_with_the_SDK_s_exception(HttpStatusCode status)
        {
            foreach (Deletion what in Enum.GetValues<Deletion>())
            {
                var cloudSave = new RefusingCloudSave(status);

                ApiException refused = await Assert.ThrowsAsync<ApiException>(
                    () => DeleteAsync(new CloudDuelStore(cloudSave.Client, cloudSave.Context), what));

                Assert.Equal(status, refused.Response.StatusCode);
                Assert.Single(cloudSave.Calls);
            }
        }

        [Fact]
        public async Task A_duel_is_written_in_one_batch_with_its_searched_keys_and_the_record_sent_its_state_under_its_lock()
        {
            DateTimeOffset one = Noon.AddHours(1);
            DuelState waiting = Some(Opened.SentBy(DuelSeat.First, new DailyResult(
                DailyEnd.Won, new Peak(new CapacityCount(4)), new PeakPar(new CapacityCount(4))), one));
            DuelState withdrawn = waiting.WithdrawnAt(Noon.AddHours(2));

            IReadOnlyList<string> opened = await BatchAsync("test-duel-" + DuelHex, async store =>
                Assert.Equal("lock-of-duel", (await store.CreateDuelAsync(Duel, Opened, PoolBoards.Board(1))).WriteLock));
            IReadOnlyList<string> sent = await BatchAsync("test-duel-" + DuelHex, async store => Assert.Equal(
                Option.Some(new Stored<DuelState>(waiting, "lock-of-duel")),
                await store.TryWriteDuelAsync(Duel, new Stored<DuelState>(Opened, "lock-1"), waiting, Option.Some(new SentRecord(DuelSeat.First, "the record")))));
            IReadOnlyList<string> left = await BatchAsync("test-duel-" + DuelHex, store =>
                store.TryWriteDuelAsync(Duel, new Stored<DuelState>(waiting, "lock-2"), withdrawn, Option.None<SentRecord>()));

            Assert.Equal(new[] { "duel", "board", "waiting 0", "due " + Seconds(Noon.AddDays(1)) }, opened);
            Assert.Equal(
                new[] { "duel under lock-1", "waiting " + Seconds(one), "due " + Seconds(one.AddDays(7)), "record-first \"the record\"" }, sent);
            Assert.Equal(new[] { "duel under lock-2", "waiting 0", "due " + Seconds(Noon.AddHours(2).AddDays(30)) }, left);
        }

        [Fact]
        public async Task A_search_for_duels_names_its_index_s_one_key_and_gives_back_each_duel_s_state_with_its_lock()
        {
            QueryIndexResponseResultsInner[] found =
            {
                Found("test-duel-" + DuelHex, ("duel", Opened.ToJson())),
                Found("test-duel-code-" + CodeText, ("duel", new FriendCodeDuel(Duel).ToJson())),
            };

            (string due, IReadOnlyList<FoundDuel> duels) = await SearchedAsync(found, store => store.DueAsync(Noon));
            (string waiting, _) = await SearchedAsync(found, store => store.WaitingSinceAsync(Noon.AddDays(-7)));

            Assert.Equal("due LE " + Seconds(Noon) + " ascending; gives duel; at most 100", due);
            Assert.Equal("waiting GE " + Seconds(Noon.AddDays(-7)) + " ascending; gives duel; at most 100", waiting);
            FoundDuel one = Assert.Single(duels);
            Assert.Equal((Duel, "lock", DuelStage.FirstPlaying), (one.Duel, one.State.WriteLock, one.State.Value.Progress.Stage));
        }

        [Fact]
        public async Task A_record_is_written_under_its_lock_in_one_batch_with_the_row_it_gives_when_that_changed()
        {
            DuelRecord unsettled = Rated(1830, 75.5, Noon.AddHours(-2));
            DuelRecord settled = Rated(1840, 74.5, Noon);
            DuelRecord blocking = settled.Blocking("player-2");
            DuelRecord laterUnsettled = Rated(1840, 76, Noon);
            DuelRecord signed = settled.Showing(Badges.Of(3, 21, PlayerSign.Hat));

            Assert.Equal(
                new[] { "record under lock-1", "rating 1840", "last-duel " + Seconds(Noon), "name [3,21]", "sign \"none\"" },
                await WrittenAsync(new Stored<DuelRecord>(unsettled, "lock-1"), settled));
            Assert.Equal(
                new[] { "record under lock-4", "rating 1840", "last-duel " + Seconds(Noon), "name [3,21]", "sign \"hat\"" },
                await WrittenAsync(new Stored<DuelRecord>(settled, "lock-4"), signed));
            Assert.Equal(new[] { "record under lock-2" }, await WrittenAsync(new Stored<DuelRecord>(settled, "lock-2"), blocking));
            Assert.Equal(new[] { "record under lock-3", "rating 0" }, await WrittenAsync(new Stored<DuelRecord>(settled, "lock-3"), laterUnsettled));
            Assert.Equal(new[] { "record" }, await WrittenAsync(new Stored<DuelRecord>(DuelRecord.New, null), unsettled));
        }

        [Fact]
        public async Task The_searches_of_the_board_name_the_index_s_two_keys_in_its_order_and_give_back_its_players_alone()
        {
            QueryIndexResponseResultsInner[] found =
            {
                Found("test-duel-player-" + Player, ("sign", "hat"), ("name", new JArray(3, 21)), ("last-duel", Noon.ToUnixTimeSeconds()), ("rating", 1840)),
                Found("test-duel-player-player-from-before-signs", ("rating", 1790), ("last-duel", Noon.ToUnixTimeSeconds()), ("name", new JArray(4, 5))),
                Found("test-duel-player-off-the-board", ("rating", 0), ("last-duel", Noon.ToUnixTimeSeconds()), ("name", new JArray(1, 1))),
                Found("test-duel-0123456789abcdef0123456789abcdef", ("rating", 1700), ("last-duel", Noon.ToUnixTimeSeconds()), ("name", new JArray(1, 1))),
            };

            (string upTo, IReadOnlyList<RatedPlayer> below) = await SearchedAsync(found, store => store.RatedUpToAsync(1840, Noon.AddDays(-7), 6));
            (string above, _) = await SearchedAsync(found, store => store.RatedAboveAsync(1840, Noon.AddDays(-7), 5));

            string since = Seconds(Noon.AddDays(-7));
            Assert.Equal("rating LE 1840 descending, last-duel GE " + since + " descending; gives rating, last-duel, name, sign; at most 6", upTo);
            Assert.Equal("rating GT 1840 ascending, last-duel GE " + since + " ascending; gives rating, last-duel, name, sign; at most 5", above);
            Assert.Equal(
                new[]
                {
                    new RatedPlayer(Player, new BoardRow(Badges.Of(3, 21, PlayerSign.Hat), 1840, Noon)),
                    new RatedPlayer("player-from-before-signs", new BoardRow(Badges.Of(4, 5), 1790, Noon)),
                },
                below);
        }

        private static Task DeleteAsync(CloudDuelStore store, Deletion what) => what switch
        {
            Deletion.PlayerRecord => store.DeleteRecordAsync(Player),
            Deletion.Duel => store.DeleteDuelAsync(Duel),
            Deletion.FriendCode => store.DeleteCodeAsync(Code),
            Deletion.SentRecord => store.DeleteSentRecordAsync(Duel, DuelSeat.Second),
            _ => throw new ArgumentOutOfRangeException(nameof(what), what, "Not a deletion of the store's."),
        };

        /// <summary>What the write of the changed record sends to the player's item (<see cref="BatchAsync"/>).</summary>
        private static Task<IReadOnlyList<string>> WrittenAsync(Stored<DuelRecord> read, DuelRecord changed) =>
            BatchAsync("test-duel-player-" + Player, async store => Assert.Equal(
                Option.Some(new Stored<DuelRecord>(changed, "lock-of-record")), await store.TryWriteRecordAsync(Player, read, changed)));

        /// <summary>
        /// The one batch the write sends to the custom item, each key with its value, but for the state, the board and the
        /// record, and with its lock when it carries one; each key gets the lock "lock-of-{key}".
        /// </summary>
        private static async Task<IReadOnlyList<string>> BatchAsync(string customId, Func<CloudDuelStore, Task> write)
        {
            SetItemBatchBody? sent = null;
            var cloudSave = new AnsweringCloudSave((method, arguments) =>
            {
                Assert.Equal("SetPrivateCustomItemBatchAsync", method.Name);
                Assert.Contains(customId, arguments);
                Assert.Null(sent);
                sent = arguments.OfType<SetItemBatchBody>().Single();
                return AnsweringCloudSave.Answered(
                    new SetItemBatchResponse(sent.Data.Select(item => new SetItemBatchResponseResultsInner(item.Key, "lock-of-" + item.Key)).ToList()));
            });

            await write(new CloudDuelStore(cloudSave.Client, cloudSave.Context));

            return (sent ?? throw new XunitException("The write sent no batch.")).Data
                .Select(item => item.Key
                    + (item.Key is "duel" or "board" or "record" ? string.Empty : " " + JsonConvert.SerializeObject(item.Value))
                    + (item.WriteLock is null ? string.Empty : " under " + item.WriteLock))
                .ToList();
        }

        /// <summary>What the search asks Cloud Save for, as text, and what it gives back for the results found.</summary>
        private static async Task<(string Asked, IReadOnlyList<T> Found)> SearchedAsync<T>(
            IEnumerable<QueryIndexResponseResultsInner> found, Func<CloudDuelStore, Task<IReadOnlyList<T>>> search)
        {
            QueryIndexBody? asked = null;
            var cloudSave = new AnsweringCloudSave((method, arguments) =>
            {
                Assert.Equal("QueryPrivateCustomDataAsync", method.Name);
                asked = arguments.OfType<QueryIndexBody>().Single();
                return AnsweringCloudSave.Answered(new QueryIndexResponse(found.ToList()));
            });

            IReadOnlyList<T> given = await search(new CloudDuelStore(cloudSave.Client, cloudSave.Context));

            QueryIndexBody body = asked ?? throw new XunitException("The search asked for nothing.");
            string fields = string.Join(", ", body.Fields.Select(field =>
                field.Key + " " + field.Op + " " + JsonConvert.SerializeObject(field.Value) + (field.Asc ? " ascending" : " descending")));
            return (fields + "; gives " + string.Join(", ", body.ReturnKeys) + "; at most " + body.Limit.ToString(CultureInfo.InvariantCulture), given);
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

        private static T Some<T>(Option<T> option) => option.TryGet(out T? value) ? value : throw new XunitException("There is no value.");
    }
}
