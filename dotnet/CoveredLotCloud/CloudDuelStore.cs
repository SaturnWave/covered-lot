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
    /// The duels, the friend duels' codes and the players' duel records are Private custom items, which only a server reaches
    /// (<see cref="DuelItems"/>); a player's league record, which holds their name, is the Protected item the league keeps. A
    /// duel's state, searched keys and sent record are written in one batch, and so are a player's duel record and their row of
    /// the rating board: Cloud Save applies a custom item's batch whole or not at all. An item no call has written yet reads
    /// as nothing, whether Cloud Save answers 404 or an empty page, and a delete of what is gone is done.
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
            List<Item> items = await ItemsAsync(DuelItems.OfPlayer(player), new List<string> { DuelItems.PlayerRecordKey });
            return ItemIn(items, DuelItems.PlayerRecordKey) is Item record
                ? new Stored<DuelRecord>(DuelRecord.FromJson(ValueOf(record)), record.WriteLock)
                : new Stored<DuelRecord>(DuelRecord.New, null);
        }

        public async Task<Option<Stored<DuelRecord>>> TryWriteRecordAsync(string player, Stored<DuelRecord> read, DuelRecord changed)
        {
            var items = new List<SetItemBody> { BodyOf(DuelItems.PlayerRecordKey, changed.ToJson(), read.WriteLock) };
            if (changed.BoardRow != read.Value.BoardRow)
            {
                items.AddRange(BoardRow.KeysOf(changed.BoardRow).Select(key => new SetItemBody(key.Name, key.Value)));
            }

            Option<string> written = await TryWriteBatchAsync(DuelItems.OfPlayer(player), items, DuelItems.PlayerRecordKey);
            return written.TryGet(out string? writeLock) ? Option.Some(new Stored<DuelRecord>(changed, writeLock)) : Option.None<Stored<DuelRecord>>();
        }

        public Task DeleteRecordAsync(string player) => DeleteItemAsync(DuelItems.OfPlayer(player));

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
                new(DuelItems.DueKey, state.DueKey),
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
                new(DuelItems.DueKey, changed.DueKey),
            };
            if (sent.TryGet(out SentRecord? record))
            {
                items.Add(new SetItemBody(DuelItems.RecordKeyOf(record.Seat), record.Json));
            }

            Option<string> written = await TryWriteBatchAsync(DuelItems.Of(duel), items, DuelItems.StateKey);
            return written.TryGet(out string? newLock) ? Option.Some(new Stored<DuelState>(changed, newLock)) : Option.None<Stored<DuelState>>();
        }

        public Task DeleteSentRecordAsync(DuelId duel, DuelSeat seat) =>
            DeleteAsync(() => _client.CloudSaveData.DeletePrivateCustomItemAsync(
                _context, _context.ServiceToken, _context.ProjectId, DuelItems.Of(duel), DuelItems.RecordKeyOf(seat)));

        public Task DeleteDuelAsync(DuelId duel) => DeleteItemAsync(DuelItems.Of(duel));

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

        public Task DeleteCodeAsync(FriendCode code) => DeleteItemAsync(DuelItems.OfCode(code));

        public Task<IReadOnlyList<FoundDuel>> WaitingSinceAsync(DateTimeOffset from) =>
            FoundAsync(new FieldFilter(DuelItems.WaitingKey, from.ToUnixTimeSeconds(), FieldFilter.OpEnum.GE, asc: true));

        public Task<IReadOnlyList<FoundDuel>> DueAsync(DateTimeOffset now) =>
            FoundAsync(new FieldFilter(DuelItems.DueKey, now.ToUnixTimeSeconds(), FieldFilter.OpEnum.LE, asc: true));

        public Task<IReadOnlyList<RatedPlayer>> RatedUpToAsync(int rating, DateTimeOffset since, int most) =>
            RatedAsync(rating, FieldFilter.OpEnum.LE, since, most, lowestFirst: false);

        public Task<IReadOnlyList<RatedPlayer>> RatedAboveAsync(int rating, DateTimeOffset since, int most) =>
            RatedAsync(rating, FieldFilter.OpEnum.GT, since, most, lowestFirst: true);

        /// <summary>One query of the index on the filter's key, in the filter's order, which returns each duel's state with its write lock.</summary>
        private async Task<IReadOnlyList<FoundDuel>> FoundAsync(FieldFilter filter)
        {
            var query = new QueryIndexBody(new List<FieldFilter> { filter }, new List<string> { DuelItems.StateKey }, limit: DuelItems.MostFound);
            ApiResponse<QueryIndexResponse> response = await _client.CloudSaveData.QueryPrivateCustomDataAsync(
                _context, _context.ServiceToken, _context.ProjectId, query);
            var found = new List<FoundDuel>();
            foreach (QueryIndexResponseResultsInner result in response.Data.Results ?? new List<QueryIndexResponseResultsInner>())
            {
                Item? state = ItemIn(result.Data ?? new List<Item>(), DuelItems.StateKey);
                if (DuelItems.DuelOf(result.Id?.GetString() ?? string.Empty).TryGet(out DuelId? duel) && state is not null)
                {
                    found.Add(new FoundDuel(duel, new Stored<DuelState>(DuelState.FromJson(ValueOf(state)), state.WriteLock)));
                }
            }

            return found;
        }

        /// <summary>
        /// One query of the rating board's index, which holds each player's rating and then their last duel, so the query names
        /// both keys in that order. A player off the board has a rating below every other, <see cref="BoardRow.OffTheBoard"/>,
        /// so the highest first reach them only after every row of the board, and they are left out of the answer.
        /// </summary>
        private async Task<IReadOnlyList<RatedPlayer>> RatedAsync(int rating, FieldFilter.OpEnum compared, DateTimeOffset since, int most, bool lowestFirst)
        {
            var query = new QueryIndexBody(
                new List<FieldFilter>
                {
                    new(DuelItems.RatingKey, rating, compared, asc: lowestFirst),
                    new(DuelItems.LastDuelKey, since.ToUnixTimeSeconds(), FieldFilter.OpEnum.GE, asc: lowestFirst),
                },
                new List<string> { DuelItems.RatingKey, DuelItems.LastDuelKey, DuelItems.NameKey, DuelItems.SignKey },
                limit: most);
            ApiResponse<QueryIndexResponse> response = await _client.CloudSaveData.QueryPrivateCustomDataAsync(
                _context, _context.ServiceToken, _context.ProjectId, query);
            var found = new List<RatedPlayer>();
            foreach (QueryIndexResponseResultsInner result in response.Data.Results ?? new List<QueryIndexResponseResultsInner>())
            {
                var keys = new JObject((result.Data ?? new List<Item>()).Select(item => new JProperty(item.Key, ValueOf(item))));
                if (DuelItems.PlayerOf(result.Id?.GetString() ?? string.Empty).TryGet(out string? player) && BoardRow.Of(keys).TryGet(out BoardRow? row))
                {
                    found.Add(new RatedPlayer(player, row));
                }
            }

            return found;
        }

        /// <summary>
        /// Writes the values of the custom item in one batch, the locked key's under the lock its value carries, if any; that
        /// key's new lock, or None when another call wrote it first.
        /// </summary>
        private Task<Option<string>> TryWriteBatchAsync(string customId, List<SetItemBody> items, string lockedKey) =>
            TryWriteAsync(async () => LockOf(
                (await _client.CloudSaveData.SetPrivateCustomItemBatchAsync(
                    _context, _context.ServiceToken, _context.ProjectId, customId, new SetItemBatchBody(items))).Data,
                lockedKey));

        /// <summary>Deletes the custom item, every key of it.</summary>
        private Task DeleteItemAsync(string customId) =>
            DeleteAsync(() => _client.CloudSaveData.DeletePrivateCustomItemsAsync(_context, _context.ServiceToken, _context.ProjectId, customId));

        private static async Task DeleteAsync(Func<Task> delete)
        {
            try
            {
                await delete();
            }
            catch (ApiException gone) when (gone.Response?.StatusCode == HttpStatusCode.NotFound)
            {
                // Nothing to do: what the delete is for is gone already. Every other refusal still throws.
            }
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
