using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using CoveredLotCloud;
using Newtonsoft.Json;
using PuzzleCore;

namespace CoveredLot.Core.Tests.Support
{
    /// <summary>
    /// Cloud Save as the Daily Lot uses it, kept in memory: the pool's boards and each day's figures, which every player's
    /// calls share, and each player's daily record. Each write gives the item a new write lock; a write that carries another
    /// lock than the item's is refused, and one that carries none is unconditional, as in Cloud Save. A test can have
    /// another call write between a call's read and its write, and see which days' boards the calls read.
    /// </summary>
    internal sealed class MemoryDailyCloud
    {
        private readonly Dictionary<DailyDay, DailyBoard> _pool = new();
        private readonly Dictionary<DailyDay, Stored<DailyFigures>> _figures = new();
        private readonly Dictionary<string, Stored<PlayerDaily>> _records = new(StringComparer.Ordinal);
        private readonly Queue<Action> _beforeFiguresWrites = new();
        private readonly Queue<Action> _beforeRecordWrites = new();
        private readonly List<DailyDay> _boardReads = new();
        private int _locksGiven;

        /// <summary>The days whose boards the calls read, in the order they read them.</summary>
        public IReadOnlyList<DailyDay> BoardReads => _boardReads;

        /// <summary>Puts the day's board into the pool with the day's figures at zero, as the pool's tool does.</summary>
        public void Pool(DailyDay day, DailyBoard board)
        {
            _pool.Add(day, board);
            _figures.Add(day, Stamped(DailyFigures.Zero));
        }

        /// <summary>Puts the day's board into the pool with no figures, which the pool's tool never does.</summary>
        public void PoolWithoutFigures(DailyDay day, DailyBoard board) => _pool.Add(day, board);

        public DailyFigures FiguresOn(DailyDay day) => _figures[day].Value;

        /// <summary>
        /// Every day's figures and every player's record as stored, each with its write lock, in a fixed order: a call that
        /// writes nothing leaves it as it was.
        /// </summary>
        public string Contents() => string.Join("\n", _figures.OrderBy(figures => figures.Key)
            .Select(figures => figures.Key.Key + " " + figures.Value.WriteLock + " " + figures.Value.Value.ToJson().ToString(Formatting.None))
            .Concat(_records.OrderBy(record => record.Key, StringComparer.Ordinal)
                .Select(record => record.Key + " " + record.Value.WriteLock + " " + record.Value.Value.ToJson().ToString(Formatting.None))));

        /// <summary>The player's daily record; <see cref="PlayerDaily.None"/> when they have none.</summary>
        public PlayerDaily RecordOf(string player) =>
            _records.TryGetValue(player, out Stored<PlayerDaily>? record) ? record.Value : PlayerDaily.None;

        /// <summary>The store of one player's calls.</summary>
        public IDailyStore StoreOf(string player) => new PlayerStore(this, player);

        /// <summary>Has another call write, once, right before the next write of any day's figures.</summary>
        public void BeforeNextFiguresWrite(Action write) => _beforeFiguresWrites.Enqueue(write);

        /// <summary>Has another call write, once, right before the next write of any player's record.</summary>
        public void BeforeNextRecordWrite(Action write) => _beforeRecordWrites.Enqueue(write);

        /// <summary>Another call's change of the day's figures.</summary>
        public void ChangeFigures(DailyDay day, Func<DailyFigures, DailyFigures> change) => _figures[day] = Stamped(change(_figures[day].Value));

        /// <summary>Another call's change of the player's record.</summary>
        public void ChangeRecord(string player, Func<PlayerDaily, PlayerDaily> change) => _records[player] = Stamped(change(RecordOf(player)));

        private Stored<T> Stamped<T>(T value) => new(value, (++_locksGiven).ToString(CultureInfo.InvariantCulture));

        /// <summary>Whether a write that carries the lock is taken by an item whose lock is the current one: always when it carries none.</summary>
        private static bool Takes(string? carried, string? current) => carried is null || string.Equals(carried, current, StringComparison.Ordinal);

        private static void RunNext(Queue<Action> writes)
        {
            if (writes.Count > 0)
            {
                writes.Dequeue()();
            }
        }

        private sealed class PlayerStore : IDailyStore
        {
            private readonly MemoryDailyCloud _cloud;
            private readonly string _player;

            public PlayerStore(MemoryDailyCloud cloud, string player)
            {
                _cloud = cloud;
                _player = player;
            }

            public Task<Option<DailyBoard>> BoardAsync(DailyDay day)
            {
                _cloud._boardReads.Add(day);
                return Task.FromResult(_cloud._pool.TryGetValue(day, out DailyBoard? board) ? Option.Some(board) : Option.None<DailyBoard>());
            }

            public Task<Stored<DailyFigures>> FiguresAsync(DailyDay day) =>
                _cloud._figures.TryGetValue(day, out Stored<DailyFigures>? figures)
                    ? Task.FromResult(figures)
                    : Task.FromException<Stored<DailyFigures>>(new InvalidOperationException("The pool holds no figures for " + day.Key + "."));

            public Task<bool> TryWriteFiguresAsync(DailyDay day, Stored<DailyFigures> read, DailyFigures changed)
            {
                RunNext(_cloud._beforeFiguresWrites);
                string? current = _cloud._figures.TryGetValue(day, out Stored<DailyFigures>? stored) ? stored.WriteLock : null;
                if (!Takes(read.WriteLock, current))
                {
                    return Task.FromResult(false);
                }

                _cloud._figures[day] = _cloud.Stamped(changed);
                return Task.FromResult(true);
            }

            public Task<Stored<PlayerDaily>> PlayerAsync() =>
                Task.FromResult(_cloud._records.TryGetValue(_player, out Stored<PlayerDaily>? record) ? record : new Stored<PlayerDaily>(PlayerDaily.None, null));

            public Task<bool> TryWritePlayerAsync(Stored<PlayerDaily> read, PlayerDaily changed)
            {
                RunNext(_cloud._beforeRecordWrites);
                string? current = _cloud._records.TryGetValue(_player, out Stored<PlayerDaily>? stored) ? stored.WriteLock : null;
                if (!Takes(read.WriteLock, current))
                {
                    return Task.FromResult(false);
                }

                _cloud._records[_player] = _cloud.Stamped(changed);
                return Task.FromResult(true);
            }
        }
    }
}
