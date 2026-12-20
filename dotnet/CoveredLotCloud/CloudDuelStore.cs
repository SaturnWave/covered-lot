using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using CoveredLot.Core.Online;
using Newtonsoft.Json.Linq;
using PuzzleCore;
using Unity.Services.CloudCode.Apis;
using Unity.Services.CloudCode.Core;
using Unity.Services.CloudCode.Shared;
using Unity.Services.CloudSave.Model;

namespace CoveredLotCloud
{
    /// <summary>
    /// The duels' store in Unity's Cloud Save, read and written with the call's service token (docs/duel-server.md section 1).
    /// A player's duel record is a Private item, which only a server reaches; their league record, which holds their name,
    /// is the Protected item the league keeps. Each duel is a Private custom item (<see cref="DuelItems"/>), whose state,
    /// waiting key and sent record are written in one batch, which Cloud Save applies whole or not at all; each friend
    /// duel's code is a Private custom item that names its duel. An item no call has written yet reads as nothing, whether
    /// Cloud Save answers 404 or an empty page.
    /// </summary>
    public sealed class CloudDuelStore : IDuelStore
    {
        private readonly IGameApiClient _client;
        private readonly IExecutionContext _context;

        public CloudDuelStore(IGameApiClient client, IExecutionContext context)
        {
            _client = client;
            _context = context;
        }

        public async Task<Stored<DuelRecord>> RecordAsync(string player)
        {
            ApiResponse<GetItemsResponse> response = await _client.CloudSaveData.GetPrivateItemsAsync(
                _context, _context.ServiceToken, _context.ProjectId, player, new List<string> { DuelRecord.Key });
            Item? record = ItemIn(response.Data.Results ?? new List<Item>(), DuelRecord.Key);
            return record is null
                ? new Stored<DuelRecord>(DuelRecord.New, null)
                : new Stored<DuelRecord>(DuelRecord.FromJson(ValueOf(record)), record.WriteLock);
        }

        public async Task<Option<Stored<DuelRecord>>> TryWriteRecordAsync(string player, Stored<DuelRecord> read, DuelRecord changed)
        {
            SetItemBody body = BodyOf(DuelRecord.Key, changed.ToJson(), read.WriteLock);
            Option<string> written = await TryWriteAsync(async () =>
                (await _client.CloudSaveData.SetPrivateItemAsync(_context, _context.ServiceToken, _context.ProjectId, player, body)).Data.WriteLock);
            return written.TryGet(out string? writeLock) ? Option.Some(new Stored<DuelRecord>(changed, writeLock)) : Option.None<Stored<DuelRecord>>();
        }

        public async Task<Stored<LeagueRecord>> LeagueRecordAsync(string player)
        {
            ApiResponse<GetItemsResponse> response = await _client.CloudSaveData.GetProtectedItemsAsync(
                _context, _context.ServiceToken, _context.ProjectId, player, new List<string> { LeagueRecord.Key });
            Item? record = ItemIn(response.Data.Results ?? new List<Item>(), LeagueRecord.Key);
            return record is null
                ? new Stored<LeagueRecord>(LeagueRecord.None, null)
                : new Stored<LeagueRecord>(LeagueRecord.FromJson(ValueOf(record)), record.WriteLock);
        }

        public async Task<bool> TryWriteLeagueRecordAsync(string player, Stored<LeagueRecord> read, LeagueRecord changed)
        {
            SetItemBody body = BodyOf(LeagueRecord.Key, changed.ToJson(), read.WriteLock);
            Option<string> written = await TryWriteAsync(async () =>
                (await _client.CloudSaveData.SetProtectedItemAsync(_context, _context.ServiceToken, _context.ProjectId, player, body)).Data.WriteLock);
            return written.HasValue;
        }

        public async Task<Option<StoredDuel>> DuelAsync(DuelId duel)
        {
            var keys = new List<string> { DuelItems.StateKey, DuelItems.BoardKey, DuelItems.FirstRecordKey, DuelItems.SecondRecordKey };
            List<Item> items = await ItemsAsync(DuelItems.Of(duel), keys);
            Item? state = ItemIn(items, DuelItems.StateKey);
            if (state is null)
            {
                return Option.None<StoredDuel>();
            }

            Item board = ItemIn(items, DuelItems.BoardKey)
                ?? throw new InvalidOperationException("A duel's item holds its state without its board, which the batch that opens it writes together.");
            return Option.Some(new StoredDuel(
                duel,
                new Stored<DuelState>(DuelState.FromJson(ValueOf(state)), state.WriteLock),
                PoolBoard.FromJson(ValueOf(board)),
                TextIn(items, DuelItems.FirstRecordKey),
                TextIn(items, DuelItems.SecondRecordKey)));
        }

        public async Task<Stored<DuelState>> CreateDuelAsync(DuelId duel, DuelState state, PoolBoard board)
        {
            var body = new SetItemBatchBody(new List<SetItemBody>
            {
                new(DuelItems.StateKey, state.ToJson()),
                new(DuelItems.BoardKey, board.ToJson()),
                new(DuelItems.WaitingKey, state.WaitingKey),
            });
            ApiResponse<SetItemBatchResponse> response = await _client.CloudSaveData.SetPrivateCustomItemBatchAsync(
                _context, _context.ServiceToken, _context.ProjectId, DuelItems.Of(duel), body);
            return new Stored<DuelState>(state, LockOf(response.Data, DuelItems.StateKey));
        }

