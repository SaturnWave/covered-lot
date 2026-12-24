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
using Unity.Services.CloudSave.Model;
using Xunit;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The endpoints DeleteMyData and DeletePlayers as a whole (Q115), over the SDK's stand-in: the player's entry leaves
    /// their league group, they leave their duels, and their duel record goes, before their own Cloud Save data goes in each
    /// access class. That data holds the league record, which names the groups, so it goes last: a call that failed on the way
    /// finds them again. What each part does is tested with the part; this holds the endpoints to running all of them, in this
    /// order: DeleteMyData for the player of the call, and DeletePlayers, which refuses a player's call, for the player of a
    /// request that has fallen due, between the read of the requests and the close of theirs.
    /// </summary>
    public sealed class DeleteMyDataTests
    {
        private const string Player = "player-1";
        private const string DuelHex = "0123456789abcdef0123456789abcdef";

        private static readonly DateTimeOffset Noon = new(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);

        private static readonly DuelId Duel = DuelId.Parse(DuelHex).TryGet(out DuelId? duel) ? duel : throw new XunitException("Not a duel's id.");

        private static readonly LeagueName Name = new(3, 21);

        /// <summary>The calls that delete the player of the tests, in order.</summary>
        private static readonly string[] TheDeletion =
        {
            "GetProtectedItemsAsync " + Player,
            "DeletePrivateCustomItemAsync test-league-week-2026-12-14-g0003 " + Player,
            "GetPrivateCustomItemsAsync test-duel-player-" + Player,
            "GetPrivateCustomItemsAsync test-duel-" + DuelHex,
            "SetPrivateCustomItemBatchAsync test-duel-" + DuelHex,
            "DeletePrivateCustomItemsAsync test-duel-" + DuelHex,
            "DeletePrivateCustomItemsAsync test-duel-player-" + Player,
            "DeleteItemsAsync " + Player,
            "DeleteProtectedItemsAsync " + Player,
            "DeletePrivateItemsAsync " + Player,
            "DeletePublicItemsAsync " + Player,
        };

        [Fact]
        public async Task The_player_s_league_entry_their_duels_and_their_duel_record_go_before_their_own_data()
        {
            Assert.Equal(TheDeletion, await CallsOfAsync(module => module.DeleteMyData(new CallContext(Player))));
        }

        [Fact]
        public async Task The_schedule_s_call_deletes_the_player_of_a_due_request_in_the_same_way_and_then_closes_the_request()
        {
            Assert.Equal(
                TheDeletion.Prepend("GetPrivateCustomItemsAsync test-deletions").Append("DeletePrivateCustomItemAsync test-deletions " + Player),
                await CallsOfAsync(module => module.DeletePlayers(new CallContext(playerId: string.Empty))));
        }

        [Fact]
        public async Task A_player_s_own_call_to_the_schedule_s_function_reaches_nothing()
        {
            _ = await Assert.ThrowsAsync<InvalidOperationException>(() => CallsOfAsync(module => module.DeletePlayers(new CallContext(Player))));
        }

        /// <summary>The calls to Cloud Save that the endpoint made, in order.</summary>
        private static async Task<IReadOnlyList<string>> CallsOfAsync(Func<CoveredLotCloudModule, Task> endpoint)
        {
            var calls = new List<string>();
            var cloudSave = new AnsweringCloudSave((method, arguments) =>
            {
                calls.Add(AnsweringCloudSave.Described(method, arguments));
                return AnswerOf(method, arguments);
            });

            await endpoint(new CoveredLotCloudModule(cloudSave.Client));
            return calls;
        }

        /// <summary>
        /// Cloud Save with the player in one league group and with one duel, which they opened and nobody took, and with a request
        /// that their data be deleted, which fell due long ago.
        /// </summary>
        private static object AnswerOf(MethodInfo method, object?[] arguments)
        {
            switch (method.Name)
            {
                case "GetProtectedItemsAsync":
                    var group = new LeagueGroup(LeaguePeriod.Of(LeagueKind.Weekly, DailyDayTests.Day("2026-12-14")), 3);
                    return ItemsOf((LeagueRecord.Key, LeagueRecord.None.Joining(group, Name).ToJson()));
                case "GetPrivateCustomItemsAsync" when arguments.Contains(DeletionRequest.Item):
                    return ItemsOf((Player, new JObject { ["v"] = 1, ["due"] = Noon.AddYears(-1).ToUnixTimeSeconds() }));
                case "GetPrivateCustomItemsAsync" when arguments.Contains("test-duel-player-" + Player):
                    return ItemsOf(("record", DuelRecord.New.Opening(new OpenAttempt(Duel, DuelSeat.First)).ToJson()));
                case "GetPrivateCustomItemsAsync":
                    DuelState opened = DuelState.OpenedRated(new DuelSide(Player, PlayerBadge.Plain(Name), DuelRatings.Start), Noon);
                    return ItemsOf(("duel", opened.ToJson()), ("board", PoolBoards.Board(1).ToJson()));
                case "SetPrivateCustomItemBatchAsync":
                    List<SetItemBody> written = arguments.OfType<SetItemBatchBody>().Single().Data;
                    return AnsweringCloudSave.Answered(
                        new SetItemBatchResponse(written.Select(item => new SetItemBatchResponseResultsInner(item.Key, "lock-of-" + item.Key)).ToList()));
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
