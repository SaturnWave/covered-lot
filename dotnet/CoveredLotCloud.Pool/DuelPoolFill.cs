using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using PuzzleCore;

namespace CoveredLotCloud.Pool
{
    /// <summary>
    /// One fill of the duels' pool (tools/duel-pool.sh, docs/duel-server.md section 1). It reads and checks the pool, has
    /// the engine generate the boards it lacks to have the boards asked for left to hand out, and checks them: none may be
    /// a board of the Daily Lot's pool, one the duels' pool holds, or another of the run's. Then it writes at zero each part
    /// the count lacks, the boards in new slots from the slots made on, and reads them back; only then does it raise the
    /// slots made, so the count never hands out a slot before its board is there. It writes no part that holds a value and
    /// no slot below the slots made, so it never changes what a take reads. Two fills at once would write the same new
    /// slots: run one at a time. It prints counts and slot numbers, never a board or the run's pack id.
    /// </summary>
    public static class DuelPoolFill
    {
        /// <summary>How many boards the fill writes between two lines that say how far it has come.</summary>
        private const int WritesPerLine = 50;

        /// <summary>Runs the fill: 0 when the pool has the boards asked for left to hand out, 1 when it still lacks some.</summary>
        public static int Run(PoolOptions options, int boards, TimeProvider clock, TextWriter output)
        {
            var items = new UgsCustomItems(options);
            DuelPoolState before = DuelPoolState.Read(items);
            output.WriteLine(
                "The duels' pool has made " + Count(before.Made) + " slots: " + Count(before.Left) + " boards are left to hand out, "
                + Count(before.LeftBehind) + " slots handed out still hold their board, " + Count(before.Unfinished)
                + " slots past the slots made hold an unfinished fill's board, and the count lacks " + Count(before.MissingParts.Count)
                + " parts. All of it reads and adds up.");
            int needed = Math.Max(0, boards - before.Left);
            if (needed == 0)
            {
                output.WriteLine("It has the " + Count(boards) + " boards asked for left to hand out: nothing to write.");
                return 0;
            }

            IReadOnlyList<PoolBoard> made = BoardsFor(needed, before, items, options, clock, output);
            if (made.Count == 0)
            {
                output.WriteLine("No board to write: run the fill again.");
                return 1;
            }

            IReadOnlyList<DuelSlot> slots = Enumerable.Range(before.Made, made.Count).Select(number => new DuelSlot(number)).ToList();
            if (options.DryRun)
            {
                output.WriteLine(
                    "Dry run: nothing written. The fill would write " + Count(before.MissingParts.Count) + " parts at zero and "
                    + Count(made.Count) + " boards, in slots " + slots[0] + " to " + slots[^1] + ".");
                return made.Count == needed ? 0 : 1;
            }

            foreach (PartNumber part in before.MissingParts)
            {
                items.Create(DuelPoolItems.Count, DuelPoolItems.KeyOf(part), DuelPoolPart.Zero.ToJson());
            }

            for (int index = 0; index < made.Count; index++)
            {
                // An unfinished fill may have left a board in the slot: no take can reach it before the slots made pass it.
                items.Overwrite(DuelPoolItems.OfSlot(slots[index]), DuelPoolItems.KeyOf(slots[index]), made[index].ToJson());
                if ((index + 1) % WritesPerLine == 0 || index + 1 == made.Count)
                {
                    output.WriteLine("Wrote " + Count(index + 1) + " of " + Count(made.Count) + " boards.");
                }
            }

            CheckWritten(items, slots, made);
            output.WriteLine("Read back: each board written is in its slot with its fingerprint.");
            int madeAfter = before.Made + made.Count;
            items.Overwrite(DuelPoolItems.Count, DuelPoolItems.MadeKey, new DuelPoolMade(madeAfter).ToJson());
            DuelPoolState after = DuelPoolState.Read(items);
            if (after.Made != madeAfter)
            {
                throw new PoolException("The duels' pool's slots made are not the fill's after its write.");
            }

            output.WriteLine(
                "Read back: the count holds every part and " + Count(after.Made) + " slots made; " + Count(after.Left)
                + " boards are left to hand out, all of them there.");
            if (made.Count < needed)
            {
                output.WriteLine(Count(needed - made.Count) + " boards are still missing: run the fill again.");
                return 1;
            }

            return 0;
        }

        /// <summary>Has the engine generate the boards, checks them, and refuses any that either pool holds or the run made twice.</summary>
        private static IReadOnlyList<PoolBoard> BoardsFor(int needed, DuelPoolState before, UgsCustomItems items, PoolOptions options, TimeProvider clock, TextWriter output)
        {
            IReadOnlyDictionary<DailyDay, PoolBoard> daily = PoolState.ReadBoards(items);
            PoolRun run = PoolRun.Start(options.PoolDirectory, options.Ask, clock);
            output.WriteLine("Generating " + Count(needed) + " boards into " + run.Folder + ".");
            EngineGen.Generate(options, run, needed);
            IReadOnlyList<PoolBoard> boards = GeneratedBoards.Read(run.Folder, run.Pack);
            var seen = new HashSet<string>(daily.Values.Concat(before.Boards.Values).Select(board => board.Fingerprint.Hex), StringComparer.Ordinal);
            if (!boards.All(board => seen.Add(board.Fingerprint.Hex)))
            {
                throw new PoolException("The engine made a board one of the pools holds already, or the same board twice: run the fill again.");
            }

            output.WriteLine(
                "The engine made " + Count(boards.Count) + " boards, all of them checked and in neither pool; it left out "
                + Count(needed - boards.Count) + " it rejected.");
            return boards;
        }

        /// <summary>Reads the new slots' items back: each new slot must hold the board written, before the count can hand it out.</summary>
        private static void CheckWritten(UgsCustomItems items, IReadOnlyList<DuelSlot> slots, IReadOnlyList<PoolBoard> boards)
        {
            var stored = new Dictionary<DuelSlot, CustomItem>();
            foreach (string customId in slots.Select(DuelPoolItems.OfSlot).Distinct(StringComparer.Ordinal))
            {
                foreach (CustomItem item in items.Items(customId))
                {
                    if (DuelPoolItems.SlotOf(customId, item.Key).TryGet(out DuelSlot slot))
                    {
                        stored[slot] = item;
                    }
                }
            }

            for (int index = 0; index < slots.Count; index++)
            {
                if (!stored.TryGetValue(slots[index], out CustomItem? item) || !BoardIn(item, slots[index]).Fingerprint.Equals(boards[index].Fingerprint))
                {
                    throw new PoolException("Slot " + slots[index] + " does not hold the board written after the write.");
                }
            }
        }

        private static PoolBoard BoardIn(CustomItem item, DuelSlot slot)
        {
            try
            {
                return PoolBoard.FromJson(item.Value);
            }
            catch (FormatException unreadable)
            {
                throw new PoolException("The board of slot " + slot + " does not read after the write: " + unreadable.Message, unreadable);
            }
        }

        private static string Count(int count) => count.ToString(CultureInfo.InvariantCulture);
    }
}
