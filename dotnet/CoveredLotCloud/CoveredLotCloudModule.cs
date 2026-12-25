using System;
using System.Threading.Tasks;
using CoveredLot.Core.Online;
using Unity.Services.CloudCode.Apis;
using Unity.Services.CloudCode.Core;

namespace CoveredLotCloud
{
    /// <summary>
    /// The Cloud Code module's endpoints (Q171). SubmitWin judges a won level's record and keeps what it earned;
    /// DeleteMyData deletes the caller's Cloud Save data. GetDaily and SubmitDaily are the Daily Lot's (Q182): today's
    /// board and the caller's counted attempt, and that attempt's record. GetLeague, LeaveLeague and ChooseSign are the
    /// league's (docs/league-server.md): the caller's tables and results, leaving, and the sign beside their name;
    /// CloseLeagues is its hourly cleanup, which only Unity's Scheduler calls. StartDuel, CreateFriendDuel, JoinFriendDuel,
    /// SubmitDuel, GetDuels, GetDuel, BlockOpponent, SayLine and GetRatingBoard are the duels' (docs/duel-server.md): the
    /// caller's attempt in a rated duel, in a friend duel of their own and in the one a friend's code leads to, an attempt's
    /// record, their rating and results, a closed duel's replays, blocking an opponent, saying one of the ready-made lines to
    /// one, and the rating board; CleanDuels is their cleanup, the Scheduler's too. GetProgress and KeepProgress hold the copy
    /// of the caller's progress that their linked phones share (docs/play-games.md). DeletePlayers, the Scheduler's as well,
    /// deletes the data of the players who asked for it on the website, and what may have been written since for those who
    /// asked in the app (docs/online-data.md).
    /// A player's call reaches their own data, their own entries in the league's groups, and,
    /// when it closes their group, the results of its members; and the duels they play, the duels that wait for an
    /// opponent, the duel of a code they were given, whether its first player blocked them, their opponent's duel record
    /// when the call ends a duel, says a line or deletes their data, and the rating board's rows: the caller's id comes from
    /// their token.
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
        /// Deletes what the module keeps of the caller (<see cref="PlayerDeletion"/>), and asks for it once more, for what another
        /// phone of theirs has the module write until its token runs out (<see cref="DeletionRequest"/>). The phone deletes the
        /// account next.
        /// </summary>
        [CloudCodeFunction(ModuleCall.DeleteMyDataFunction)]
        public async Task DeleteMyData(IExecutionContext context)
        {
            PlayerCall call = PlayerCall.Of(context);
            await new PlayerDeletion(_client, call.Context, TimeProvider.System).RunAsync(call.PlayerId);
            await new CloudDeletionRequests(_client, call.Context)
                .AskAsync(new DeletionRequest(call.PlayerId, TimeProvider.System.GetUtcNow() + DeletionRequest.Wait));
        }

        /// <summary>
        /// The deletions that have been asked for (<see cref="RequestedDeletions"/>), which Unity's Scheduler calls through the
        /// trigger of cloud/delete-players.tr, as a service with no player (<see cref="ScheduledCall"/>).
        /// </summary>
        [CloudCodeFunction(RequestedDeletions.FunctionName)]
        public Task DeletePlayers(IExecutionContext context)
        {
            IExecutionContext call = ScheduledCall.Of(context);
            var deletion = new PlayerDeletion(_client, call, TimeProvider.System);
            return new RequestedDeletions(new CloudDeletionRequests(_client, call), deletion.RunAsync, TimeProvider.System).RunAsync();
        }

        /// <summary>
        /// Serves today's Daily Lot board from the hidden pool, with the caller's counted attempt of the day, which their
        /// first call of the day opens; or says the pool has no board today. With <paramref name="look"/> it opens none, and
        /// serves the board only once the caller's attempt has been counted. A game from before that parameter sends none.
        /// </summary>
        [CloudCodeFunction(ModuleCall.GetDailyFunction)]
        public Task<GetDailyAnswer> GetDaily(IExecutionContext context, bool look = false) =>
            look ? DailyOf(context).LookAsync() : DailyOf(context).OpenAsync();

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

        /// <summary>Stands the sign of this name beside the caller's name, or takes theirs away for "none" (Q199).</summary>
        [CloudCodeFunction(ModuleCall.ChooseSignFunction)]
        public Task ChooseSign(IExecutionContext context, string sign)
        {
            PlayerCall call = PlayerCall.Of(context);
            return new PlayerBadges(new CloudDuelStore(_client, call.Context), call.PlayerId, LeagueNames.Shared).ChooseSignAsync(sign);
        }

        /// <summary>
        /// The league's hourly cleanup (<see cref="LeagueCleanup"/>), which Unity's Scheduler calls through the trigger of
        /// cloud/close-leagues.tr, as a service with no player (<see cref="ScheduledCall"/>).
        /// </summary>
        [CloudCodeFunction(LeagueCleanup.FunctionName)]
        public Task CloseLeagues(IExecutionContext context) =>
            new LeagueCleanup(new CloudLeagueStore(_client, ScheduledCall.Of(context)), TimeProvider.System).RunAsync();

        /// <summary>
        /// The duels' cleanup (<see cref="DuelCleanup"/>), which Unity's Scheduler calls through the trigger of
        /// cloud/clean-duels.tr, as a service with no player (<see cref="ScheduledCall"/>).
        /// </summary>
        [CloudCodeFunction(DuelCleanup.FunctionName)]
        public Task CleanDuels(IExecutionContext context) =>
            new DuelCleanup(new CloudDuelStore(_client, ScheduledCall.Of(context)), TimeProvider.System).RunAsync();

