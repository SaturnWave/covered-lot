using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using CoveredLot.Core.Session;
using Newtonsoft.Json.Linq;
using PuzzleCore.Records;
using Unity.Services.CloudCode.Apis;
using Unity.Services.CloudCode.Core;
using Unity.Services.CloudCode.Shared;
using Unity.Services.CloudSave.Model;
using Unity.Services.Leaderboards.Model;

namespace CoveredLotCloud
{
    /// <summary>
    /// What the module keeps for a player, written with the module's service token: the player's best stars in Protected
    /// Cloud Save, which a player can read but only a server can write; their total on the test board, which the access
    /// rule closes to players; and the deletion of the player's Cloud Save data. The player is always the caller: the id
    /// comes from the context, that is from the caller's own token.
    /// </summary>
    public sealed class ProgressStore
    {
        /// <summary>The test board's id (cloud/test-bracket.lb).</summary>
        public const string TestBoard = "test-bracket";

        /// <summary>How many times a win is written when another call of the same player keeps changing the item between read and write.</summary>
        private const int WriteAttempts = 3;

        private readonly IGameApiClient _client;

        public ProgressStore(IGameApiClient client) => _client = client;

        /// <summary>
        /// Keeps the level's rating when it beats the player's best, then writes the total of the bests to the test board,
        /// even when nothing rose, so a board score lost by its own fault comes back with the next win. Answers the bests
        /// after the win.
        /// </summary>
        public async Task<BestStars> RecordWinAsync(PlayerCall call, LevelId level, StarRating stars)
        {
            BestStars best = await KeepBestAsync(call, level, stars);
            IExecutionContext context = call.Context;
            await _client.Leaderboards.AddLeaderboardPlayerScoreAsync(
                context, context.ServiceToken, Guid.Parse(context.ProjectId), TestBoard, call.PlayerId, new AddLeaderboardScore(best.Total));
            return best;
        }

        /// <summary>Deletes the player's Cloud Save items in each access class.</summary>
        public async Task DeleteCloudSaveAsync(PlayerCall call)
        {
            IExecutionContext context = call.Context;
            await _client.CloudSaveData.DeleteItemsAsync(context, context.ServiceToken, context.ProjectId, call.PlayerId);
            await _client.CloudSaveData.DeleteProtectedItemsAsync(context, context.ServiceToken, context.ProjectId, call.PlayerId);
            await _client.CloudSaveData.DeletePrivateItemsAsync(context, context.ServiceToken, context.ProjectId, call.PlayerId);
            await _client.CloudSaveData.DeletePublicItemsAsync(context, context.ServiceToken, context.ProjectId, call.PlayerId);
        }

        /// <summary>
        /// Raises the level's best with Cloud Save's write lock: a write fails when another call changed the item after this
        /// one read it, and the win is then merged into the newer item. The first write of a player has no lock to give.
        /// </summary>
        private async Task<BestStars> KeepBestAsync(PlayerCall call, LevelId level, StarRating stars)
        {
            for (int attempt = 1; attempt <= WriteAttempts; attempt++)
            {
                StoredBestStars stored = await ReadAsync(call);
                if (!stored.Best.Improves(level, stars))
                {
                    return stored.Best;
                }

                BestStars raised = stored.Best.With(level, stars);
                if (await TryWriteAsync(call, raised, stored.WriteLock))
                {
                    return raised;
                }
            }

            throw new InvalidOperationException("Another call changed the player's best stars before every write.");
        }

        private async Task<StoredBestStars> ReadAsync(PlayerCall call)
        {
            IExecutionContext context = call.Context;
            ApiResponse<GetItemsResponse> response = await _client.CloudSaveData.GetProtectedItemsAsync(
                context, context.ServiceToken, context.ProjectId, call.PlayerId, new List<string> { BestStars.Key });
            Item? item = (response.Data.Results ?? new List<Item>())
                .SingleOrDefault(candidate => string.Equals(candidate.Key, BestStars.Key, StringComparison.Ordinal));
            return item is null
                ? new StoredBestStars(BestStars.None, null)
                : new StoredBestStars(BestStars.FromJson(JToken.FromObject(item.Value)), item.WriteLock);
        }

        /// <summary>
        /// Writes the bests; false when the write lock no longer matches, because another call wrote first. With no lock
        /// the write is unconditional.
        /// </summary>
        private async Task<bool> TryWriteAsync(PlayerCall call, BestStars best, string? writeLock)
        {
            IExecutionContext context = call.Context;
            SetItemBody item = writeLock is null
                ? new SetItemBody(BestStars.Key, best.ToJson())
                : new SetItemBody(BestStars.Key, best.ToJson(), writeLock);
            try
            {
                await _client.CloudSaveData.SetProtectedItemAsync(context, context.ServiceToken, context.ProjectId, call.PlayerId, item);
                return true;
            }
            catch (ApiException conflict) when (conflict.Response?.StatusCode == HttpStatusCode.Conflict)
            {
                return false;
            }
        }

        /// <summary>The stored bests and the write lock they were read with; no lock when the player has no item yet.</summary>
        private sealed record StoredBestStars(BestStars Best, string? WriteLock);
    }
}
