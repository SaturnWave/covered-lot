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
    /// The Daily Lot's store in Unity's Cloud Save for one player's call, read and written with the module's service token:
    /// the pool and the figures are Private custom items, which only a server reaches, one key per day, and the player's
    /// record is a Protected item, which only a server writes (<see cref="DailyBoard"/>, <see cref="DailyFigures"/>,
    /// <see cref="PlayerDaily"/>). The player is the caller: the id comes from their own token.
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

        public async Task<Option<DailyBoard>> BoardAsync(DailyDay day)
        {
            Item? item = await PrivateItemAsync(DailyBoard.CustomId, day);
            return item is null ? Option.None<DailyBoard>() : Option.Some(DailyBoard.FromJson(ValueOf(item)));
        }

        public async Task<Stored<DailyFigures>> FiguresAsync(DailyDay day)
        {
            Item item = await PrivateItemAsync(DailyFigures.CustomId, day)
                ?? throw new InvalidOperationException("The pool holds no figures for " + day.Key + ", which its tool writes with the day's board.");
            return new Stored<DailyFigures>(DailyFigures.FromJson(ValueOf(item)), item.WriteLock);
        }

        public Task<bool> TryWriteFiguresAsync(DailyDay day, Stored<DailyFigures> read, DailyFigures changed)
        {
            IExecutionContext context = _call.Context;
            SetItemBody body = BodyOf(day.Key, changed.ToJson(), read.WriteLock);
            return TryWriteAsync(() => _client.CloudSaveData.SetPrivateCustomItemAsync(
                context, context.ServiceToken, context.ProjectId, DailyFigures.CustomId, body));
        }

        public async Task<Stored<PlayerDaily>> PlayerAsync()
        {
            IExecutionContext context = _call.Context;
            ApiResponse<GetItemsResponse> response = await _client.CloudSaveData.GetProtectedItemsAsync(
                context, context.ServiceToken, context.ProjectId, _call.PlayerId, new List<string> { PlayerDaily.Key });
            Item? item = ItemIn(response, PlayerDaily.Key);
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

        /// <summary>The custom item's value under the day's key; null when it holds none.</summary>
        private async Task<Item?> PrivateItemAsync(string customId, DailyDay day)
        {
            IExecutionContext context = _call.Context;
            ApiResponse<GetItemsResponse> response = await _client.CloudSaveData.GetPrivateCustomItemsAsync(
                context, context.ServiceToken, context.ProjectId, customId, new List<string> { day.Key });
            return ItemIn(response, day.Key);
        }

        /// <summary>The response's item under the key; null when there is none.</summary>
        private static Item? ItemIn(ApiResponse<GetItemsResponse> response, string key) =>
            (response.Data.Results ?? new List<Item>()).SingleOrDefault(item => string.Equals(item.Key, key, StringComparison.Ordinal));

        private static JToken ValueOf(Item item) => JToken.FromObject(item.Value);

        /// <summary>The write of the value under the key, carrying the lock it was read with; unconditional when there was none.</summary>
        private static SetItemBody BodyOf(string key, JObject value, string? writeLock) =>
            writeLock is null ? new SetItemBody(key, value) : new SetItemBody(key, value, writeLock);

        /// <summary>Runs the write; false when Cloud Save refused it for its lock, because another call wrote the item first.</summary>
        private static async Task<bool> TryWriteAsync(Func<Task> write)
        {
            try
            {
                await write();
                return true;
            }
            catch (ApiException conflict) when (conflict.Response?.StatusCode == HttpStatusCode.Conflict)
            {
                return false;
            }
        }
    }
}
