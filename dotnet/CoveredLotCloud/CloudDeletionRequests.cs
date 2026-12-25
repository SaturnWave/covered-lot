using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using Unity.Services.CloudCode.Apis;
using Unity.Services.CloudCode.Core;
using Unity.Services.CloudSave.Model;

namespace CoveredLotCloud
{
    /// <summary>
    /// The open requests in Unity's Cloud Save, reached with the call's service token: a key each in a Private custom item, one
    /// for each of the game's modules.
    /// </summary>
    public sealed class CloudDeletionRequests : IDeletionRequests
    {
        private readonly IGameApiClient _client;
        private readonly IExecutionContext _context;

        public CloudDeletionRequests(IGameApiClient client, IExecutionContext context)
        {
            _client = client;
            _context = context;
        }

        public async Task AskAsync(DeletionRequest request)
        {
            foreach (string item in new[] { DeletionRequest.Item, DeletionRequest.OtherItem })
            {
                await _client.CloudSaveData.SetPrivateCustomItemAsync(
                    _context, _context.ServiceToken, _context.ProjectId, item, new SetItemBody(request.Player, request.ToJson()));
            }
        }

        public async Task<IReadOnlyList<DeletionRequest>> OpenAsync()
        {
            List<Item> page = await CustomItems.ReadAsync(() => _client.CloudSaveData.GetPrivateCustomItemsAsync(
                _context, _context.ServiceToken, _context.ProjectId, DeletionRequest.Item));
            return page.Select(item => DeletionRequest.FromJson(item.Key, JToken.FromObject(item.Value))).ToList();
        }

        public Task CloseAsync(string player) =>
            CustomItems.DeleteAsync(() => _client.CloudSaveData.DeletePrivateCustomItemAsync(
                _context, _context.ServiceToken, _context.ProjectId, DeletionRequest.Item, player));
    }
}
