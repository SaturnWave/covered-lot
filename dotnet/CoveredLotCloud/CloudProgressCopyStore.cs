using System.Collections.Generic;
using System.Threading.Tasks;
using CoveredLot.Core.Online;
using CoveredLot.Core.Progress;
using PuzzleCore;
using Unity.Services.CloudCode.Apis;
using Unity.Services.CloudCode.Core;
using Unity.Services.CloudCode.Shared;
using Unity.Services.CloudSave.Model;
using static CoveredLotCloud.StoredItems;

namespace CoveredLotCloud
{
    /// <summary>
    /// The copies of players' progress in Unity's Cloud Save, read and written with the call's service token: each a Protected
    /// item of its player (<see cref="StoredCopy"/>), which goes with their other data when they delete it
    /// (<see cref="PlayerDeletion"/>).
    /// </summary>
    public sealed class CloudProgressCopyStore : IProgressCopyStore
    {
        private readonly IGameApiClient _client;
        private readonly IExecutionContext _context;

        public CloudProgressCopyStore(IGameApiClient client, IExecutionContext context)
        {
            _client = client;
            _context = context;
        }

        public async Task<CopiedPlayer> PlayerAsync(string player)
        {
            ApiResponse<GetItemsResponse> response = await _client.CloudSaveData.GetProtectedItemsAsync(
                _context, _context.ServiceToken, _context.ProjectId, player, new List<string> { StoredCopy.Key, LeagueRecord.Key });
            List<Item> items = ItemsOf(response);
            Item? copy = ItemIn(items, StoredCopy.Key);
            Item? record = ItemIn(items, LeagueRecord.Key);
            return new CopiedPlayer(
                copy is null
                    ? new Stored<Option<ProgressCopy>>(Option.None<ProgressCopy>(), null)
                    : new Stored<Option<ProgressCopy>>(Option.Some(StoredCopy.FromJson(ValueOf(copy))), copy.WriteLock),
                record is null ? Option.None<PlayerBadge>() : LeagueRecord.FromJson(ValueOf(record)).Badge);
        }

        public Task<bool> TryWriteAsync(string player, Stored<Option<ProgressCopy>> read, ProgressCopy changed)
        {
            SetItemBody body = BodyOf(StoredCopy.Key, StoredCopy.ToJson(changed), read.WriteLock);
            return StoredItems.TryWriteAsync(() => _client.CloudSaveData.SetProtectedItemAsync(_context, _context.ServiceToken, _context.ProjectId, player, body));
        }
    }
}
