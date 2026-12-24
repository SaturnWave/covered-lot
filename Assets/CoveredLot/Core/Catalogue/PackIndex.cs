using System;
using System.Collections.Generic;
using PuzzleCore;
using PuzzleCore.Packs;
using PuzzleCore.Randomness;
using PuzzleCore.Records;

namespace CoveredLot.Core.Catalogue
{
    /// <summary>What a slot of a pack holds. Closed set.</summary>
    public enum SlotKind
    {
        /// <summary>No level: the generator left the slot out.</summary>
        Empty,

        /// <summary>A level whose vehicles all start uncovered.</summary>
        Plain,

        /// <summary>A covered level.</summary>
        Covered,
    }

    /// <summary>
    /// What the game knows of a pack without loading a level of it: its version, and what each of its slots holds, up to the
    /// last one with a level. Level n is the n-th slot with a level, so the numbers players see have no gaps where the slots do.
    /// </summary>
    public sealed class PackIndex
    {
        /// <summary>The slot of Level n, at n - 1: in ascending order.</summary>
        private readonly int[] _slotOfLevel;

        public PackIndex(PackId pack, PackVersion version, ReadOnlyArray<SlotKind> slots)
        {
            if (slots.Count == 0 || slots[slots.Count - 1] == SlotKind.Empty)
            {
                throw new ArgumentException("A pack's last slot holds a level.", nameof(slots));
            }

            Pack = pack;
            Version = version;
            Slots = slots;
            var levels = new List<int>();
            for (int slot = 0; slot < slots.Count; slot++)
            {
                if (slots[slot] != SlotKind.Empty)
                {
                    levels.Add(slot);
                }
            }

            _slotOfLevel = levels.ToArray();
        }

        public PackId Pack { get; }

        public PackVersion Version { get; }

        /// <summary>What each slot holds, from slot 0.</summary>
        public ReadOnlyArray<SlotKind> Slots { get; }

        public int LevelCount => _slotOfLevel.Length;

        /// <summary>The slot of the level, which is one of the pack's.</summary>
        public LevelIndex SlotOf(LevelNumber level) => new(_slotOfLevel[level.Value - 1]);

        /// <summary>The number of the level at the slot; None for a slot without one.</summary>
        public Option<LevelNumber> LevelAt(LevelIndex slot)
        {
            int place = Array.BinarySearch(_slotOfLevel, slot.Value);
            return place >= 0 ? Option.Some(new LevelNumber(place + 1)) : Option.None<LevelNumber>();
        }

        /// <summary>The number of the level with the id; None for an id of another pack, and for a slot without a level.</summary>
        public Option<LevelNumber> NumberOf(LevelId level) => level.SlotIn(Pack).TryGet(out LevelIndex slot) ? LevelAt(slot) : Option.None<LevelNumber>();

        public bool HasCovers(LevelNumber level) => Slots[SlotOf(level).Value] == SlotKind.Covered;

        public LevelId IdOf(LevelNumber level) =>
            LevelId.For(Pack, SlotOf(level)).TryGet(out LevelId id) ? id : throw new InvalidOperationException("A pack's slots have level ids.");
    }
}
