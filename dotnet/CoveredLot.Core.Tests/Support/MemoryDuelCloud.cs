using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using CoveredLot.Core.Online;
using CoveredLotCloud;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using PuzzleCore;

namespace CoveredLot.Core.Tests.Support
{
    /// <summary>
    /// Cloud Save as the duels use it, kept in memory: each player's duel record, with its row of the rating board, and league
    /// record, the duels' items and the friend duels' codes, every player's calls sharing them. Each write gives the value a
    /// new write lock; a write that carries another lock than the value's is refused, and one that carries none is
    /// unconditional, as in Cloud Save. Every value comes back as Cloud Save may give it, a whole number without its ".0". A
    /// duel's batch is taken whole or not at all, the waiting and the due search read the items' keys as their indexes do, and
    /// the rating board's searches read the rows in the order of its index. A test can have another call write between a
    /// call's read and its write, have each call take time, have calls made at once take turns, have the due index lag behind
    /// every write, and read the calls' reads and writes in order.
    /// </summary>
    internal sealed class MemoryDuelCloud : IDuelStore
    {
        private readonly Dictionary<string, Stored<DuelRecord>> _records = new(StringComparer.Ordinal);
        private readonly Dictionary<string, Stored<LeagueRecord>> _leagueRecords = new(StringComparer.Ordinal);
        private readonly Dictionary<DuelId, DuelItem> _duels = new();
        private readonly Dictionary<FriendCode, JToken> _codes = new();
        private readonly Queue<Action> _beforeRecordWrites = new();
        private readonly Queue<Action> _beforeLeagueRecordWrites = new();
        private readonly Queue<Action> _beforeDuelWrites = new();
        private readonly List<string> _calls = new();
        private int _locksGiven;
        private Action _eachCall = () => { };
        private IReadOnlyDictionary<DuelId, DuelItem>? _laggingIndex;

        /// <summary>
        /// Every read and write the calls made, in order: "read record p1", "write record p1", "delete record p1",
        /// "read league p1", "write league p1", "read duel {id}", "create duel {id}", "write duel {id}", "delete duel {id}",
        /// "delete sent {id} first", "read code {code}", "write code {code}", "delete code {code}",
        /// "search waiting {Unix seconds}", "search due {Unix seconds}", "search rated up to {rating} since {Unix seconds} most {n}",
        /// "search rated above {rating} since {Unix seconds} most {n}".
        /// </summary>
        public IReadOnlyList<string> Calls => _calls;

        /// <summary>When the answers come: at once, until the test has the calls take turns.</summary>
        public CallTurns Turns { get; } = new();

        /// <summary>The duels that have an item, in the order of their ids.</summary>
        public IReadOnlyList<DuelId> Duels => _duels.Keys.OrderBy(duel => duel.Hex, StringComparer.Ordinal).ToList();

        /// <summary>The player's duel record; <see cref="DuelRecord.New"/> when they have none.</summary>
        public DuelRecord RecordOf(string player) =>
            _records.TryGetValue(player, out Stored<DuelRecord>? record) ? record.Value : DuelRecord.New;

        /// <summary>Whether the player has a duel record.</summary>
        public bool HasRecord(string player) => _records.ContainsKey(player);

        /// <summary>The player's league record; <see cref="LeagueRecord.None"/> when they have none.</summary>
        public LeagueRecord LeagueRecordOf(string player) =>
            _leagueRecords.TryGetValue(player, out Stored<LeagueRecord>? record) ? record.Value : LeagueRecord.None;

        /// <summary>The duel's stored state. Fails the test when the duel has no item.</summary>
        public DuelState StateOf(DuelId duel) => ItemOf(duel).State.Value;

        /// <summary>The duel's stored board. Fails the test when the duel has no item.</summary>
        public PoolBoard BoardOf(DuelId duel) => ItemOf(duel).Board;

        /// <summary>The duel's stored waiting key. Fails the test when the duel has no item.</summary>
        public long WaitingKeyOf(DuelId duel) => ItemOf(duel).Waiting;

        /// <summary>The duel's stored due key. Fails the test when the duel has no item.</summary>
        public long DueKeyOf(DuelId duel) => ItemOf(duel).Due;

        /// <summary>Whether a friend duel's code leads to a duel.</summary>
        public bool HasCode(FriendCode code) => _codes.ContainsKey(code);

        /// <summary>The record the seat sent, as the duel's item keeps it; None before it sent one.</summary>
        public Option<string> SentRecordOf(DuelId duel, DuelSeat seat) => ItemOf(duel).RecordOf(seat);

