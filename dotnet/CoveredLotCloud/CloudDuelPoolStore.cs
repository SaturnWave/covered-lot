using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using PuzzleCore;
using Unity.Services.CloudCode.Apis;
using Unity.Services.CloudCode.Core;
using Unity.Services.CloudCode.Shared;
using Unity.Services.CloudSave.Model;

namespace CoveredLotCloud
{
    /// <summary>
    /// The duels' pool in Unity's Cloud Save, read and written with the call's service token: Private custom items, which
    /// only a server reaches (<see cref="DuelPoolItems"/>). The count's nine keys come back in one read, whose page holds
    /// 20. A delete carries the lock its slot was read with, so it fails with 409 when the slot changed since; a slot that
    /// went since may answer 404 instead, and either reads as a delete that did not happen.
    /// </summary>
    public sealed class CloudDuelPoolStore : IDuelPoolStore
    {
        private readonly IGameApiClient _client;
        private readonly IExecutionContext _context;

        public CloudDuelPoolStore(IGameApiClient client, IExecutionContext context)
        {
            _client = client;
            _context = context;
        }

        public async Task<Option<DuelPoolCount>> CountAsync()
        {
            List<Item> items = await ItemsAsync(DuelPoolItems.Count, DuelPoolItems.CountKeys.ToList());
            Item? made = ItemIn(items, DuelPoolItems.MadeKey);
            if (made is null)
            {
                return Option.None<DuelPoolCount>();
            }

            var parts = new List<Stored<DuelPoolPart>>(PartNumber.Count);
            foreach (PartNumber part in PartNumber.All)
            {
                Item item = ItemIn(items, DuelPoolItems.KeyOf(part))
                    ?? throw new InvalidOperationException("The duels' pool's count holds the slots made without every part, which its tool writes first.");
                parts.Add(new Stored<DuelPoolPart>(DuelPoolPart.FromJson(ValueOf(item)), item.WriteLock));
            }

            return Option.Some(new DuelPoolCount(parts, DuelPoolMade.FromJson(ValueOf(made))));
        }

        public Task<bool> TryWritePartAsync(PartNumber part, Stored<DuelPoolPart> read, DuelPoolPart changed)
        {
            string writeLock = read.WriteLock ?? throw new ArgumentException("A part of the duels' pool's count is written under the lock it was read with.", nameof(read));
            var body = new SetItemBody(DuelPoolItems.KeyOf(part), changed.ToJson(), writeLock);
            return TryAsync(() => _client.CloudSaveData.SetPrivateCustomItemAsync(_context, _context.ServiceToken, _context.ProjectId, DuelPoolItems.Count, body));
        }

        public async Task<Option<Stored<PoolBoard>>> SlotAsync(DuelSlot slot)
        {
            string key = DuelPoolItems.KeyOf(slot);
            Item? item = ItemIn(await ItemsAsync(DuelPoolItems.OfSlot(slot), new List<string> { key }), key);
            return item is null
                ? Option.None<Stored<PoolBoard>>()
                : Option.Some(new Stored<PoolBoard>(PoolBoard.FromJson(ValueOf(item)), item.WriteLock));
        }

        public Task<bool> TryDeleteSlotAsync(DuelSlot slot, Stored<PoolBoard> read)
        {
            string writeLock = read.WriteLock ?? throw new ArgumentException("A slot of the duels' pool is deleted under the lock it was read with.", nameof(read));
            return TryAsync(() => _client.CloudSaveData.DeletePrivateCustomItemAsync(
                _context, _context.ServiceToken, _context.ProjectId, DuelPoolItems.OfSlot(slot), DuelPoolItems.KeyOf(slot), writeLock: writeLock));
        }

        private async Task<List<Item>> ItemsAsync(string customId, List<string> keys)
        {
            ApiResponse<GetItemsResponse> response = await _client.CloudSaveData.GetPrivateCustomItemsAsync(
                _context, _context.ServiceToken, _context.ProjectId, customId, keys);
            return response.Data.Results ?? new List<Item>();
        }

        /// <summary>The item under the key; null when there is none.</summary>
        private static Item? ItemIn(List<Item> items, string key) =>
            items.SingleOrDefault(item => string.Equals(item.Key, key, StringComparison.Ordinal));

        private static JToken ValueOf(Item item) => JToken.FromObject(item.Value);

        /// <summary>
        /// Runs the write or the delete; false when Cloud Save refused it for its lock, because another call changed the
        /// value first, or answered that the value is gone.
        /// </summary>
        private static async Task<bool> TryAsync(Func<Task> change)
        {
            try
            {
                await change();
                return true;
            }
            catch (ApiException refused) when (refused.Response?.StatusCode is HttpStatusCode.Conflict or HttpStatusCode.NotFound)
            {
                return false;
            }
        }
    }
}
