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
    /// caller's counted attempt, and that attempt's record. A player reaches only their own data: the id comes from their
    /// token.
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

        /// <summary>Deletes the caller's Cloud Save data in each access class. The board score and the account go by other paths.</summary>
        [CloudCodeFunction(ModuleCall.DeleteMyDataFunction)]
        public Task DeleteMyData(IExecutionContext context) => _store.DeleteCloudSaveAsync(PlayerCall.Of(context));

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

        /// <summary>The Daily Lot for the caller, on the server's clock, with the figures' writes spread at random.</summary>
        private DailyLot DailyOf(IExecutionContext context) =>
            new(new CloudDailyStore(_client, PlayerCall.Of(context)), TimeProvider.System, RandomFiguresSpread.Shared);
    }
}
