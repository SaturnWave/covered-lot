using System;
using System.Linq;
using CoveredLotCloud;
using PuzzleCore;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The duels' pool's slots and names (docs/duel-server.md section 1): part p of the count hands out the slots p, p + 8,
    /// p + 16 and on, so every slot belongs to one part and one turn of it; slots go 2,000 to an item, named in four
    /// digits; and a key reads back to its slot only in its own item, in the digits it was written with.
    /// </summary>
    public sealed class DuelPoolItemsTests
    {
        [Fact]
        public void A_part_hands_out_the_slots_that_are_its_own_in_order()
        {
            Assert.Equal(new[] { 3, 11, 19 }, Enumerable.Range(0, 3).Select(turn => DuelSlot.Of(Part(3), turn).Number));
            Assert.Equal(new[] { 0, 8, 16 }, Enumerable.Range(0, 3).Select(turn => DuelSlot.Of(Part(0), turn).Number));
            Assert.Equal(Part(3), new DuelSlot(19).Part);
        }

        [Fact]
        public void Every_slot_belongs_to_exactly_one_part_and_turn()
        {
            foreach (int number in Enumerable.Range(0, 64))
            {
                var slot = new DuelSlot(number);

                Assert.Equal(slot, DuelSlot.Of(slot.Part, number / PartNumber.Count));
            }
        }

        [Fact]
        public void A_negative_slot_or_turn_is_refused()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new DuelSlot(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => DuelSlot.Of(Part(0), -1));
        }

        [Fact]
        public void Slots_go_two_thousand_to_an_item_numbered_in_four_digits()
        {
            Assert.Equal("test-duel-pool-0000", DuelPoolItems.OfSlot(new DuelSlot(0)));
            Assert.Equal("test-duel-pool-0000", DuelPoolItems.OfSlot(new DuelSlot(1999)));
            Assert.Equal("test-duel-pool-0001", DuelPoolItems.OfSlot(new DuelSlot(2000)));
            Assert.Equal("test-duel-pool-9999", DuelPoolItems.OfSlot(new DuelSlot((10_000 * DuelPoolItems.SlotsPerItem) - 1)));
            Assert.Equal("test-duel-pool-10000", DuelPoolItems.OfSlot(new DuelSlot(10_000 * DuelPoolItems.SlotsPerItem)));
            Assert.Equal("slot-42", DuelPoolItems.KeyOf(new DuelSlot(42)));
        }

        [Fact]
        public void The_count_s_keys_are_its_parts_in_order_then_the_slots_made()
        {
            Assert.Equal(
                new[] { "part-0", "part-1", "part-2", "part-3", "part-4", "part-5", "part-6", "part-7", "made" },
                DuelPoolItems.CountKeys);
            Assert.Equal("test-duel-pool-count", DuelPoolItems.Count);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(7)]
        [InlineData(1999)]
        [InlineData(2000)]
        [InlineData(123_456)]
        public void A_slot_s_key_reads_back_to_the_slot_in_its_own_item(int number)
        {
            var slot = new DuelSlot(number);

            Assert.Equal(Option.Some(slot), DuelPoolItems.SlotOf(DuelPoolItems.OfSlot(slot), DuelPoolItems.KeyOf(slot)));
        }

        [Theory]
        [InlineData("test-duel-pool-0000", "slot-2000")]
        [InlineData("test-duel-pool-0001", "slot-1999")]
        [InlineData("test-duel-pool-0000", "slot-007")]
        [InlineData("test-duel-pool-0000", "slot-")]
        [InlineData("test-duel-pool-0000", "slot-+7")]
        [InlineData("test-duel-pool-0000", "slot--1")]
        [InlineData("test-duel-pool-0000", "slot-7 ")]
        [InlineData("test-duel-pool-0000", "Slot-7")]
        [InlineData("test-duel-pool-0000", "slot-99999999999")]
        [InlineData("test-duel-pool-0000", "slot-٣")]
        [InlineData("test-duel-pool-0000", "made")]
        [InlineData("test-duel-pool-0000", "part-1")]
        public void A_key_that_names_no_slot_of_its_item_reads_as_none(string customId, string key) =>
            Assert.Equal(Option.None<DuelSlot>(), DuelPoolItems.SlotOf(customId, key));

        [Fact]
        public void A_part_s_key_reads_back_to_the_part_and_no_other_key_does()
        {
            Assert.All(PartNumber.All, part => Assert.Equal(Option.Some(part), DuelPoolItems.PartOf(DuelPoolItems.KeyOf(part))));
            Assert.All(
                new[] { "made", "part-8", "part-03", "part-", "Part-1", "slot-1" },
                key => Assert.Equal(Option.None<PartNumber>(), DuelPoolItems.PartOf(key)));
        }

        private static PartNumber Part(int value) => PartNumber.Of(value);
    }
}
