using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CoveredLot.Core.Tests.Support;
using CoveredLotCloud;
using PuzzleCore;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// Taking a board from the duels' pool (docs/duel-server.md section 1): a take writes its part one higher under the
    /// part's lock, then reads that part's next slot and deletes it under the slot's lock, and answers its board; a pool
    /// not made or with no slot left gives none; a part with none left sends the take on to the next; a part another take
    /// wrote first sends it on after a pause, up to a bound; a slot with no board, or one changed before its delete, is
    /// passed over, up to a bound; and takes one after another hand out every board once.
    /// </summary>
    public sealed class DuelPoolTests
    {
        private static readonly DateTimeOffset Noon = new(2026, 12, 19, 12, 0, 0, TimeSpan.Zero);

        private readonly MemoryDuelPool _pool = new();
        private readonly IReadOnlyList<PoolBoard> _boards = PoolBoards.Boards(16);
        private ScriptedPartSpread _spread = new(Part(3));

        [Fact]
        public async Task A_take_writes_its_part_one_higher_then_reads_and_deletes_the_part_s_next_slot()
        {
            _pool.Fill(_boards);

            TakenBoard taken = await TakeAsync();

            Assert.Equal(new DuelSlot(3), taken.Slot);
            Assert.Equal(_boards[3].Fingerprint, taken.Board.Fingerprint);
            Assert.Equal(new[] { "read count", "write part-3", "read slot-3", "delete slot-3" }, _pool.Calls);
            Assert.DoesNotContain(new DuelSlot(3), _pool.Slots);
            Assert.Equal(1, _pool.TakenThrough(Part(3)));
            Assert.Empty(_spread.Pauses);
        }

        [Fact]
        public async Task Takes_through_one_part_get_its_slots_in_order_and_then_the_next_part_s()
        {
            _pool.Fill(_boards);
            _spread = new ScriptedPartSpread(Part(2));

            Assert.Equal(new[] { 2, 10, 3 }, new[] { (await TakeAsync()).Slot.Number, (await TakeAsync()).Slot.Number, (await TakeAsync()).Slot.Number });
        }

        [Fact]
        public async Task A_pool_not_made_yet_gives_no_board()
        {
            Assert.Equal(Option.None<TakenBoard>(), await Pool().TakeAsync());
            _pool.WriteParts();
            Assert.Equal(Option.None<TakenBoard>(), await Pool().TakeAsync());
            Assert.Equal(new[] { "read count", "read count" }, _pool.Calls);
        }

        [Fact]
        public async Task A_pool_with_no_slot_left_gives_no_board()
        {
            _pool.Fill(_boards.Take(3));
            _spread = new ScriptedPartSpread(Part(0), Part(1), Part(2), Part(3));

            Assert.Equal(new[] { 0, 1, 2 }, new[] { (await TakeAsync()).Slot.Number, (await TakeAsync()).Slot.Number, (await TakeAsync()).Slot.Number });
            int callsBefore = _pool.Calls.Count;

            Assert.Equal(Option.None<TakenBoard>(), await Pool().TakeAsync());
            Assert.Equal(new[] { "read count" }, _pool.Calls.Skip(callsBefore));
        }

        [Fact]
        public async Task A_part_with_no_slot_left_sends_the_take_on_to_the_next_part_that_has_one()
        {
            _pool.Fill(_boards.Take(3));
            _spread = new ScriptedPartSpread(Part(5));

            Assert.Equal(new DuelSlot(0), (await TakeAsync()).Slot);
            Assert.Equal(new[] { "read count", "write part-0", "read slot-0", "delete slot-0" }, _pool.Calls);
        }

        [Theory]
        [InlineData(1)]
        [InlineData(DuelPool.PartWriteAttempts - 1)]
        public async Task A_part_another_take_writes_first_sends_the_take_on_to_another_part_after_a_pause(int writtenFirst)
        {
            _pool.Fill(_boards);
            for (int write = 0; write < writtenFirst; write++)
            {
                _pool.BeforeNextPartWrite(part => _pool.TakeThrough(part));
            }

            TakenBoard taken = await TakeAsync();

            PartNumber last = Part((3 + writtenFirst) % PartNumber.Count);
            DuelSlot expected = DuelSlot.Of(last, writtenFirst / PartNumber.Count);
            Assert.Equal(expected, taken.Slot);
            Assert.Equal(_boards[expected.Number].Fingerprint, taken.Board.Fingerprint);
            Assert.Equal(
                Enumerable.Range(3, writtenFirst + 1).Select(part => "write part-" + (part % PartNumber.Count)),
                _pool.Calls.Where(call => call.StartsWith("write", StringComparison.Ordinal)));
            Assert.Equal(Enumerable.Range(1, writtenFirst), _spread.Pauses);
        }

        [Fact]
        public async Task A_take_whose_part_another_take_writes_first_on_every_try_is_refused()
        {
            _pool.Fill(_boards);
            for (int write = 0; write < DuelPool.PartWriteAttempts; write++)
            {
                _pool.BeforeNextPartWrite(part => _pool.TakeThrough(part));
            }

            await Assert.ThrowsAsync<InvalidOperationException>(() => Pool().TakeAsync());
            Assert.Equal(Enumerable.Range(1, DuelPool.PartWriteAttempts - 1), _spread.Pauses);
            Assert.DoesNotContain(_pool.Calls, call => call.StartsWith("delete", StringComparison.Ordinal));
            Assert.Equal(_boards.Count, _pool.Slots.Count);
        }

        [Fact]
        public async Task A_slot_with_no_board_left_is_passed_over_for_the_part_s_next_slot()
        {
            _pool.Fill(_boards);
            _pool.DeleteSlot(new DuelSlot(2));
            _spread = new ScriptedPartSpread(Part(2));

            TakenBoard taken = await TakeAsync();

            Assert.Equal(new DuelSlot(10), taken.Slot);
            Assert.Equal(_boards[10].Fingerprint, taken.Board.Fingerprint);
            Assert.Equal(
                new[] { "read count", "write part-2", "read slot-2", "read count", "write part-2", "read slot-10", "delete slot-10" },
                _pool.Calls);
            Assert.Equal(2, _pool.TakenThrough(Part(2)));
        }

        [Fact]
        public async Task A_slot_changed_between_its_read_and_its_delete_is_passed_over_and_stays_in_the_pool()
        {
            _pool.Fill(_boards);
            _pool.BeforeNextSlotDelete(slot => _pool.Rewrite(slot));
            _spread = new ScriptedPartSpread(Part(4));

            TakenBoard taken = await TakeAsync();

            Assert.Equal(new DuelSlot(12), taken.Slot);
            Assert.Contains(new DuelSlot(4), _pool.Slots);
            Assert.DoesNotContain(new DuelSlot(12), _pool.Slots);
        }

        [Fact]
        public async Task A_take_that_meets_more_slots_with_no_board_than_it_passes_over_is_refused()
        {
            _pool.Fill(Enumerable.Range(0, 40).Select(number => _boards[number % _boards.Count]));
            foreach (int turn in Enumerable.Range(0, DuelPool.MostPassedOver + 1))
            {
                _pool.DeleteSlot(DuelSlot.Of(Part(2), turn));
            }

            _spread = new ScriptedPartSpread(Part(2));

            await Assert.ThrowsAsync<InvalidOperationException>(() => Pool().TakeAsync());
            Assert.Equal(DuelPool.MostPassedOver + 1, _pool.Calls.Count(call => call.StartsWith("read slot", StringComparison.Ordinal)));
        }

        [Fact]
        public async Task Takes_one_after_another_hand_out_every_board_once_and_then_none()
        {
            _pool.Fill(_boards.Take(12));
            _spread = new ScriptedPartSpread(Part(5), Part(1), Part(5), Part(7), Part(0), Part(5), Part(3), Part(3), Part(6), Part(2), Part(4), Part(1), Part(0));

            var taken = new List<TakenBoard>();
            while ((await Pool().TakeAsync()).TryGet(out TakenBoard? board))
            {
                taken.Add(board);
            }

            Assert.Equal(Enumerable.Range(0, 12), taken.Select(board => board.Slot.Number).OrderBy(number => number));
            Assert.Equal(
                _boards.Take(12).Select(board => board.Fingerprint.Hex).OrderBy(hex => hex, StringComparer.Ordinal),
                taken.Select(board => board.Board.Fingerprint.Hex).OrderBy(hex => hex, StringComparer.Ordinal));
            Assert.Empty(_pool.Slots);
        }

        private DuelPool Pool() => new(_pool, _spread, new FixedTimeProvider(Noon));

        private async Task<TakenBoard> TakeAsync() =>
            (await Pool().TakeAsync()).TryGet(out TakenBoard? taken) ? taken : throw new InvalidOperationException("The pool gave no board.");

        private static PartNumber Part(int value) => PartNumber.Of(value);
    }
}
