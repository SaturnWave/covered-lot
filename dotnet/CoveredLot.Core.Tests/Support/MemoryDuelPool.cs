using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using CoveredLotCloud;
using PuzzleCore;

namespace CoveredLot.Core.Tests.Support
{
    /// <summary>
    /// The duels' pool in Cloud Save, kept in memory: the count's parts and slots made, and the slots' boards. Each write
    /// gives the value a new write lock; a write or a delete that carries another lock than the value's is refused, as in
    /// Cloud Save. A test fills it as the pool tool does, can have another take write between a take's read and its write
    /// or delete, can have takes made at once take turns, and reads the takes' reads, writes and deletes in order.
    /// </summary>
    internal sealed class MemoryDuelPool : IDuelPoolStore
    {
        private readonly Dictionary<PartNumber, Stored<DuelPoolPart>> _parts = new();
        private readonly SortedDictionary<DuelSlot, Stored<PoolBoard>> _slots = new();
        private readonly Queue<Action<PartNumber>> _beforePartWrites = new();
        private readonly Queue<Action<DuelSlot>> _beforeSlotDeletes = new();
        private readonly List<string> _calls = new();
        private Option<DuelPoolMade> _made = Option.None<DuelPoolMade>();
        private int _locksGiven;

        /// <summary>
        /// Every read, write and delete the takes made, in order: "read count", "write part-3", "read slot-11",
        /// "delete slot-11".
        /// </summary>
        public IReadOnlyList<string> Calls => _calls;

        /// <summary>When the answers come: at once, until the test has the takes take turns.</summary>
        public CallTurns Turns { get; } = new();

        /// <summary>The slots that hold a board, in order.</summary>
        public IReadOnlyList<DuelSlot> Slots => _slots.Keys.ToList();

        /// <summary>How many slots the part has handed out; 0 for a part the pool does not hold.</summary>
        public int TakenThrough(PartNumber part) => _parts.TryGetValue(part, out Stored<DuelPoolPart>? stored) ? stored.Value.Taken : 0;

        /// <summary>
        /// Adds the boards as the pool tool does: each part the count lacks at zero first, then the boards in the slots from
        /// the slots made on, and the slots made last.
        /// </summary>
        public void Fill(IEnumerable<PoolBoard> boards)
        {
            foreach (PartNumber part in PartNumber.All.Where(part => !_parts.ContainsKey(part)))
            {
                _parts[part] = Stamped(DuelPoolPart.Zero);
            }

            int made = MadeSlots();
            foreach (PoolBoard board in boards)
            {
                _slots[new DuelSlot(made)] = Stamped(board);
                made++;
            }

            _made = Option.Some(new DuelPoolMade(made));
        }

        /// <summary>Writes the parts at zero, as the pool tool's first fill does before it writes a board.</summary>
        public void WriteParts()
        {
            foreach (PartNumber part in PartNumber.All)
            {
                _parts[part] = Stamped(DuelPoolPart.Zero);
            }
        }

        /// <summary>Writes the slots made alone, with no part, as no fill of the pool tool does.</summary>
        public void WriteMadeAlone(int slots) => _made = Option.Some(new DuelPoolMade(slots));

        /// <summary>Another take's write of the part one higher, which hands that take the part's next slot.</summary>
        public void TakeThrough(PartNumber part) => _parts[part] = Stamped(_parts[part].Value.WithOneMore());

        /// <summary>Another take's delete of the slot.</summary>
        public void DeleteSlot(DuelSlot slot) => _slots.Remove(slot);

        /// <summary>Another write of the slot's board, which gives it a new lock.</summary>
        public void Rewrite(DuelSlot slot) => _slots[slot] = Stamped(_slots[slot].Value);

        /// <summary>Has another take write, once, right before the next write of any part; it is given the part that write names.</summary>
        public void BeforeNextPartWrite(Action<PartNumber> write) => _beforePartWrites.Enqueue(write);

        /// <summary>Has another take or write reach the slot, once, right before the next delete of any slot; it is given that slot.</summary>
        public void BeforeNextSlotDelete(Action<DuelSlot> change) => _beforeSlotDeletes.Enqueue(change);

        public Task<Option<DuelPoolCount>> CountAsync()
        {
            _calls.Add("read count");
            if (!_made.TryGet(out DuelPoolMade? made))
            {
                return Turns.AnswerAsync(Option.None<DuelPoolCount>());
            }

            if (_parts.Count != PartNumber.Count)
            {
                throw new InvalidOperationException("The duels' pool's count holds the slots made without every part.");
            }

            return Turns.AnswerAsync(Option.Some(new DuelPoolCount(PartNumber.All.Select(part => _parts[part]).ToList(), made)));
        }

        public Task<bool> TryWritePartAsync(PartNumber part, Stored<DuelPoolPart> read, DuelPoolPart changed)
        {
            if (_beforePartWrites.Count > 0)
            {
                _beforePartWrites.Dequeue()(part);
            }

            _calls.Add("write " + DuelPoolItems.KeyOf(part));
            if (!_parts.TryGetValue(part, out Stored<DuelPoolPart>? current) || !string.Equals(read.WriteLock, current.WriteLock, StringComparison.Ordinal))
            {
                return Turns.AnswerAsync(false);
            }

            _parts[part] = Stamped(changed);
            return Turns.AnswerAsync(true);
        }

        public Task<Option<Stored<PoolBoard>>> SlotAsync(DuelSlot slot)
        {
            _calls.Add("read " + DuelPoolItems.KeyOf(slot));
            return Turns.AnswerAsync(_slots.TryGetValue(slot, out Stored<PoolBoard>? stored) ? Option.Some(stored) : Option.None<Stored<PoolBoard>>());
        }

        public Task<bool> TryDeleteSlotAsync(DuelSlot slot, Stored<PoolBoard> read)
        {
            if (_beforeSlotDeletes.Count > 0)
            {
                _beforeSlotDeletes.Dequeue()(slot);
            }

            _calls.Add("delete " + DuelPoolItems.KeyOf(slot));
            if (!_slots.TryGetValue(slot, out Stored<PoolBoard>? current) || !string.Equals(read.WriteLock, current.WriteLock, StringComparison.Ordinal))
            {
                return Turns.AnswerAsync(false);
            }

            _slots.Remove(slot);
            return Turns.AnswerAsync(true);
        }

        private int MadeSlots() => _made.TryGet(out DuelPoolMade? made) ? made.Slots : 0;

        private Stored<T> Stamped<T>(T value) => new(value, (++_locksGiven).ToString(CultureInfo.InvariantCulture));
    }
}
