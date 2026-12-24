using System;
using System.Collections.Generic;
using System.Net;
using System.Threading.Tasks;
using Unity.Services.CloudCode.Shared;
using Unity.Services.CloudSave.Model;

namespace CoveredLotCloud
{
    /// <summary>What Cloud Save's 404 to a call on a custom item means to the module's stores: there is nothing there. Every other refusal still throws.</summary>
    internal static class CustomItems
    {
        /// <summary>Runs the read of a page of an item's keys; an item no call has written yet holds none, whether Cloud Save answers 404 or an empty page.</summary>
        public static async Task<List<Item>> ReadAsync(Func<Task<ApiResponse<GetItemsResponse>>> read)
        {
            try
            {
                ApiResponse<GetItemsResponse> response = await read();
                return response.Data.Results ?? new List<Item>();
            }
            catch (ApiException missing) when (missing.Response?.StatusCode == HttpStatusCode.NotFound)
            {
                return new List<Item>();
            }
        }

        /// <summary>Runs the delete of a key or of a whole item; one answered with 404 is done, since what it deletes is gone.</summary>
        public static async Task DeleteAsync(Func<Task> delete)
        {
            try
            {
                await delete();
            }
            catch (ApiException gone) when (gone.Response?.StatusCode == HttpStatusCode.NotFound)
            {
                // Nothing is left to do.
            }
        }
    }
}