        /// <summary>
        /// Starts the caller's rated duel, or resumes their open attempt (Q191): the oldest waiting result that fits them, or a
        /// new duel with a board from the pool, which they play first.
        /// </summary>
        [CloudCodeFunction(ModuleCall.StartDuelFunction)]
        public Task<StartDuelAnswer> StartDuel(IExecutionContext context) => DuelsOf(PlayerCall.Of(context)).StartAsync();

        /// <summary>
        /// Opens a friend duel with a board from the pool, which the caller plays first, or resumes their open attempt (Q196).
        /// The result they send then shows the code for their friend.
        /// </summary>
        [CloudCodeFunction(ModuleCall.CreateFriendDuelFunction)]
        public Task<StartDuelAnswer> CreateFriendDuel(IExecutionContext context) => DuelsOf(PlayerCall.Of(context)).CreateFriendAsync();

        /// <summary>Takes the friend duel the code leads to, which the caller plays second, or says why not (Q196).</summary>
        [CloudCodeFunction(ModuleCall.JoinFriendDuelFunction)]
        public Task<JoinFriendDuelAnswer> JoinFriendDuel(IExecutionContext context, string code) =>
            DuelsOf(PlayerCall.Of(context)).JoinFriendAsync(code);

        /// <summary>
        /// Judges the record of the caller's open attempt, a pc-record in Competitive mode, and counts it (Q192). A refused
        /// record changes nothing.
        /// </summary>
        [CloudCodeFunction(ModuleCall.SubmitDuelFunction)]
        public Task<SubmitDuelAnswer> SubmitDuel(IExecutionContext context, string record) => DuelsOf(PlayerCall.Of(context)).SubmitAsync(record);

        /// <summary>Answers the caller's rating, open attempt, waiting results and last results (Q194).</summary>
        [CloudCodeFunction(ModuleCall.GetDuelsFunction)]
        public Task<GetDuelsAnswer> GetDuels(IExecutionContext context) => DuelsOf(PlayerCall.Of(context)).GetAsync();

        /// <summary>Answers the lot of a closed duel of the caller's and the records kept of its tries, as the duel's id names it.</summary>
        [CloudCodeFunction(ModuleCall.GetDuelFunction)]
        public Task<GetDuelAnswer> GetDuel(IExecutionContext context, string duel) => DuelsOf(PlayerCall.Of(context)).ReplaysAsync(duel);

        /// <summary>Blocks the opponent of the caller's result of the duel, so that the two never play one another again.</summary>
        [CloudCodeFunction(ModuleCall.BlockOpponentFunction)]
        public Task<BlockOpponentAnswer> BlockOpponent(IExecutionContext context, string duel) => DuelsOf(PlayerCall.Of(context)).BlockAsync(duel);

        /// <summary>Says the caller's one ready-made line to the opponent of their result of the duel, once both have played it (Q232).</summary>
        [CloudCodeFunction(ModuleCall.SayLineFunction)]
        public Task<SayLineAnswer> SayLine(IExecutionContext context, string duel, string line) => DuelsOf(PlayerCall.Of(context)).SayAsync(duel, line);

        /// <summary>Answers the rating board's top and where the caller stands on the board (Q194).</summary>
        [CloudCodeFunction(ModuleCall.GetRatingBoardFunction)]
        public Task<GetRatingBoardAnswer> GetRatingBoard(IExecutionContext context) => RatingBoardOf(PlayerCall.Of(context)).GetAsync();

        /// <summary>Answers the copy of the caller's progress that their linked phones share, if any, and their name and sign (Q114).</summary>
        [CloudCodeFunction(ModuleCall.GetProgressFunction)]
        public Task<ProgressCopyAnswer> GetProgress(IExecutionContext context) => CopiesOf(PlayerCall.Of(context)).GetAsync();

        /// <summary>
        /// Joins the copy of a phone's progress, in the text ProgressCopyJson writes, with the one kept for the caller, and answers
        /// what the two come to (Q114). A text that is no copy changes nothing.
        /// </summary>
        [CloudCodeFunction(ModuleCall.KeepProgressFunction)]
        public Task<ProgressCopyAnswer> KeepProgress(IExecutionContext context, string copy) => CopiesOf(PlayerCall.Of(context)).KeepAsync(copy);

        /// <summary>The Daily Lot for the caller, on the server's clock, with the figures' writes spread at random.</summary>
        private DailyLot DailyOf(IExecutionContext context) =>
            new(new CloudDailyStore(_client, PlayerCall.Of(context)), TimeProvider.System, RandomPartSpread.Shared);

        /// <summary>The league for the caller, on the server's clock, with the join counts' writes spread at random.</summary>
        private League LeagueOf(PlayerCall call) =>
            new(new CloudLeagueStore(_client, call.Context), call.PlayerId, TimeProvider.System, RandomPartSpread.Shared, LeagueNames.Shared);

        /// <summary>
        /// The duels for the caller, on the server's clock, with boards taken from the pool's parts at random, names drawn at
        /// random, and new duels' ids and friend duels' codes from the system's cryptographic generator.
        /// </summary>
        private Duels DuelsOf(PlayerCall call) =>
            new(
                new CloudDuelStore(_client, call.Context),
                new DuelPool(new CloudDuelPoolStore(_client, call.Context), RandomPartSpread.Shared, TimeProvider.System),
                call.PlayerId,
                TimeProvider.System,
                LeagueNames.Shared,
                DuelIds.New,
                FriendCodes.New);

        /// <summary>The copy of the caller's progress.</summary>
        private ProgressCopies CopiesOf(PlayerCall call) => new(new CloudProgressCopyStore(_client, call.Context), call.PlayerId);

        /// <summary>The rating board for the caller, on the server's clock.</summary>
        private RatingBoard RatingBoardOf(PlayerCall call) => new(new CloudDuelStore(_client, call.Context), call.PlayerId, TimeProvider.System);
    }
}
