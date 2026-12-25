using System;
using System.Threading.Tasks;
using Unity.Services.CloudCode.Apis;
using Unity.Services.CloudCode.Core;

namespace CoveredLotCloud
{
    /// <summary>
    /// The deletion of what the module keeps of a player (Q115, docs/online-data.md), at once when they ask for it in the app
    /// (DeleteMyData), and by an hourly run for each open request (<see cref="RequestedDeletions"/>): their entries in the
    /// league's groups; their part in their duels, in their opponents' duel records and on the rating board
    /// (<see cref="DuelDeletion"/>), all of them the project's items; and last the player's own Cloud Save data in each access
    /// class. Their league record is among it, which names the groups, so a deletion that failed on the way finds them again
    /// when it is asked for once more, and one with nothing left to delete is done. The score that SubmitWin writes to the test
    /// board, which the game never calls, and the account go by other paths.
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
            await _client.CloudSaveData.DeleteProtectedItemsAsync(_context, _context.ServiceToken, _context.ProjectId, player);
            await _client.CloudSaveData.DeletePrivateItemsAsync(_context, _context.ServiceToken, _context.ProjectId, player);
            await _client.CloudSaveData.DeletePublicItemsAsync(_context, _context.ServiceToken, _context.ProjectId, player);
        }
    }
}
