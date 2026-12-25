using System;
using System.Linq;
using System.Threading.Tasks;
using Unity.Services.CloudCode.Apis;
using Unity.Services.CloudCode.Core;
using Unity.Services.CloudCode.Shared;
using Unity.Services.CloudSave.Model;

namespace CoveredLotCloud
{
    /// <summary>
    /// The deletion of what the module keeps of a player (Q115, docs/online-data.md), at once when they ask for it in the app
    /// (DeleteMyData), and by an hourly run for each open request (<see cref="RequestedDeletions"/>): their entries in the
    /// league's groups; their part in their duels, in their opponents' duel records and on the rating board
    /// (<see cref="DuelDeletion"/>), all of them the project's items; and last the player's own Cloud Save data in each access
    /// class. Their league record is among it, which names the groups, so a deletion that failed on the way finds them again
    /// when it is asked for once more, and one with nothing left to delete is done. What the other module keeps of the player
    /// (<see cref="StoredNames"/>) stays for its own deletion, which their request asks for as well. The score that SubmitWin
    /// writes to the test board, which the game never calls, and the account go by other paths.
    /// </summary>
    public sealed class PlayerDeletion
    {
        private readonly IGameApiClient _client;
        private readonly IExecutionContext _context;
        private readonly TimeProvider _clock;

        public PlayerDeletion(IGameApiClient client, IExecutionContext context, TimeProvider clock)
        {
            _client = client;
            _context = context;
            _clock = clock;
        }

        public async Task RunAsync(string player)
        {
            var league = new League(new CloudLeagueStore(_client, _context), player, _clock, RandomPartSpread.Shared, LeagueNames.Shared);
            await league.DeleteEntriesAsync();
            await new DuelDeletion(new CloudDuelStore(_client, _context), player, _clock).RunAsync();
            await DeleteOwnDataAsync(player);
        }

        /// <summary>Deletes the player's own Cloud Save items, in each access class.</summary>
        private async Task DeleteOwnDataAsync(string player)
        {
            await _client.CloudSaveData.DeleteItemsAsync(_context, _context.ServiceToken, _context.ProjectId, player);
            await DeleteProtectedItemsAsync(player);
            await _client.CloudSaveData.DeletePrivateItemsAsync(_context, _context.ServiceToken, _context.ProjectId, player);
            await _client.CloudSaveData.DeletePublicItemsAsync(_context, _context.ServiceToken, _context.ProjectId, player);
        }

        /// <summary>
        /// Deletes the player's Protected items, the class in which the modules keep theirs. The other module's stay: without
        /// the league record among them, its own deletion would not find the player's groups. Each module has a few items at
        /// most, so all of them come in one page of 20.
        /// </summary>
        private async Task DeleteProtectedItemsAsync(string player)
        {
            ApiResponse<GetItemsResponse> response = await _client.CloudSaveData.GetProtectedItemsAsync(
                _context, _context.ServiceToken, _context.ProjectId, player);
            foreach (string key in StoredItems.ItemsOf(response).Select(item => item.Key).Where(key => !IsTheOtherModules(key)))
            {
                await CustomItems.DeleteAsync(() => _client.CloudSaveData.DeleteProtectedItemAsync(
                    _context, _context.ServiceToken, projectId: _context.ProjectId, playerId: player, key: key));
            }
        }

        private static bool IsTheOtherModules(string key) => key.StartsWith(StoredNames.OtherStart, StringComparison.Ordinal);
    }
}
