using System;
using System.Collections.Generic;
using System.Linq;
using PuzzleCore;

namespace CoveredLotCloud
{
    /// <summary>
    /// The duels' pool's count as read (docs/duel-server.md section 1): its <see cref="PartNumber.Count"/> parts, each
    /// with the write lock it was read with, and how many slots the pool tool has made. Part p hands out the slots p,
    /// p + 8, p + 16 and on, in that order, while they are below the slots made. A take writes one part one higher under
    /// its lock, which hands that part's next slot to that call alone, and two calls that write different parts never get
    /// the same slot.
    /// </summary>
    public sealed class DuelPoolCount
    {
        private readonly IReadOnlyList<Stored<DuelPoolPart>> _parts;

        /// <summary>
        /// The count of the parts as read, in the order of their numbers, and of the slots made. Throws
        /// <see cref="ArgumentException"/> when there is not one part for each number, and <see cref="FormatException"/>
        /// when a part has handed out a slot the pool tool never made.
        /// </summary>
        public DuelPoolCount(IReadOnlyList<Stored<DuelPoolPart>> parts, DuelPoolMade made)
        {
            if (parts.Count != PartNumber.Count)
            {
                throw new ArgumentException("The duels' pool's count is kept in eight parts.", nameof(parts));
            }

            _parts = parts;
            Made = made;
            if (PartNumber.All.Any(part => this[part].Value.Taken > 0 && NextNumberOf(part) - PartNumber.Count >= made.Slots))
            {
                throw new FormatException("A part of the duels' pool's count has handed out a slot the pool tool never made.");
            }
        }

        public DuelPoolMade Made { get; }

        /// <summary>The part as read, with its write lock.</summary>
        public Stored<DuelPoolPart> this[PartNumber part] => _parts[part.Value];

        /// <summary>How many slots the parts have left to hand out.</summary>
        public int Left => PartNumber.All.Sum(SlotsLeftIn);

        /// <summary>The slot the part hands out next, which may be one the pool tool has not made yet.</summary>
        public DuelSlot NextOf(PartNumber part) => DuelSlot.Of(part, this[part].Value.Taken);

        /// <summary>The first part, from the given one on and round after the last, that has a slot left; None when none has.</summary>
        public Option<PartNumber> FirstWithSlotLeft(PartNumber from)
        {
            foreach (int steps in Enumerable.Range(0, PartNumber.Count))
            {
                PartNumber part = from.Plus(steps);
                if (SlotsLeftIn(part) > 0)
                {
                    return Option.Some(part);
                }
            }

            return Option.None<PartNumber>();
        }

        /// <summary>Whether the parts have handed out the slot: a slot below its part's next one.</summary>
        public bool HasHandedOut(DuelSlot slot) => slot.Number < NextNumberOf(slot.Part);

        /// <summary>The number of the part's next slot, in a long, so that no count of the parts makes it wrap.</summary>
        private long NextNumberOf(PartNumber part) => ((long)this[part].Value.Taken * PartNumber.Count) + part.Value;

        private int SlotsLeftIn(PartNumber part)
        {
            long unmade = Made.Slots - NextNumberOf(part);
            return unmade <= 0 ? 0 : (int)((unmade + PartNumber.Count - 1) / PartNumber.Count);
        }
    }
}
