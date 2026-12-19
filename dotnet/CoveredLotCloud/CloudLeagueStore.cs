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
    /// The league's store in Unity's Cloud Save, read and written with the call's service token (docs/league-server.md), for
    /// a player's call and for the schedule's.
    /// A player's league record is a Protected item beside their daily record, which only a server writes; the periods'
    /// join counts and the groups are Private custom items, which only a server reaches (<see cref="LeagueItems"/>).
    /// A custom item no call has written yet holds nothing. Cloud Save's references list 404 among the reads' answers
    /// without saying when it comes, and its command line reads such an item as an empty page, so either answer reads as
    /// nothing here. They list no 404 for a delete either, but Cloud Save answers a delete of a key that is gone with 404
    /// (the live check, 2026-12-19), so a delete of a key or of a whole item answered with 404 counts as done: what it
    /// deletes is gone.
    /// </summary>
    public sealed class CloudLeagueStore : ILeagueStore
    {
        private readonly IGameApiClient _client;
        private readonly IExecutionContext _context;

        public CloudLeagueStore(IGameApiClient client, IExecutionContext context)
        {
            _client = client;
            _context = context;
        }

        public async Task<LeaguePlayer> PlayerAsync(string player)
        {
            ApiResponse<GetItemsResponse> response = await _client.CloudSaveData.GetProtectedItemsAsync(
                _context, _context.ServiceToken, _context.ProjectId, player, new List<string> { LeagueRecord.Key, PlayerDaily.Key });
            List<Item> items = response.Data.Results ?? new List<Item>();
            Item? record = ItemIn(items, LeagueRecord.Key);
            Item? daily = ItemIn(items, PlayerDaily.Key);
            return new LeaguePlayer(
                record is null
                    ? new Stored<LeagueRecord>(LeagueRecord.None, null)
                    : new Stored<LeagueRecord>(LeagueRecord.FromJson(ValueOf(record)), record.WriteLock),
                daily is null ? PlayerDaily.None : PlayerDaily.FromJson(ValueOf(daily)));
        }

        public Task<bool> TryWritePlayerAsync(string player, Stored<LeagueRecord> read, LeagueRecord changed)
        {
            SetItemBody body = BodyOf(LeagueRecord.Key, changed.ToJson(), read.WriteLock);
            return TryWriteAsync(() => _client.CloudSaveData.SetProtectedItemAsync(_context, _context.ServiceToken, _context.ProjectId, player, body));
        }

        public async Task<JoinParts> JoinPartsAsync(LeaguePeriod period)
        {
            Page page = await PageAsync(LeagueItems.OfPeriod(period), JoinParts.Keys.ToList());
            return new JoinParts(PartNumber.All.Select(part => PartIn(page, JoinParts.KeyOf(part))).ToList());
        }

        public Task<bool> TryWriteJoinPartAsync(LeaguePeriod period, PartNumber part, Stored<JoinPart> read, JoinPart changed)
        {
            SetItemBody body = BodyOf(JoinParts.KeyOf(part), changed.ToJson(), read.WriteLock);
            return TryWriteAsync(() => _client.CloudSaveData.SetPrivateCustomItemAsync(
                _context, _context.ServiceToken, _context.ProjectId, LeagueItems.OfPeriod(period), body));
        }

        /// <summary>Every member's entry, a page of 20 at a time in the order of their keys, each page after the last key of the one before.</summary>
        public async Task<IReadOnlyList<LeagueMember>> MembersAsync(LeagueGroup group)
        {
            string customId = LeagueItems.OfGroup(group);
            var members = new List<LeagueMember>();
            Page page = await PageAsync(customId);
            members.AddRange(page.Items.Select(MemberOf));
            while (page.Continues)
            {
                page = await PageAsync(customId, page.LastKey);
                members.AddRange(page.Items.Select(MemberOf));
            }

            return members;
        }

        public async Task<Option<LeagueEntry>> EntryAsync(LeagueGroup group, string player)
        {
            Page page = await PageAsync(LeagueItems.OfGroup(group), new List<string> { player });
            Item? entry = ItemIn(page.Items, player);
            return entry is null ? Option.None<LeagueEntry>() : Option.Some(LeagueEntry.FromJson(ValueOf(entry)));
        }

        public Task WriteEntryAsync(LeagueGroup group, string player, LeagueEntry entry) =>
            _client.CloudSaveData.SetPrivateCustomItemAsync(
                _context, _context.ServiceToken, _context.ProjectId, LeagueItems.OfGroup(group), new SetItemBody(player, entry.ToJson()));

        public Task DeleteEntryAsync(LeagueGroup group, string player) =>
            DeleteAsync(context => _client.CloudSaveData.DeletePrivateCustomItemAsync(context, context.ServiceToken, context.ProjectId, LeagueItems.OfGroup(group), player));

        public Task DeleteGroupAsync(LeagueGroup group) =>
            DeleteAsync(context => _client.CloudSaveData.DeletePrivateCustomItemsAsync(context, context.ServiceToken, context.ProjectId, LeagueItems.OfGroup(group)));

        public async Task<CloseMark> CloseMarkAsync(LeaguePeriod period)
        {
            Page page = await PageAsync(LeagueItems.OfPeriod(period), new List<string> { CloseMark.Key });
            Item? mark = ItemIn(page.Items, CloseMark.Key);
            return mark is null ? CloseMark.First : CloseMark.FromJson(ValueOf(mark));
        }

        public Task WriteCloseMarkAsync(LeaguePeriod period, CloseMark mark) =>
            _client.CloudSaveData.SetPrivateCustomItemAsync(
                _context, _context.ServiceToken, _context.ProjectId, LeagueItems.OfPeriod(period), new SetItemBody(CloseMark.Key, mark.ToJson()));

        public Task DeleteJoinCountAsync(LeaguePeriod period) =>
            DeleteAsync(context => _client.CloudSaveData.DeletePrivateCustomItemsAsync(context, context.ServiceToken, context.ProjectId, LeagueItems.OfPeriod(period)));

        /// <summary>The custom item's values under the keys, in one read of a page, which holds 20.</summary>
        private Task<Page> PageAsync(string customId, List<string> keys) =>
            ReadAsync(context => _client.CloudSaveData.GetPrivateCustomItemsAsync(context, context.ServiceToken, context.ProjectId, customId, keys));

        /// <summary>The custom item's first page of values, in the order of their keys.</summary>
        private Task<Page> PageAsync(string customId) =>
            ReadAsync(context => _client.CloudSaveData.GetPrivateCustomItemsAsync(context, context.ServiceToken, context.ProjectId, customId));

        /// <summary>The custom item's page of values after the key given, in the order of their keys.</summary>
        private Task<Page> PageAsync(string customId, string afterKey) =>
            ReadAsync(context => _client.CloudSaveData.GetPrivateCustomItemsAsync(context, context.ServiceToken, context.ProjectId, customId, after: afterKey));

        /// <summary>Runs the read of a custom item's page; an item no call has written yet reads as a page with nothing on it.</summary>
        private async Task<Page> ReadAsync(Func<IExecutionContext, Task<ApiResponse<GetItemsResponse>>> read)
        {
            try
            {
                ApiResponse<GetItemsResponse> response = await read(_context);
                return new Page(response.Data.Results ?? new List<Item>(), !string.IsNullOrEmpty(response.Data.Links?.Next));
            }
            catch (ApiException missing) when (missing.Response?.StatusCode == HttpStatusCode.NotFound)
            {
                return new Page(new List<Item>(), false);
            }
        }

        private static Stored<JoinPart> PartIn(Page page, string key)
        {
            Item? item = ItemIn(page.Items, key);
            return item is null ? new Stored<JoinPart>(JoinPart.Zero, null) : new Stored<JoinPart>(JoinPart.FromJson(ValueOf(item)), item.WriteLock);
        }

        private static LeagueMember MemberOf(Item item) => new(item.Key, LeagueEntry.FromJson(ValueOf(item)));

        /// <summary>The item under the key; null when there is none.</summary>
        private static Item? ItemIn(IEnumerable<Item> items, string key) =>
            items.SingleOrDefault(item => string.Equals(item.Key, key, StringComparison.Ordinal));

        private static JToken ValueOf(Item item) => JToken.FromObject(item.Value);

        /// <summary>The write of the value under the key, carrying the lock it was read with; unconditional when there was none.</summary>
        private static SetItemBody BodyOf(string key, JObject value, string? writeLock) =>
            writeLock is null ? new SetItemBody(key, value) : new SetItemBody(key, value, writeLock);

        /// <summary>Runs the delete of a key or of a whole item; one that Cloud Save answers with 404 is done, as what it deletes is gone.</summary>
        private async Task DeleteAsync(Func<IExecutionContext, Task> delete)
        {
            try
            {
                await delete(_context);
            }
            catch (ApiException gone) when (gone.Response?.StatusCode == HttpStatusCode.NotFound)
            {
                // Nothing is left to do: the key or the item is gone, as the delete asks. Every other refusal still throws.
            }
        }

        /// <summary>Runs the write; false when Cloud Save refused it for its lock, because another call wrote the value first.</summary>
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

        /// <summary>
        /// A page of a custom item's values, and whether Cloud Save linked a next one. The reads go on while a page links
        /// a next one and holds values: Cloud Save's references do not say whether the last page links none or an empty one.
        /// </summary>
        private sealed record Page(List<Item> Items, bool LinksNext)
        {
            public bool Continues => LinksNext && Items.Count > 0;

            public string LastKey => Items[Items.Count - 1].Key;
        }
    }
}
