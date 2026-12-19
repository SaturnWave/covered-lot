using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using PuzzleCore;

namespace CoveredLotCloud.Pool
{
    /// <summary>
    /// What the duels' pool holds, read whole and checked (docs/duel-server.md section 1): the count's item, with its
    /// parts and its slots made, and the items of the slots made, a board in each slot. Every key names a part, the slots
    /// made, or a slot of its own item; every value reads; once the slots made are there, so is every part, and no part
    /// has handed out a slot never made; and every slot the parts have not handed out holds its board. A slot the parts
    /// handed out may still hold its board, when its take stopped between its write of the part and its delete; no take
    /// gets it again. A slot from the slots made on holds an unfinished fill's board, which the next fill writes over.
    /// </summary>
    public sealed class DuelPoolState
    {
        private DuelPoolState(Option<DuelPoolCount> count, IReadOnlyList<PartNumber> missingParts, IReadOnlyDictionary<DuelSlot, PoolBoard> boards, int unfinished)
        {
            Count = count;
            MissingParts = missingParts;
            Boards = boards;
            Unfinished = unfinished;
        }

        /// <summary>The count, once a fill made the pool; None before the first fill wrote its slots made.</summary>
        public Option<DuelPoolCount> Count { get; }

        /// <summary>The parts the count's item lacks, in the order of their numbers: none once a fill made the pool.</summary>
        public IReadOnlyList<PartNumber> MissingParts { get; }

        /// <summary>The boards of the slots made, by their slots: those left to hand out, and any a stopped take left behind.</summary>
        public IReadOnlyDictionary<DuelSlot, PoolBoard> Boards { get; }

        /// <summary>How many slots from the slots made on, in the items of the slots made, hold an unfinished fill's board.</summary>
        public int Unfinished { get; }

        /// <summary>How many slots the fills have made: 0 before the first.</summary>
        public int Made => Count.TryGet(out DuelPoolCount? count) ? count.Made.Slots : 0;

        /// <summary>How many boards the parts have left to hand out.</summary>
        public int Left => Count.TryGet(out DuelPoolCount? count) ? count.Left : 0;

        /// <summary>How many slots the parts handed out still hold their board.</summary>
        public int LeftBehind => Count.TryGet(out DuelPoolCount? count) ? Boards.Keys.Count(count.HasHandedOut) : 0;

        /// <summary>
        /// The state the UGS tool reads now. Throws <see cref="PoolException"/> when a call fails, a key or a value does not
        /// read, or the count and the slots do not add up.
        /// </summary>
        public static DuelPoolState Read(UgsCustomItems items) => Of(items.Items(DuelPoolItems.Count), items.Items);

        /// <summary>
        /// The state of the count's items, and of the slots' items that <paramref name="slotsOf"/> gives by their custom
        /// ids: those of the slots made. Throws <see cref="PoolException"/> naming the first key or value that does not
        /// read, or what does not add up.
        /// </summary>
        public static DuelPoolState Of(IEnumerable<CustomItem> countItems, Func<string, IReadOnlyList<CustomItem>> slotsOf)
        {
            var parts = new Dictionary<PartNumber, DuelPoolPart>();
            Option<DuelPoolMade> made = Option.None<DuelPoolMade>();
            foreach (CustomItem item in countItems)
            {
                if (item.Key == DuelPoolItems.MadeKey && !made.HasValue)
                {
                    made = Option.Some(ValueOf(item, DuelPoolMade.FromJson, "The slots made"));
                }
                else if (!DuelPoolItems.PartOf(item.Key).TryGet(out PartNumber part)
                    || !parts.TryAdd(part, ValueOf(item, DuelPoolPart.FromJson, "Part " + part)))
                {
                    // The key is not quoted: only this tool and the module write the item, so it may be anything.
                    throw new PoolException("The custom item " + DuelPoolItems.Count + " holds a key twice, or one that is neither a part nor the slots made.");
                }
            }

            List<PartNumber> missing = PartNumber.All.Where(part => !parts.ContainsKey(part)).ToList();
            if (!made.TryGet(out DuelPoolMade? slotsMade))
            {
                return new DuelPoolState(Option.None<DuelPoolCount>(), missing, new Dictionary<DuelSlot, PoolBoard>(), 0);
            }

            if (missing.Count > 0)
            {
                throw new PoolException("The custom item " + DuelPoolItems.Count + " holds the slots made without part " + missing[0] + ", which a fill writes first.");
            }

            DuelPoolCount count = CountOf(parts, slotsMade);
            var boards = new Dictionary<DuelSlot, PoolBoard>();
            int unfinished = 0;
            foreach (string customId in SlotItems(slotsMade))
            {
                foreach (CustomItem item in slotsOf(customId))
                {
                    if (!DuelPoolItems.SlotOf(customId, item.Key).TryGet(out DuelSlot slot) || boards.ContainsKey(slot))
                    {
                        throw new PoolException("The custom item " + customId + " holds a key twice, or one that is not one of its slots.");
                    }

                    PoolBoard board = ValueOf(item, PoolBoard.FromJson, "The board of slot " + slot + " in " + customId);
                    if (slot.Number >= slotsMade.Slots)
                    {
                        unfinished++;
                    }
                    else
                    {
                        boards.Add(slot, board);
                    }
                }
            }

            foreach (int number in Enumerable.Range(0, slotsMade.Slots))
            {
                var slot = new DuelSlot(number);
                if (!count.HasHandedOut(slot) && !boards.ContainsKey(slot))
                {
                    throw new PoolException("The duels' pool lacks the board of slot " + slot + ", which its count has not handed out.");
                }
            }

            return new DuelPoolState(Option.Some(count), missing, boards, unfinished);
        }

        /// <summary>The custom ids of the items that hold the slots made, in order.</summary>
        public static IReadOnlyList<string> SlotItems(DuelPoolMade made)
        {
            int items = (made.Slots + DuelPoolItems.SlotsPerItem - 1) / DuelPoolItems.SlotsPerItem;
            return Enumerable.Range(0, items).Select(item => DuelPoolItems.OfSlot(new DuelSlot(item * DuelPoolItems.SlotsPerItem))).ToList();
        }

        /// <summary>The parts as the count reads them, with no write locks: the tool never writes a part that holds a value.</summary>
        private static DuelPoolCount CountOf(IReadOnlyDictionary<PartNumber, DuelPoolPart> parts, DuelPoolMade made)
        {
            try
            {
                return new DuelPoolCount(PartNumber.All.Select(part => new Stored<DuelPoolPart>(parts[part], null)).ToList(), made);
            }
            catch (FormatException unreadable)
            {
                throw new PoolException("The duels' pool's count does not add up: " + unreadable.Message, unreadable);
            }
        }

        private static T ValueOf<T>(CustomItem item, Func<JToken, T> read, string what)
        {
            try
            {
                return read(item.Value);
            }
            catch (FormatException unreadable)
            {
                throw new PoolException(what + " does not read: " + unreadable.Message, unreadable);
            }
        }
    }
}
