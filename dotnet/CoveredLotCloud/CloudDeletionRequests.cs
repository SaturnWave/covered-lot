using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using Unity.Services.CloudCode.Apis;
using Unity.Services.CloudCode.Core;
using Unity.Services.CloudSave.Model;

namespace CoveredLotCloud
{
    /// <summary>The open requests in Unity's Cloud Save, reached with the call's service token: a key each in one Private custom item.</summary>
    public sealed class CloudDeletionRequests : IDeletionRequests
    {
        private readonly IGameApiClient _client;
        private readonly IExecutionContext _context;

        public CloudDeletionRequests(IGameApiClient client, IExecutionContext context)
        {
            _client = client;
            _context = context;
        }

        public Task AskAsync(DeletionRequest request) => _client.CloudSaveData.SetPrivateCustomItemAsync(
            _context, _context.ServiceToken, _context.ProjectId, DeletionRequest.Item, new SetItemBody(request.Player, request.ToJson()));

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
