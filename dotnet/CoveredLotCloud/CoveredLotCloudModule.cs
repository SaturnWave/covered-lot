using System;
using System.Threading.Tasks;
using CoveredLot.Core.Online;
using Unity.Services.CloudCode.Apis;
using Unity.Services.CloudCode.Core;

namespace CoveredLotCloud
{
    /// <summary>
    /// The Cloud Code module's endpoints (Q171). SubmitWin judges a won level's record and keeps what it earned; DeleteMyData
    /// deletes the caller's Cloud Save data. GetDaily and SubmitDaily are the Daily Lot's (Q182): today's board and the
    /// caller's counted attempt, and that attempt's record. GetLeague and LeaveLeague are the league's
    /// (docs/league-server.md): the caller's tables and results, and leaving; CloseLeagues is its hourly cleanup, which only
    /// Unity's Scheduler calls. A player's call reaches their own data and their own entries in the league's groups, and,
    /// when it closes their group, the results of its members: the caller's id comes from their token.
    /// </summary>
    public sealed class CoveredLotCloudModule
    {
        /// <summary>The levels both forms list, loaded once per module host, at the first record.</summary>
        private static readonly Lazy<WinCheck> Check = new(() => new WinCheck(ServerLevels.Load(new EmbeddedLevelTexts())));

        private readonly IGameApiClient _client;
        private readonly ProgressStore _store;

        public CoveredLotCloudModule(IGameApiClient client)
        {
            _client = client;
            _store = new ProgressStore(client);
        }

        /// <summary>
        /// Judges the record, a pc-record as the phone's GameSession writes it. A refused record changes nothing; an accepted
        /// one raises the level's best and writes the total to the test board.
        /// </summary>
        [CloudCodeFunction(ModuleCall.SubmitWinFunction)]
        public async Task<SubmitWinAnswer> SubmitWin(IExecutionContext context, string record)
        {
            switch (Check.Value.Judge(record))
            {
                case WinVerdict.Refused refused:
                    return SubmitWinAnswer.Refused(refused.Reason);
                case WinVerdict.Accepted accepted:
                    BestStars best = await _store.RecordWinAsync(PlayerCall.Of(context), accepted.Level.Level, accepted.Stars);
                    return SubmitWinAnswer.Accepted(accepted, best);
                case var other:
                    throw new ArgumentOutOfRangeException(nameof(record), other, "The module has no answer for this verdict.");
            }
        }

        /// <summary>
        /// Deletes the caller's entries in the league's groups, which are the project's items, then the caller's Cloud Save
        /// data in each access class, their league record with it. The board score and the account go by other paths.
        /// </summary>
        [CloudCodeFunction(ModuleCall.DeleteMyDataFunction)]
        public async Task DeleteMyData(IExecutionContext context)
        {
            PlayerCall call = PlayerCall.Of(context);
            await LeagueOf(call).DeleteEntriesAsync();
            await _store.DeleteCloudSaveAsync(call);
        }

        /// <summary>
        /// Serves today's Daily Lot board from the hidden pool, with the caller's counted attempt of the day, which their
        /// first call of the day opens; or says the pool has no board today.
        /// </summary>
        [CloudCodeFunction(ModuleCall.GetDailyFunction)]
        public Task<GetDailyAnswer> GetDaily(IExecutionContext context) => DailyOf(context).OpenAsync();

        /// <summary>
        /// Judges the record of the caller's counted attempt, a pc-record in DailyProof mode, and counts it. A refused record
        /// changes nothing.
        /// </summary>
        [CloudCodeFunction(ModuleCall.SubmitDailyFunction)]
        public Task<SubmitDailyAnswer> SubmitDaily(IExecutionContext context, string record) => DailyOf(context).SubmitAsync(record);

        /// <summary>
        /// Answers the caller's league: this week's table, this month's when <paramref name="month"/> asks for it (Q189), and
        /// the results of closed periods not shown before. The caller's first call after their first counted daily of a
        /// period joins them to it (Q188, Q190).
        /// </summary>
        [CloudCodeFunction(ModuleCall.GetLeagueFunction)]
        public Task<GetLeagueAnswer> GetLeague(IExecutionContext context, bool month) => LeagueOf(PlayerCall.Of(context)).GetAsync(month);

        /// <summary>Takes the caller's entries out of the groups of this week and this month (Q190). Their league record stays.</summary>
        [CloudCodeFunction(ModuleCall.LeaveLeagueFunction)]
        public Task LeaveLeague(IExecutionContext context) => LeagueOf(PlayerCall.Of(context)).LeaveAsync();

        /// <summary>
        /// The league's hourly cleanup (<see cref="LeagueCleanup"/>), which Unity's Scheduler calls through the trigger of
        /// cloud/close-leagues.tr, as a service with no player (<see cref="ScheduledCall"/>).
        /// </summary>
        [CloudCodeFunction(LeagueCleanup.FunctionName)]
        public Task CloseLeagues(IExecutionContext context) =>
            new LeagueCleanup(new CloudLeagueStore(_client, ScheduledCall.Of(context)), TimeProvider.System).RunAsync();

        /// <summary>The Daily Lot for the caller, on the server's clock, with the figures' writes spread at random.</summary>
        private DailyLot DailyOf(IExecutionContext context) =>
            new(new CloudDailyStore(_client, PlayerCall.Of(context)), TimeProvider.System, RandomPartSpread.Shared);

        /// <summary>The league for the caller, on the server's clock, with the join counts' writes spread at random.</summary>
        private League LeagueOf(PlayerCall call) =>
            new(new CloudLeagueStore(_client, call.Context), call.PlayerId, TimeProvider.System, RandomPartSpread.Shared, LeagueNames.Shared);
    }
}