        /// <summary>Has each call do this as well from now on, after it is counted: a test's clock moving on, say.</summary>
        public void OnEachCall(Action call) => _eachCall = call;

        /// <summary>Has another call write, once, right before the next write of any player's duel record.</summary>
        public void BeforeNextRecordWrite(Action write) => _beforeRecordWrites.Enqueue(write);

        /// <summary>Has another call write, once, right before the next write of any player's league record.</summary>
        public void BeforeNextLeagueRecordWrite(Action write) => _beforeLeagueRecordWrites.Enqueue(write);

        /// <summary>Has another call write, once, right before the next write of any duel's state.</summary>
        public void BeforeNextDuelWrite(Action write) => _beforeDuelWrites.Enqueue(write);

        /// <summary>Another call's change of the player's duel record.</summary>
        public void ChangeRecord(string player, Func<DuelRecord, DuelRecord> change) => _records[player] = Stamped(change(RecordOf(player)));

        /// <summary>Another call's write of the player's league record.</summary>
        public void WriteLeagueRecord(string player, LeagueRecord record) => _leagueRecords[player] = Stamped(record);

        /// <summary>Has the due search find the duels as they are now from now on, whatever the calls write or delete after it.</summary>
        public void LeaveDueIndexBehind() => _laggingIndex = new Dictionary<DuelId, DuelItem>(_duels);

        /// <summary>The duel's due key set by hand, as for a duel written before the key was: its state stays as it is.</summary>
        public void SetDueKey(DuelId duel, DateTimeOffset due) => _duels[duel] = ItemOf(duel) with { Due = due.ToUnixTimeSeconds() };

        /// <summary>Another call's change of the duel's state, with its searched keys.</summary>
        public void ChangeDuel(DuelId duel, Func<DuelState, DuelState> change)
        {
            DuelItem item = ItemOf(duel);
            DuelState changed = change(item.State.Value);
            _duels[duel] = item with { State = Stamped(changed), Waiting = changed.WaitingKey, Due = changed.DueKey };
        }

        /// <summary>Another call's new duel, as its batch writes it.</summary>
        public void WriteDuel(DuelId duel, DuelState state, PoolBoard board) =>
            _duels[duel] = new DuelItem(Stamped(state), board, state.WaitingKey, state.DueKey, Option.None<string>(), Option.None<string>());

        /// <summary>Another call's write of a friend duel's code.</summary>
        public void WriteCode(FriendCode code, DuelId duel) => _codes[code] = new FriendCodeDuel(duel).ToJson();

        /// <summary>The duel's item gone, as the cleanup deletes it.</summary>
        public void DeleteDuel(DuelId duel) => _duels.Remove(duel);

        public Task<Stored<DuelRecord>> RecordAsync(string player)
        {
            Call("read record " + player);
            return Turns.AnswerAsync(_records.TryGetValue(player, out Stored<DuelRecord>? stored) ? stored : new Stored<DuelRecord>(DuelRecord.New, null));
        }

        public Task<Option<Stored<DuelRecord>>> TryWriteRecordAsync(string player, Stored<DuelRecord> read, DuelRecord changed)
        {
            if (_beforeRecordWrites.Count > 0)
            {
                _beforeRecordWrites.Dequeue()();
            }

            Call("write record " + player);
            string? current = _records.TryGetValue(player, out Stored<DuelRecord>? stored) ? stored.WriteLock : null;
            if (!Takes(read.WriteLock, current))
            {
                return Turns.AnswerAsync(Option.None<Stored<DuelRecord>>());
            }

            Stored<DuelRecord> written = Stamped(DuelRecord.FromJson(GivenBack(changed.ToJson())));
            _records[player] = written;
            return Turns.AnswerAsync(Option.Some(written));
        }

        public Task DeleteRecordAsync(string player)
        {
            Call("delete record " + player);
            _records.Remove(player);
            return Turns.AnswerAsync();
        }

        public Task<Stored<LeagueRecord>> LeagueRecordAsync(string player)
        {
            Call("read league " + player);
            return Turns.AnswerAsync(_leagueRecords.TryGetValue(player, out Stored<LeagueRecord>? stored)
                ? stored
                : new Stored<LeagueRecord>(LeagueRecord.None, null));
        }

        public Task<bool> TryWriteLeagueRecordAsync(string player, Stored<LeagueRecord> read, LeagueRecord changed)
        {
            if (_beforeLeagueRecordWrites.Count > 0)
            {
                _beforeLeagueRecordWrites.Dequeue()();
            }

            Call("write league " + player);
            string? current = _leagueRecords.TryGetValue(player, out Stored<LeagueRecord>? stored) ? stored.WriteLock : null;
            if (!Takes(read.WriteLock, current))
            {
                return Turns.AnswerAsync(false);
            }

            _leagueRecords[player] = Stamped(LeagueRecord.FromJson(changed.ToJson()));
            return Turns.AnswerAsync(true);
        }