        public async Task<Option<Stored<DuelState>>> TryWriteDuelAsync(DuelId duel, Stored<DuelState> read, DuelState changed, Option<SentRecord> sent)
        {
            string writeLock = read.WriteLock ?? throw new ArgumentException("A duel's state is written under the lock it was read with.", nameof(read));
            var items = new List<SetItemBody>
            {
                new(DuelItems.StateKey, changed.ToJson(), writeLock),
                new(DuelItems.WaitingKey, changed.WaitingKey),
            };
            if (sent.TryGet(out SentRecord? record))
            {
                items.Add(new SetItemBody(DuelItems.RecordKeyOf(record.Seat), record.Json));
            }

            Option<string> written = await TryWriteAsync(async () => LockOf(
                (await _client.CloudSaveData.SetPrivateCustomItemBatchAsync(
                    _context, _context.ServiceToken, _context.ProjectId, DuelItems.Of(duel), new SetItemBatchBody(items))).Data,
                DuelItems.StateKey));
            return written.TryGet(out string? newLock) ? Option.Some(new Stored<DuelState>(changed, newLock)) : Option.None<Stored<DuelState>>();
        }

        public async Task<Option<DuelId>> DuelOfCodeAsync(FriendCode code)
        {
            List<Item> items = await ItemsAsync(DuelItems.OfCode(code), new List<string> { DuelItems.CodeDuelKey });
            return ItemIn(items, DuelItems.CodeDuelKey) is Item item
                ? Option.Some(FriendCodeDuel.FromJson(ValueOf(item)).Duel)
                : Option.None<DuelId>();
        }

        public async Task WriteCodeAsync(FriendCode code, DuelId duel) =>
            await _client.CloudSaveData.SetPrivateCustomItemAsync(
                _context, _context.ServiceToken, _context.ProjectId, DuelItems.OfCode(code),
                new SetItemBody(DuelItems.CodeDuelKey, new FriendCodeDuel(duel).ToJson()));

        /// <summary>One query of the index on the waiting key, the oldest first, which returns each duel's state with its write lock.</summary>
        public async Task<IReadOnlyList<WaitingDuel>> WaitingSinceAsync(DateTimeOffset from)
        {
            var query = new QueryIndexBody(
                new List<FieldFilter> { new(DuelItems.WaitingKey, from.ToUnixTimeSeconds(), FieldFilter.OpEnum.GE, asc: true) },
                new List<string> { DuelItems.StateKey },
                limit: DuelItems.MostWaitingRead);
            ApiResponse<QueryIndexResponse> response = await _client.CloudSaveData.QueryPrivateCustomDataAsync(
                _context, _context.ServiceToken, _context.ProjectId, query);
            var waiting = new List<WaitingDuel>();
            foreach (QueryIndexResponseResultsInner result in response.Data.Results ?? new List<QueryIndexResponseResultsInner>())
            {
                Item? state = ItemIn(result.Data ?? new List<Item>(), DuelItems.StateKey);
                if (DuelItems.DuelOf(result.Id?.GetString() ?? string.Empty).TryGet(out DuelId? duel) && state is not null)
                {
                    waiting.Add(new WaitingDuel(duel, new Stored<DuelState>(DuelState.FromJson(ValueOf(state)), state.WriteLock)));
                }
            }

            return waiting;
        }

        private async Task<List<Item>> ItemsAsync(string customId, List<string> keys)
        {
            try
            {
                ApiResponse<GetItemsResponse> response = await _client.CloudSaveData.GetPrivateCustomItemsAsync(
                    _context, _context.ServiceToken, _context.ProjectId, customId, keys);
                return response.Data.Results ?? new List<Item>();
            }
            catch (ApiException missing) when (missing.Response?.StatusCode == HttpStatusCode.NotFound)
            {
                return new List<Item>();
            }
        }

        /// <summary>The item under the key; null when there is none.</summary>
        private static Item? ItemIn(IEnumerable<Item> items, string key) =>
            items.SingleOrDefault(item => string.Equals(item.Key, key, StringComparison.Ordinal));

        /// <summary>The text stored under the key; None when there is none.</summary>
        private static Option<string> TextIn(IEnumerable<Item> items, string key) =>
            ItemIn(items, key) is Item item
                ? Option.Some(ValueOf(item) is JValue { Type: JTokenType.String, Value: string text }
                    ? text
                    : throw new FormatException("A duel's item holds a sent record that is no text."))
                : Option.None<string>();

        private static JToken ValueOf(Item item) => JToken.FromObject(item.Value);

        /// <summary>The write of the value under the key, carrying the lock it was read with; unconditional when there was none.</summary>
        private static SetItemBody BodyOf(string key, JObject value, string? writeLock) =>
            writeLock is null ? new SetItemBody(key, value) : new SetItemBody(key, value, writeLock);

        /// <summary>The lock a batch gave the key's new value.</summary>
        private static string LockOf(SetItemBatchResponse written, string key) =>
            (written.Results ?? new List<SetItemBatchResponseResultsInner>()).SingleOrDefault(result => string.Equals(result.Key, key, StringComparison.Ordinal))?.WriteLock
            ?? throw new InvalidOperationException("Cloud Save's answer to a batch gave no lock for the key " + key + ".");

        /// <summary>Runs the write; the new lock, or None when Cloud Save refused it for its lock, because another call wrote the value first.</summary>
        private static async Task<Option<string>> TryWriteAsync(Func<Task<string>> write)
        {
            try
            {
                return Option.Some(await write());
            }
            catch (ApiException conflict) when (conflict.Response?.StatusCode == HttpStatusCode.Conflict)
            {
                return Option.None<string>();
            }
        }
    }
}
