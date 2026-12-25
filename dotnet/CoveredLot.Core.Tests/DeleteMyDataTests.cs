extern alias live;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using CoveredLot.Core.Online;
using CoveredLot.Core.Tests.Support;
using CoveredLotCloud;
using Newtonsoft.Json.Linq;
using PuzzleCore;
using Unity.Services.CloudCode.Apis;
using Unity.Services.CloudCode.Core;
using Unity.Services.CloudSave.Model;
using Xunit;
using Xunit.Sdk;
using PlayersModule = live::CoveredLotCloud.CoveredLotCloudModule;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The endpoints DeleteMyData and DeletePlayers as a whole (Q115), over the SDK's stand-in: the player's entry leaves
    /// their league group, they leave their duels, and their duel record goes, before their own Cloud Save data goes in each
    /// access class. That data holds the league record, which names the groups, so it goes last: a call that failed on the way
    /// finds them again. What each part does is tested with the part; this holds the endpoints to running all of them, in this
    /// order: DeleteMyData for the player of the call, with requests at the end, one to each of the game's modules, that it be
    /// done once more in two hours, and DeletePlayers, which refuses a player's call, for the player of a request that has
    /// fallen due, between the read of the requests and the close of theirs. Each module deletes what it keeps itself, and
    /// leaves what the other keeps of the same player, whose league record the other needs (docs/live-server.md).
    /// </summary>
    public sealed class DeleteMyDataTests
    {
        /// <summary>How the names of all that the tests' module stores begin, and those of the players' module.</summary>
        private const string OfTests = "test-";
        private const string OfPlayers = "live-";

        private const string Player = "player-1";
        private const string DuelHex = "0123456789abcdef0123456789abcdef";

        private static readonly DateTimeOffset Noon = new(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);

        private static readonly DuelId Duel = DuelId.Parse(DuelHex).TryGet(out DuelId? duel) ? duel : throw new XunitException("Not a duel's id.");

        private static readonly LeagueName Name = new(3, 21);

        [Theory]
        [InlineData(OfTests, OfPlayers)]
        [InlineData(OfPlayers, OfTests)]
        public async Task The_player_s_league_entry_their_duels_and_their_duel_record_go_before_their_own_data_and_requests_stay(string own, string other)
        {
            Assert.Equal(
                TheDeletionBy(own).Append("SetPrivateCustomItemAsync " + own + "deletions").Append("SetPrivateCustomItemAsync " + other + "deletions"),
                await CallsOfAsync(own, client => DeleteMyDataAsync(own, client, new CallContext(Player))));
        }

        /// <summary>Another phone of theirs may be at play, and its token reaches the module for up to an hour after the account's deletion.</summary>
        [Fact]
        public async Task What_another_phone_may_write_yet_is_deleted_two_hours_later()
        {
            var written = new List<SetItemBody>();
            var cloudSave = new AnsweringCloudSave((method, arguments) =>
            {
                written.AddRange(arguments.OfType<SetItemBody>());
                return AnswerOf(OfTests, method, arguments);
            });
            DateTimeOffset before = DateTimeOffset.FromUnixTimeSeconds(DateTimeOffset.UtcNow.ToUnixTimeSeconds());

            await new CoveredLotCloudModule(cloudSave.Client).DeleteMyData(new CallContext(Player));

            Assert.Equal(2, written.Count);
            Assert.All(written, body =>
            {
                DeletionRequest request = DeletionRequest.FromJson(body.Key, JToken.FromObject(body.Value));
                Assert.Equal(Player, request.Player);
                Assert.InRange(request.DueAt, before.AddHours(2), DateTimeOffset.UtcNow.AddHours(2));
            });
        }

        [Theory]
        [InlineData(OfTests)]
        [InlineData(OfPlayers)]
        public async Task The_schedule_s_call_deletes_the_player_of_a_due_request_in_the_same_way_and_then_closes_the_request(string own)
        {
            Assert.Equal(
                TheDeletionBy(own).Prepend("GetPrivateCustomItemsAsync " + own + "deletions").Append("DeletePrivateCustomItemAsync " + own + "deletions " + Player),
                await CallsOfAsync(own, client => DeletePlayersAsync(own, client, new CallContext(playerId: string.Empty))));
        }

        [Theory]
        [InlineData(OfTests)]
        [InlineData(OfPlayers)]
        public async Task A_player_s_own_call_to_the_schedule_s_function_reaches_nothing(string own)
        {
            _ = await Assert.ThrowsAsync<InvalidOperationException>(
                () => CallsOfAsync(own, client => DeletePlayersAsync(own, client, new CallContext(Player))));
        }

        /// <summary>
        /// The calls by which the module whose names begin so deletes the player of the tests, in order. Of their own Protected
        /// items, one of which nobody knows, those of the other module stay.
        /// </summary>
        private static IEnumerable<string> TheDeletionBy(string own) => new[]
        {
            "GetProtectedItemsAsync " + Player,
            "DeletePrivateCustomItemAsync " + own + "league-week-2026-12-14-g0003 " + Player,
            "GetPrivateCustomItemsAsync " + own + "duel-player-" + Player,
            "GetPrivateCustomItemsAsync " + own + "duel-" + DuelHex,
            "SetPrivateCustomItemBatchAsync " + own + "duel-" + DuelHex,
            "DeletePrivateCustomItemsAsync " + own + "duel-" + DuelHex,
            "DeletePrivateCustomItemsAsync " + own + "duel-player-" + Player,
            "DeleteItemsAsync " + Player,
            "GetProtectedItemsAsync " + Player,
            "DeleteProtectedItemAsync " + Player + " " + own + "league",
            "DeleteProtectedItemAsync " + Player + " unknown",
            "DeleteProtectedItemAsync " + Player + " " + own + "daily",
            "DeletePrivateItemsAsync " + Player,
            "DeletePublicItemsAsync " + Player,
        };

        private static Task DeleteMyDataAsync(string own, IGameApiClient client, IExecutionContext context) => own == OfPlayers
            ? new PlayersModule(client).DeleteMyData(context)
            : new CoveredLotCloudModule(client).DeleteMyData(context);

        private static Task DeletePlayersAsync(string own, IGameApiClient client, IExecutionContext context) => own == OfPlayers
            ? new PlayersModule(client).DeletePlayers(context)
            : new CoveredLotCloudModule(client).DeletePlayers(context);

        /// <summary>The calls that the endpoint made to the Cloud Save of the module whose names begin so, in order.</summary>
        private static async Task<IReadOnlyList<string>> CallsOfAsync(string own, Func<IGameApiClient, Task> endpoint)
        {
            var calls = new List<string>();
            var cloudSave = new AnsweringCloudSave((method, arguments) =>
            {
                calls.Add(AnsweringCloudSave.Described(method, arguments));
                return AnswerOf(own, method, arguments);
            });

            await endpoint(cloudSave.Client);
            return calls;
        }

        /// <summary>
        /// Cloud Save, as the module whose names begin so sees it, with the player in one league group and with one duel, which
        /// they opened and nobody took, and with a request that their data be deleted, which fell due long ago. Asked for all of
        /// the player's Protected items, it has the other module's among them.
        /// </summary>
        private static object AnswerOf(string own, MethodInfo method, object?[] arguments)
        {
            switch (method.Name)
            {
                case "GetProtectedItemsAsync" when arguments.OfType<List<string>>().Any():
                    var group = new LeagueGroup(LeaguePeriod.Of(LeagueKind.Weekly, DailyDayTests.Day("2026-12-14")), 3);
                    return ItemsOf((own + "league", LeagueRecord.None.Joining(group, Name).ToJson()));
                case "GetProtectedItemsAsync":
                    string other = own == OfPlayers ? OfTests : OfPlayers;
                    return ItemsOf(new[] { own + "league", other + "league", "unknown", own + "daily", other + "daily" }.Select(key => (key, new JObject())).ToArray());
                case "GetPrivateCustomItemsAsync" when arguments.Contains(own + "deletions"):
                    return ItemsOf((Player, new DeletionRequest(Player, Noon.AddYears(-1)).ToJson()));
                case "GetPrivateCustomItemsAsync" when arguments.Contains(own + "duel-player-" + Player):
                    return ItemsOf(("record", DuelRecord.New.Opening(new OpenAttempt(Duel, DuelSeat.First)).ToJson()));
                case "GetPrivateCustomItemsAsync":
                    DuelState opened = DuelState.OpenedRated(new DuelSide(Player, PlayerBadge.Plain(Name), DuelRatings.Start), Noon);
                    return ItemsOf(("duel", opened.ToJson()), ("board", PoolBoards.Board(1).ToJson()));
                case "SetPrivateCustomItemBatchAsync":
                    List<SetItemBody> written = arguments.OfType<SetItemBatchBody>().Single().Data;
                    return AnsweringCloudSave.Answered(
                        new SetItemBatchResponse(written.Select(item => new SetItemBatchResponseResultsInner(item.Key, "lock-of-" + item.Key)).ToList()));
                case "SetPrivateCustomItemAsync" when arguments.Contains(DeletionRequest.Item) || arguments.Contains(DeletionRequest.OtherItem):
                    return AnsweringCloudSave.Answered(new SetItemResponse("lock"));
                default:
                    return method.Name.StartsWith("Delete", StringComparison.Ordinal) ? AnsweringCloudSave.Done(method) : throw AnsweringCloudSave.Unexpected(method);
            }
        }

        /// <summary>The answer of a read that found the values under the keys, each as the SDK gives it back.</summary>
        private static object ItemsOf(params (string Key, JObject Value)[] found) =>
            AnsweringCloudSave.Answered(new GetItemsResponse(
                found.Select(item => new Item(item.Key, MemoryDuelCloud.GivenBack(item.Value), "lock", AnyMoment, AnyMoment)).ToList(),
                new GetItemsResponseLinks(string.Empty)));

        /// <summary>When an item was made and changed, which the SDK asks for and the stores do not read.</summary>
        private static ModifiedMetadata AnyMoment => new(Noon.UtcDateTime);
    }
}
