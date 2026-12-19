using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Tests.Support;
using CoveredLotCloud;
using CoveredLotCloud.Pool;
using Newtonsoft.Json.Linq;
using PuzzleCore;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The pool tool's reading of the duels' pool (docs/duel-server.md section 1): a pool never filled has no count and
    /// lacks every part; a made pool reads its count, the boards of its slots made, what is left to hand out, the slots a
    /// stopped take left behind and an unfinished fill's slots; it reads exactly the items of the slots made; and a key or
    /// value that does not read, a count that does not add up, or an untaken slot with no board stops it, with a message
    /// that quotes no board.
    /// </summary>
    public sealed class DuelPoolStateTests
    {
        private const string FirstItem = "test-duel-pool-0000";

        [Fact]
        public void A_pool_never_filled_has_no_count_and_lacks_every_part()
        {
            DuelPoolState state = DuelPoolState.Of(Array.Empty<CustomItem>(), NoSlotItem);

            Assert.False(state.Count.HasValue);
            Assert.Equal(PartNumber.All, state.MissingParts);
            Assert.Equal((0, 0, 0), (state.Made, state.Left, state.Boards.Count));
        }

        [Fact]
        public void A_first_fill_stopped_after_its_parts_has_no_count_yet_and_lacks_no_part()
        {
            DuelPoolState state = DuelPoolState.Of(PartItems(), NoSlotItem);

            Assert.False(state.Count.HasValue);
            Assert.Empty(state.MissingParts);
            Assert.Equal(0, state.Left);
        }

        [Fact]
        public void A_made_pool_reads_its_boards_what_is_left_what_a_stopped_take_left_behind_and_an_unfinished_fill_s_slots()
        {
            // Slot 0 was taken, slot 1 was handed out by its part but its take stopped before its delete, and slot 10 is
            // past the slots made.
            IReadOnlyList<CustomItem> count = PartItems((0, 1), (1, 1)).Append(Made(10)).ToList();
            IReadOnlyList<CustomItem> slots = Enumerable.Range(1, 10).Select(SlotItem).ToList();

            DuelPoolState state = DuelPoolState.Of(count, Items((FirstItem, slots)));

            Assert.Equal(10, state.Made);
            Assert.Equal(8, state.Left);
            Assert.Equal(1, state.LeftBehind);
            Assert.Equal(1, state.Unfinished);
            Assert.Equal(Enumerable.Range(1, 9).Select(number => new DuelSlot(number)), state.Boards.Keys.OrderBy(slot => slot));
            Assert.Equal(PoolBoards.Board(4).Fingerprint, state.Boards[new DuelSlot(4)].Fingerprint);
        }

        [Fact]
        public void The_items_read_are_those_of_the_slots_made()
        {
            Assert.Empty(DuelPoolState.SlotItems(new DuelPoolMade(0)));
            Assert.Equal(new[] { FirstItem }, DuelPoolState.SlotItems(new DuelPoolMade(1)));
            Assert.Equal(new[] { FirstItem }, DuelPoolState.SlotItems(new DuelPoolMade(DuelPoolItems.SlotsPerItem)));
            Assert.Equal(new[] { FirstItem, "test-duel-pool-0001" }, DuelPoolState.SlotItems(new DuelPoolMade(DuelPoolItems.SlotsPerItem + 1)));

            // Every slot but 2000 handed out and taken: part 0 handed out 0 to 1992, the others every slot of theirs.
            IReadOnlyList<CustomItem> count = PartItems(PartNumber.All.Select(part => (part.Value, 250)).ToArray()).Append(Made(2001)).ToList();
            var read = new List<string>();
            DuelPoolState state = DuelPoolState.Of(count, customId =>
            {
                read.Add(customId);
                return customId == "test-duel-pool-0001" ? new[] { SlotItem(2000) } : Array.Empty<CustomItem>();
            });

            Assert.Equal(new[] { FirstItem, "test-duel-pool-0001" }, read);
            Assert.Equal(1, state.Left);
            Assert.Equal(new[] { new DuelSlot(2000) }, state.Boards.Keys);
        }

        public static TheoryData<string> BrokenCaseNames => new(BrokenCases.Keys.OrderBy(name => name, StringComparer.Ordinal));

        /// <summary>The ways the pool can fail to read or add up, each as its count's item and its slots' items.</summary>
        private static IReadOnlyDictionary<string, (IReadOnlyList<CustomItem> Count, Func<string, IReadOnlyList<CustomItem>> Slots)> BrokenCases { get; } =
            new Dictionary<string, (IReadOnlyList<CustomItem>, Func<string, IReadOnlyList<CustomItem>>)>
            {
                ["a key of the count that names nothing"] = (PartItems().Append(Made(2)).Append(new CustomItem("slots", 2)).ToList(), FullSlots(2)),
                ["the slots made twice"] = (PartItems().Append(Made(2)).Append(Made(2)).ToList(), FullSlots(2)),
                ["a part twice"] = (PartItems().Append(Part(3, 0)).Append(Made(2)).ToList(), FullSlots(2)),
                ["a part that does not read"] = (PartItems().Skip(1).Append(new CustomItem("part-0", JObject.Parse("{\"v\":2,\"taken\":0}"))).Append(Made(2)).ToList(), FullSlots(2)),
                ["the slots made, which do not read"] = (PartItems().Append(new CustomItem("made", JObject.Parse("{\"v\":1,\"slots\":-2}"))).ToList(), FullSlots(2)),
                ["the slots made without every part"] = (PartItems().Skip(1).Append(Made(2)).ToList(), FullSlots(2)),
                ["a part that handed out a slot never made"] = (PartItems((5, 1)).Append(Made(4)).ToList(), FullSlots(4)),
                ["a slot of another item"] = (PartItems().Append(Made(2)).ToList(), Items((FirstItem, new[] { SlotItem(0), SlotItem(1), SlotItem(2000) }))),
                ["a key of a slots' item that names no slot"] = (PartItems().Append(Made(2)).ToList(), Items((FirstItem, new[] { SlotItem(0), SlotItem(1), new CustomItem("slot-01", PoolBoards.Board(1).ToJson()) }))),
                ["a slot that does not read"] = (PartItems().Append(Made(2)).ToList(), Items((FirstItem, new[] { SlotItem(0), new CustomItem("slot-1", PoolBoards.Board(1).ToJson()["par"]!) }))),
                ["an untaken slot with no board"] = (PartItems((0, 1)).Append(Made(3)).ToList(), Items((FirstItem, new[] { SlotItem(0), SlotItem(1) }))),
            };

        [Theory]
        [MemberData(nameof(BrokenCaseNames))]
        public void A_pool_that_does_not_read_or_add_up_stops_the_fill_with_a_message_that_quotes_no_board(string name)
        {
            (IReadOnlyList<CustomItem> count, Func<string, IReadOnlyList<CustomItem>> slots) = BrokenCases[name];

            PoolException refused = Assert.Throws<PoolException>(() => DuelPoolState.Of(count, slots));

            Assert.DoesNotContain("=", refused.Message, StringComparison.Ordinal);
            Assert.DoesNotContain("pc-", refused.Message, StringComparison.Ordinal);
        }

        /// <summary>The count's eight parts, those given with the slots they handed out and the others at zero.</summary>
        private static IEnumerable<CustomItem> PartItems(params (int Part, int Taken)[] taken) =>
            PartNumber.All.Select(part => Part(part.Value, taken.Where(entry => entry.Part == part.Value).Sum(entry => entry.Taken))).ToList();

        private static CustomItem Part(int part, int taken) => new("part-" + part, new DuelPoolPart(taken).ToJson());

        private static CustomItem Made(int slots) => new("made", new DuelPoolMade(slots).ToJson());

        /// <summary>The slot's item, holding a shipped level's board: the slots cycle through the first sixteen.</summary>
        private static CustomItem SlotItem(int number) => new("slot-" + number, PoolBoards.Board(number % 16).ToJson());

        /// <summary>The first item, with a board in each slot below the number.</summary>
        private static Func<string, IReadOnlyList<CustomItem>> FullSlots(int slots) => Items((FirstItem, Enumerable.Range(0, slots).Select(SlotItem).ToList()));

        private static Func<string, IReadOnlyList<CustomItem>> Items(params (string CustomId, IReadOnlyList<CustomItem> Items)[] items) =>
            customId => items.Where(item => item.CustomId == customId).Select(item => item.Items).SingleOrDefault() ?? Array.Empty<CustomItem>();

        private static IReadOnlyList<CustomItem> NoSlotItem(string customId) =>
            throw new InvalidOperationException("A pool with no slots made has no slots' item to read.");
    }
}