        public Task<Option<StoredDuel>> DuelAsync(DuelId duel)
        {
            Call("read duel " + duel.Hex);
            return Turns.AnswerAsync(_duels.TryGetValue(duel, out DuelItem? item)
                ? Option.Some(new StoredDuel(duel, item.State, item.Board, item.First, item.Second))
                : Option.None<StoredDuel>());
        }

        public Task<Stored<DuelState>> CreateDuelAsync(DuelId duel, DuelState state, PoolBoard board)
        {
            Call("create duel " + duel.Hex);
            if (_duels.ContainsKey(duel))
            {
                throw new InvalidOperationException("A new duel's id is another duel's: " + duel.Hex + ".");
            }

            Stored<DuelState> written = Stamped(DuelState.FromJson(GivenBack(state.ToJson())));
            _duels[duel] = new DuelItem(
                written, PoolBoard.FromJson(GivenBack(board.ToJson())), state.WaitingKey, state.DueKey, Option.None<string>(), Option.None<string>());
            return Turns.AnswerAsync(written);
        }

        public Task<Option<Stored<DuelState>>> TryWriteDuelAsync(DuelId duel, Stored<DuelState> read, DuelState changed, Option<SentRecord> sent)
        {
            if (_beforeDuelWrites.Count > 0)
            {
                _beforeDuelWrites.Dequeue()();
            }

            Call("write duel " + duel.Hex);
            if (read.WriteLock is null)
            {
                throw new InvalidOperationException("A duel's state is written under the lock it was read with.");
            }

            if (!_duels.TryGetValue(duel, out DuelItem? item) || !Takes(read.WriteLock, item.State.WriteLock))
            {
                return Turns.AnswerAsync(Option.None<Stored<DuelState>>());
            }

            Stored<DuelState> written = Stamped(DuelState.FromJson(GivenBack(changed.ToJson())));
            DuelItem changedItem = item with { State = written, Waiting = changed.WaitingKey, Due = changed.DueKey };
            if (sent.TryGet(out SentRecord? record))
            {
                changedItem = record.Seat == DuelSeat.First
                    ? changedItem with { First = Option.Some(record.Json) }
                    : changedItem with { Second = Option.Some(record.Json) };
            }

            _duels[duel] = changedItem;
            return Turns.AnswerAsync(Option.Some(written));
        }

        public Task DeleteSentRecordAsync(DuelId duel, DuelSeat seat)
        {
            Call("delete sent " + duel.Hex + " " + DuelAnswerJson.NameOf(seat));
            if (_duels.TryGetValue(duel, out DuelItem? item))
            {
                _duels[duel] = seat == DuelSeat.First ? item with { First = Option.None<string>() } : item with { Second = Option.None<string>() };
            }

            return Turns.AnswerAsync();
        }

        public Task DeleteDuelAsync(DuelId duel)
        {
            Call("delete duel " + duel.Hex);
            _duels.Remove(duel);
            return Turns.AnswerAsync();
        }

        public Task<Option<DuelId>> DuelOfCodeAsync(FriendCode code)
        {
            Call("read code " + code.Text);
            return Turns.AnswerAsync(_codes.TryGetValue(code, out JToken? stored)
                ? Option.Some(FriendCodeDuel.FromJson(GivenBack(stored)).Duel)
                : Option.None<DuelId>());
        }

        public Task WriteCodeAsync(FriendCode code, DuelId duel)
        {
            Call("write code " + code.Text);
            WriteCode(code, duel);
            return Turns.AnswerAsync();
        }

        public Task DeleteCodeAsync(FriendCode code)
        {
            Call("delete code " + code.Text);
            _codes.Remove(code);
            return Turns.AnswerAsync();
        }

        public Task<IReadOnlyList<FoundDuel>> WaitingSinceAsync(DateTimeOffset from)
        {
            long since = from.ToUnixTimeSeconds();
            Call("search waiting " + since.ToString(CultureInfo.InvariantCulture));
            return Turns.AnswerAsync(Found(_duels.Where(pair => pair.Value.Waiting >= since), item => item.Waiting));
        }

        public Task<IReadOnlyList<FoundDuel>> DueAsync(DateTimeOffset now)
        {
            long moment = now.ToUnixTimeSeconds();
            Call("search due " + moment.ToString(CultureInfo.InvariantCulture));
            return Turns.AnswerAsync(Found((_laggingIndex ?? _duels).Where(pair => pair.Value.Due <= moment), item => item.Due));
        }

