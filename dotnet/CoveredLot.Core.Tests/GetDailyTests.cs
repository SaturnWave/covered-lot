using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using CoveredLot.Core.Tests.Support;
using CoveredLotCloud;
using Unity.Services.CloudSave.Model;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The endpoint GetDaily over the SDK's stand-in, where the pool holds no board and the player no record: its parameter says
    /// which way a call goes. One that only looks reads the player's record, finds no counted attempt there and ends. One that
    /// does not is there to open the day, and asks the pool for the day's board first. What each way does is in DailyLotTests.
    /// </summary>
    public sealed class GetDailyTests
    {
        private const string Player = "player-1";

        [Fact]
        public async Task A_call_that_only_looks_reads_the_player_s_record_alone()
        {
            Assert.Equal(new[] { "GetProtectedItemsAsync " + Player }, await CallsOfAsync(module => module.GetDaily(new CallContext(Player), look: true)));
        }

        [Fact]
        public async Task A_call_without_the_parameter_asks_the_pool_for_the_day_s_board_to_open_it()
        {
            Assert.Equal(new[] { "GetPrivateCustomItemsAsync test-daily-pool" }, await CallsOfAsync(module => module.GetDaily(new CallContext(Player))));
        }

        /// <summary>The calls to Cloud Save that the endpoint made, in order, each answered with nothing found.</summary>
        private static async Task<IReadOnlyList<string>> CallsOfAsync(Func<CoveredLotCloudModule, Task<GetDailyAnswer>> endpoint)
        {
            var calls = new List<string>();
            var cloudSave = new AnsweringCloudSave((method, arguments) =>
            {
                calls.Add(AnsweringCloudSave.Described(method, arguments));
                return AnsweringCloudSave.Answered(new GetItemsResponse(new List<Item>(), new GetItemsResponseLinks(string.Empty)));
            });

            GetDailyAnswer answer = await endpoint(new CoveredLotCloudModule(cloudSave.Client));

            Assert.Equal(GetDailyAnswer.NoBoard().State, answer.State);
            return calls;
        }
    }
}
