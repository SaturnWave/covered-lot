using System;
using System.Net;
using System.Threading.Tasks;
using CoveredLot.Core.Online;
using CoveredLot.Core.Tests.Support;
using CoveredLotCloud;
using Unity.Services.CloudCode.Shared;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The league's store in Cloud Save (docs/league-server.md), as the SDK answers it when Cloud Save refuses a call. A
    /// delete of a player's entry, of a group or of a period's join count that Cloud Save answers with 404 is done, since
    /// what it deletes is gone: the live check found on 2026-12-19 that Cloud Save answers so for a key already deleted,
    /// which had failed a second LeaveLeague, and DeleteMyData after a LeaveLeague. Any other refusal still fails the call
    /// with the SDK's exception.
    /// </summary>
    public sealed class CloudLeagueStoreTests
    {
        public enum LeagueDelete
        {
            Entry,
            Group,
            JoinCount,
        }

        private const string Player = "player-1";

        private static readonly LeaguePeriod Week = LeaguePeriod.Of(LeagueKind.Weekly, DailyDayTests.Day("2026-12-14"));
        private static readonly LeagueGroup Group = new(Week, 3);

        [Theory]
        [InlineData(LeagueDelete.Entry, "DeletePrivateCustomItemAsync test-league-week-2026-12-14-g0003 " + Player)]
        [InlineData(LeagueDelete.Group, "DeletePrivateCustomItemsAsync test-league-week-2026-12-14-g0003")]
        [InlineData(LeagueDelete.JoinCount, "DeletePrivateCustomItemsAsync test-league-week-2026-12-14")]
        public async Task A_delete_Cloud_Save_answers_with_404_is_done_since_what_it_deletes_is_gone(LeagueDelete delete, string call)
        {
            var cloudSave = new RefusingCloudSave(HttpStatusCode.NotFound);

            await DeleteAsync(new CloudLeagueStore(cloudSave.Client, cloudSave.Context), delete);

            Assert.Equal(new[] { call }, cloudSave.Calls);
        }

        [Theory]
        [InlineData(LeagueDelete.Entry, HttpStatusCode.Forbidden)]
        [InlineData(LeagueDelete.Entry, HttpStatusCode.Conflict)]
        [InlineData(LeagueDelete.Entry, HttpStatusCode.TooManyRequests)]
        [InlineData(LeagueDelete.Entry, HttpStatusCode.ServiceUnavailable)]
        [InlineData(LeagueDelete.Group, HttpStatusCode.Forbidden)]
        [InlineData(LeagueDelete.Group, HttpStatusCode.InternalServerError)]
        [InlineData(LeagueDelete.JoinCount, HttpStatusCode.Forbidden)]
        [InlineData(LeagueDelete.JoinCount, HttpStatusCode.InternalServerError)]
        public async Task A_delete_Cloud_Save_refuses_otherwise_fails_with_the_SDK_s_exception(LeagueDelete delete, HttpStatusCode status)
        {
            var cloudSave = new RefusingCloudSave(status);

            ApiException refused = await Assert.ThrowsAsync<ApiException>(() => DeleteAsync(new CloudLeagueStore(cloudSave.Client, cloudSave.Context), delete));

            Assert.Equal(status, refused.Response.StatusCode);
            Assert.Single(cloudSave.Calls);
        }

        private static Task DeleteAsync(CloudLeagueStore store, LeagueDelete delete) => delete switch
        {
            LeagueDelete.Entry => store.DeleteEntryAsync(Group, Player),
            LeagueDelete.Group => store.DeleteGroupAsync(Group),
            LeagueDelete.JoinCount => store.DeleteJoinCountAsync(Week),
            _ => throw new ArgumentOutOfRangeException(nameof(delete), delete, "Not a delete of the league's store."),
        };
    }
}
