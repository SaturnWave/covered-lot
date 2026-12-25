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
using static CoveredLotCloud.StoredItems;

namespace CoveredLotCloud
{
    /// <summary>
    /// The Daily Lot's store in Unity's Cloud Save for one player's call, read and written with the module's service token.
    /// The pool and the figures' parts are Private custom items, which only a server reaches: the pool has one key per day,
    /// and each month's parts one key per day and part. The player's record is a Protected item, which only a server
    /// writes (<see cref="PoolBoard"/>, <see cref="FiguresParts"/>, <see cref="PlayerDaily"/>). The player is the caller:
    /// the id comes from their own token.
    /// </summary>
    public sealed class CloudDailyStore : IDailyStore
    {
        private readonly IGameApiClient _client;
        private readonly PlayerCall _call;

        public CloudDailyStore(IGameApiClient client, PlayerCall call)
        {
            _client = client;
            _call = call;
        }

        public async Task<Option<PoolBoard>> BoardAsync(DailyDay day)
        {
            ApiResponse<GetItemsResponse> response = await PrivateItemsAsync(DailyPoolItem.CustomId, new List<string> { day.Key });
            Item? item = ItemIn(ItemsOf(response), day.Key);
            return item is null ? Option.None<PoolBoard>() : Option.Some(PoolBoard.FromJson(ValueOf(item)));
        }

        public async Task<FiguresParts> FiguresAsync(DailyDay day)
        {
            List<string> keys = FiguresParts.KeysOf(day);
            ApiResponse<GetItemsResponse> response = await PrivateItemsAsync(FiguresParts.CustomIdOf(day), keys);
            var parts = new List<Stored<FiguresPart>>(keys.Count);
            foreach (string key in keys)
            {
                Item item = ItemIn(ItemsOf(response), key)
                    ?? throw new InvalidOperationException("The pool holds not every part of the figures of " + day.Key + ", which its tool writes with the day's board.");
                parts.Add(new Stored<FiguresPart>(FiguresPart.FromJson(ValueOf(item)), item.WriteLock));
            }

            return new FiguresParts(parts);
        }

        public Task<bool> TryWriteFiguresPartAsync(DailyDay day, PartNumber part, Stored<FiguresPart> read, FiguresPart changed)
        {
            IExecutionContext context = _call.Context;
            SetItemBody body = BodyOf(FiguresParts.KeyOf(day, part), changed.ToJson(), read.WriteLock);
            return TryWriteAsync(() => _client.CloudSaveData.SetPrivateCustomItemAsync(
                context, context.ServiceToken, context.ProjectId, FiguresParts.CustomIdOf(day), body));
        }

        public async Task<Stored<PlayerDaily>> PlayerAsync()
        {
            IExecutionContext context = _call.Context;
            ApiResponse<GetItemsResponse> response = await _client.CloudSaveData.GetProtectedItemsAsync(
                context, context.ServiceToken, context.ProjectId, _call.PlayerId, new List<string> { PlayerDaily.Key });
            Item? item = ItemIn(ItemsOf(response), PlayerDaily.Key);
            return item is null
                ? new Stored<PlayerDaily>(PlayerDaily.None, null)
                : new Stored<PlayerDaily>(PlayerDaily.FromJson(ValueOf(item)), item.WriteLock);
        }

        public Task<bool> TryWritePlayerAsync(Stored<PlayerDaily> read, PlayerDaily changed)
        {
            IExecutionContext context = _call.Context;
            SetItemBody body = BodyOf(PlayerDaily.Key, changed.ToJson(), read.WriteLock);
            return TryWriteAsync(() => _client.CloudSaveData.SetProtectedItemAsync(
                context, context.ServiceToken, context.ProjectId, _call.PlayerId, body));
        }

        /// <summary>The custom item's values under the keys, in one read: at most 20, a page of Cloud Save's answer.</summary>
        private Task<ApiResponse<GetItemsResponse>> PrivateItemsAsync(string customId, List<string> keys)
        {
            IExecutionContext context = _call.Context;
            return _client.CloudSaveData.GetPrivateCustomItemsAsync(context, context.ServiceToken, context.ProjectId, customId, keys);
        }
    }
}
