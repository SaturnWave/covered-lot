using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using PuzzleCore;

namespace CoveredLotCloud
{
    /// <summary>
    /// The names of the duels' pool in Cloud Save (docs/duel-server.md section 1), Private custom items, which only a server
    /// reaches. The boards sit in numbered slots, 2,000 to an item: <c>test-duel-pool-0000</c> holds slots 0 to 1999 and
    /// <c>test-duel-pool-0001</c> the next 2,000, each slot under the key <c>slot-</c> and its number. The pool's count is
    /// the item <c>test-duel-pool-count</c>: its parts under <c>part-0</c> to <c>part-7</c>, and under <c>made</c> how many
    /// slots the pool tool has made. The players' module's begin with "live-" (<see cref="StoredNames"/>).
    /// </summary>
    public static class DuelPoolItems
    {
        /// <summary>The item of the pool's count.</summary>
        public const string Count = SlotItemStart + "count";

        /// <summary>The key of how many slots the pool tool has made, in the count's item.</summary>
        public const string MadeKey = "made";

        /// <summary>The most slots an item holds: the most keys Cloud Save keeps in one custom item's access class.</summary>
        public const int SlotsPerItem = 2000;

        private const string SlotItemStart = StoredNames.Start + "duel-pool-";
        private const string SlotKeyStart = "slot-";
        private const string PartKeyStart = "part-";

        /// <summary>The item's number in four digits, so that a list of the items shows them in order.</summary>
        private const string ItemNumberFormat = "D4";

        /// <summary>The keys of the count's item: the parts in the order of their numbers, then <see cref="MadeKey"/>.</summary>
        public static IReadOnlyList<string> CountKeys { get; } = PartNumber.All.Select(part => KeyOf(part)).Append(MadeKey).ToList();

        /// <summary>The item that holds the slot.</summary>
        public static string OfSlot(DuelSlot slot) =>
            SlotItemStart + (slot.Number / SlotsPerItem).ToString(ItemNumberFormat, CultureInfo.InvariantCulture);

        /// <summary>The slot's key in its item.</summary>
        public static string KeyOf(DuelSlot slot) => SlotKeyStart + slot.ToString();

        /// <summary>The part's key in the count's item.</summary>
        public static string KeyOf(PartNumber part) => PartKeyStart + part.ToString();

        /// <summary>
        /// The slot a key of the item names, as <see cref="KeyOf(DuelSlot)"/> writes it, in invariant digits with no leading
        /// zero; None for any other key, and for the key of a slot another item holds.
        /// </summary>
        public static Option<DuelSlot> SlotOf(string customId, string key)
        {
            if (!key.StartsWith(SlotKeyStart, StringComparison.Ordinal))
            {
                return Option.None<DuelSlot>();
            }

            string digits = key.Substring(SlotKeyStart.Length);
            bool written = int.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out int number)
                && new DuelSlot(number).ToString() == digits;
            return written && OfSlot(new DuelSlot(number)) == customId ? Option.Some(new DuelSlot(number)) : Option.None<DuelSlot>();
        }

        /// <summary>The part a key of the count's item names; None for any other key, <see cref="MadeKey"/> among them.</summary>
        public static Option<PartNumber> PartOf(string key) =>
            key.StartsWith(PartKeyStart, StringComparison.Ordinal)
                ? PartNumber.Parse(key.Substring(PartKeyStart.Length))
                : Option.None<PartNumber>();
    }
}