        public Task<IReadOnlyList<RatedPlayer>> RatedUpToAsync(int rating, DateTimeOffset since, int most)
        {
            Call("search rated up to " + SearchText(rating, since, most));
            IReadOnlyList<RatedPlayer> found = RatedSince(since)
                .Where(player => player.Row.Rating <= rating)
                .OrderByDescending(player => player.Row.Rating)
                .ThenByDescending(player => player.Row.LastDuel)
                .ThenBy(player => player.Player, StringComparer.Ordinal)
                .Take(most)
                .ToList();
            return Turns.AnswerAsync(found);
        }

        public Task<IReadOnlyList<RatedPlayer>> RatedAboveAsync(int rating, DateTimeOffset since, int most)
        {
            Call("search rated above " + SearchText(rating, since, most));
            IReadOnlyList<RatedPlayer> found = RatedSince(since)
                .Where(player => player.Row.Rating > rating)
                .OrderBy(player => player.Row.Rating)
                .ThenBy(player => player.Row.LastDuel)
                .ThenBy(player => player.Player, StringComparer.Ordinal)
                .Take(most)
                .ToList();
            return Turns.AnswerAsync(found);
        }

        /// <summary>The duels as a search over a key finds them: the lowest key first, at most Cloud Save's most for a query.</summary>
        private static IReadOnlyList<FoundDuel> Found(IEnumerable<KeyValuePair<DuelId, DuelItem>> duels, Func<DuelItem, long> key) =>
            duels.OrderBy(pair => key(pair.Value))
                .ThenBy(pair => pair.Key.Hex, StringComparer.Ordinal)
                .Take(DuelItems.MostFound)
                .Select(pair => new FoundDuel(pair.Key, pair.Value.State))
                .ToList();

        /// <summary>The players on the rating board whose last rated duel ended at the moment or later.</summary>
        private IEnumerable<RatedPlayer> RatedSince(DateTimeOffset since)
        {
            foreach ((string player, Stored<DuelRecord> record) in _records)
            {
                if (record.Value.BoardRow.TryGet(out BoardRow? row) && row.LastDuel >= since)
                {
                    yield return new RatedPlayer(player, row);
                }
            }
        }

        private static string SearchText(int rating, DateTimeOffset since, int most) =>
            rating.ToString(CultureInfo.InvariantCulture) + " since " + since.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture)
            + " most " + most.ToString(CultureInfo.InvariantCulture);

        private DuelItem ItemOf(DuelId duel) =>
            _duels.TryGetValue(duel, out DuelItem? item) ? item : throw new Xunit.Sdk.XunitException("The duel " + duel.Hex + " has no item.");

        private void Call(string call)
        {
            _calls.Add(call);
            _eachCall();
        }

        private Stored<T> Stamped<T>(T value) => new(value, (++_locksGiven).ToString(CultureInfo.InvariantCulture));

        /// <summary>
        /// The value as the module's Cloud Save SDK gives it back: each whole number without its ".0", as Cloud Save may give
        /// it, read with Newtonsoft's defaults, as the SDK reads it, so that a text that looks like a date and a time reads
        /// as a date.
        /// </summary>
        public static JToken GivenBack(JToken written)
        {
            JToken given = written.DeepClone();
            IEnumerable<JToken> tokens = given is JContainer container ? container.DescendantsAndSelf() : new[] { given };
            foreach (JValue number in tokens.OfType<JValue>().Where(IsWholeFloat).ToList())
            {
                number.Value = (long)(double)number;
            }

            return JsonConvert.DeserializeObject<JToken>(given.ToString(Formatting.None)) is JToken read
                ? read
                : throw new InvalidOperationException("A stored value read back as nothing.");
        }

        private static bool IsWholeFloat(JValue value) => value.Type == JTokenType.Float && Math.Floor((double)value) == (double)value;

        /// <summary>Whether a write that carries the lock is taken by a value whose lock is the current one: always when it carries none.</summary>
        private static bool Takes(string? carried, string? current) => carried is null || string.Equals(carried, current, StringComparison.Ordinal);

        /// <summary>A duel's item: its state with its lock, its board, its waiting and due keys, and the record each seat sent.</summary>
        private sealed record DuelItem(Stored<DuelState> State, PoolBoard Board, long Waiting, long Due, Option<string> First, Option<string> Second)
        {
            public Option<string> RecordOf(DuelSeat seat) => seat == DuelSeat.First ? First : Second;
        }
    }
}
