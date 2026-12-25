using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using Unity.Services.CloudCode.Shared;
using Unity.Services.CloudSave.Model;

namespace CoveredLotCloud
{
    /// <summary>What the module's stores do alike with Cloud Save's items: find one among those read, take its value, and write one under its lock.</summary>
    internal static class StoredItems
    {
        /// <summary>The items that a read gave; none when the answer holds no list.</summary>
        public static List<Item> ItemsOf(ApiResponse<GetItemsResponse> response) => response.Data.Results ?? new List<Item>();

        /// <summary>The item under the key; null when there is none.</summary>
        public static Item? ItemIn(IEnumerable<Item> items, string key) =>
            items.SingleOrDefault(item => string.Equals(item.Key, key, StringComparison.Ordinal));

        public static JToken ValueOf(Item item) => JToken.FromObject(item.Value);

        /// <summary>The write of the value under the key, carrying the lock it was read with; unconditional when there was none.</summary>
        public static SetItemBody BodyOf(string key, JObject value, string? writeLock) =>
            writeLock is null ? new SetItemBody(key, value) : new SetItemBody(key, value, writeLock);

        /// <summary>Runs the write; false when Cloud Save refused it for its lock, because another call wrote the value first.</summary>
        public static async Task<bool> TryWriteAsync(Func<Task> write)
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
