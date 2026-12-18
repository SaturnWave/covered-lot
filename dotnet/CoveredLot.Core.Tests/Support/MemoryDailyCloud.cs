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
    /// Cloud Save as the Daily Lot uses it, kept in memory: the pool's boards and the parts of each day's figures, which
    /// every player's calls share, and each player's daily record. Each write gives the value a new write lock; a write that
    /// carries another lock than the value's is refused, and one that carries none is unconditional, as in Cloud Save. A
    /// test can have another call write between a call's read and its write, and see which days' boards the calls read and
    /// which parts they wrote.
    /// </summary>
    internal sealed class MemoryDailyCloud
    {
        private readonly Dictionary<DailyDay, DailyBoard> _pool = new();
        private readonly Dictionary<(DailyDay Day, FiguresPartNumber Part), Stored<FiguresPart>> _parts = new();
        private readonly Dictionary<string, Stored<PlayerDaily>> _records = new(StringComparer.Ordinal);
        private readonly Queue<Action<FiguresPartNumber>> _beforePartWrites = new();
        private readonly Queue<Action> _beforeRecordWrites = new();
        private readonly List<DailyDay> _boardReads = new();
        private readonly List<FiguresPartNumber> _partWrites = new();
        private int _locksGiven;

        /// <summary>The days whose boards the calls read, in the order they read them.</summary>
        public IReadOnlyList<DailyDay> BoardReads => _boardReads;

        /// <summary>The parts the calls tried to write, in order, whether or not the write was taken.</summary>
        public IReadOnlyList<FiguresPartNumber> PartWrites => _partWrites;

        /// <summary>Puts the day's board into the pool with every part of the day's figures at zero, as the pool's tool does.</summary>
        public void Pool(DailyDay day, DailyBoard board) => PoolWithParts(day, board, FiguresPartNumber.All);

        /// <summary>Puts the day's board into the pool with every part of its figures but one, which the pool's tool never leaves.</summary>
        public void PoolWithoutPart(DailyDay day, DailyBoard board, FiguresPartNumber missing) =>
            PoolWithParts(day, board, FiguresPartNumber.All.Where(part => part != missing));

        /// <summary>The day's figures: its parts added up.</summary>
        public DailyFigures FiguresOn(DailyDay day) => DailyFigures.Of(FiguresPartNumber.All.Select(part => PartOn(day, part)));

        /// <summary>A part of the day's figures as stored.</summary>
        public FiguresPart PartOn(DailyDay day, FiguresPartNumber part) => _parts[(day, part)].Value;

        /// <summary>
        /// Every part of every day's figures and every player's record as stored, each with its write lock, in a fixed order:
        /// a call that writes nothing leaves it as it was.
        /// </summary>
        public string Contents() => string.Join("\n", _parts.OrderBy(part => part.Key.Day).ThenBy(part => part.Key.Part.Value)
            .Select(part => FiguresParts.KeyOf(part.Key.Day, part.Key.Part) + " " + part.Value.WriteLock + " " + part.Value.Value.ToJson().ToString(Formatting.None))
            .Concat(_records.OrderBy(record => record.Key, StringComparer.Ordinal)
                .Select(record => record.Key + " " + record.Value.WriteLock + " " + record.Value.Value.ToJson().ToString(Formatting.None))));

        /// <summary>The player's daily record; <see cref="PlayerDaily.None"/> when they have none.</summary>
        public PlayerDaily RecordOf(string player) =>
            _records.TryGetValue(player, out Stored<PlayerDaily>? record) ? record.Value : PlayerDaily.None;

        /// <summary>The store of one player's calls.</summary>
        public IDailyStore StoreOf(string player) => new PlayerStore(this, player);

        /// <summary>
        /// Has another call write, once, right before the next write of any part of any day's figures; the write is given
        /// the part that the next write names.
        /// </summary>
        public void BeforeNextFiguresWrite(Action<FiguresPartNumber> write) => _beforePartWrites.Enqueue(write);

        /// <summary>Has another call write, once, right before the next write of any player's record.</summary>
        public void BeforeNextRecordWrite(Action write) => _beforeRecordWrites.Enqueue(write);

        /// <summary>Another call's change of a part of the day's figures.</summary>
        public void ChangePart(DailyDay day, FiguresPartNumber part, Func<FiguresPart, FiguresPart> change) =>
            _parts[(day, part)] = Stamped(change(PartOn(day, part)));

        /// <summary>Another call's change of the player's record.</summary>
        public void ChangeRecord(string player, Func<PlayerDaily, PlayerDaily> change) => _records[player] = Stamped(change(RecordOf(player)));

        private void PoolWithParts(DailyDay day, DailyBoard board, IEnumerable<FiguresPartNumber> parts)
        {
            _pool.Add(day, board);
            foreach (FiguresPartNumber part in parts)
            {
                _parts.Add((day, part), Stamped(FiguresPart.Zero));
            }
        }

        private Stored<T> Stamped<T>(T value) => new(value, (++_locksGiven).ToString(CultureInfo.InvariantCulture));

        /// <summary>Whether a write that carries the lock is taken by a value whose lock is the current one: always when it carries none.</summary>
        private static bool Takes(string? carried, string? current) => carried is null || string.Equals(carried, current, StringComparison.Ordinal);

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

            public Task<FiguresParts> FiguresAsync(DailyDay day)
            {
                var parts = new List<Stored<FiguresPart>>();
                foreach (FiguresPartNumber part in FiguresPartNumber.All)
                {
                    if (!_cloud._parts.TryGetValue((day, part), out Stored<FiguresPart>? stored))
                    {
                        return Task.FromException<FiguresParts>(new InvalidOperationException("The pool holds not every part of the figures of " + day.Key + "."));
                    }

                    parts.Add(stored);
                }

                return Task.FromResult(new FiguresParts(parts));
            }

            public Task<bool> TryWriteFiguresPartAsync(DailyDay day, FiguresPartNumber part, Stored<FiguresPart> read, FiguresPart changed)
            {
                _cloud._partWrites.Add(part);
                if (_cloud._beforePartWrites.Count > 0)
                {
                    _cloud._beforePartWrites.Dequeue()(part);
                }

                string? current = _cloud._parts.TryGetValue((day, part), out Stored<FiguresPart>? stored) ? stored.WriteLock : null;
                if (!Takes(read.WriteLock, current))
                {
                    return Task.FromResult(false);
                }

                _cloud._parts[(day, part)] = _cloud.Stamped(changed);
                return Task.FromResult(true);
            }

            public Task<Stored<PlayerDaily>> PlayerAsync() =>
                Task.FromResult(_cloud._records.TryGetValue(_player, out Stored<PlayerDaily>? record) ? record : new Stored<PlayerDaily>(PlayerDaily.None, null));

            public Task<bool> TryWritePlayerAsync(Stored<PlayerDaily> read, PlayerDaily changed)
            {
                if (_cloud._beforeRecordWrites.Count > 0)
                {
                    _cloud._beforeRecordWrites.Dequeue()();
                }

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
