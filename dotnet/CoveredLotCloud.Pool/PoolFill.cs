using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace CoveredLotCloud.Pool
{
    /// <summary>A missing day and the board the fill gives it.</summary>
    public sealed record DayBoard(DailyDay Day, PoolBoard Board);

    /// <summary>
    /// One fill of the Daily Lot's pool (tools/daily-pool.sh). It reads and checks what the pool and the figures' parts hold,
    /// and has the engine generate a board for each day from today on that has none, and checks the boards. Then it writes
    /// at zero each part of the figures that a day with a board lacks (Q185); and for each new day in order, the parts it
    /// lacks first and then its board, so that the module never meets a board without its parts, no day already written
    /// changes, and no two days share a board. Last it reads the whole state back. A part is written only where the state
    /// read holds none, and the module writes no part of a day that lacks one, so the fill never overwrites a count. It
    /// prints days and counts, never a board or the run's pack id.
    /// </summary>
    public static class PoolFill
    {
        /// <summary>Runs the fill for the days asked for: 0 when the pool holds a board for every one, 1 when some still have none.</summary>
        public static int Run(PoolOptions options, int days, TimeProvider clock, TextWriter output)
        {
            DailyDay today = DailyDay.Today(clock);
            List<DailyDay> asked = Enumerable.Range(0, days).Select(today.Plus).ToList();
            var items = new UgsCustomItems(options);
            PoolState before = PoolState.Read(items, asked);
            IReadOnlyList<DailyDay> missing = before.MissingBoards(today, days);
            IReadOnlyList<DailyDay> unfinished = before.BoardDaysMissingParts();
            output.WriteLine(
                "Today is " + today.Key + " (UTC). The pool holds " + Count(before.Boards.Count) + " boards and every part of the figures of "
                + Count(before.Figures.Count) + " days, all of which read and add up. It has a board for " + Count(days - missing.Count)
                + " of the " + Count(days) + " days from today on, and " + Count(unfinished.Count) + " days with a board lack parts of their figures.");
            if (missing.Count == 0 && unfinished.Count == 0)
            {
                output.WriteLine(Ahead(today, before));
                return 0;
            }

            IReadOnlyList<DayBoard> given = missing.Count == 0 ? Array.Empty<DayBoard>() : BoardsFor(missing, before, options, clock, output);
            if (given.Count == 0 && unfinished.Count == 0)
            {
                output.WriteLine("No board to write: run the fill again.");
                return 1;
            }

            if (options.DryRun)
            {
                int parts = unfinished.Concat(given.Select(entry => entry.Day)).Sum(day => before.MissingParts(day).Count);
                string newDays = given.Count == 0 ? "no new day" : Count(given.Count) + " new days, " + given[0].Day.Key + " to " + given[^1].Day.Key;
                output.WriteLine("Dry run: nothing written. The fill would write " + Count(parts) + " parts of the figures, for "
                    + Count(unfinished.Count) + " days with a board and the new days, and " + newDays + ".");
                return given.Count == missing.Count ? 0 : 1;
            }

            foreach (DailyDay day in unfinished)
            {
                WriteMissingParts(items, before, day);
                output.WriteLine("Wrote the missing parts of the figures of " + day.Key + ".");
            }

            foreach (DayBoard entry in given)
            {
                WriteMissingParts(items, before, entry.Day);
                items.Create(DailyPoolItem.CustomId, entry.Day.Key, entry.Board.ToJson());
                output.WriteLine("Wrote " + entry.Day.Key + ".");
            }

            PoolState after = PoolState.Read(items, asked);
            IReadOnlyList<DailyDay> lacking = after.BoardDaysMissingParts();
            if (lacking.Count > 0)
            {
                throw new PoolException("The figures of " + lacking[0].Key + " lack parts after the write.");
            }

            foreach (DayBoard entry in given)
            {
                if (!after.Boards.TryGetValue(entry.Day, out PoolBoard? stored))
                {
                    throw new PoolException("The board of " + entry.Day.Key + " is not there after the write.");
                }

                if (!stored.Fingerprint.Equals(entry.Board.Fingerprint))
                {
                    throw new PoolException("The pool's board of " + entry.Day.Key + " is not the board written.");
                }
            }

            output.WriteLine("Read back: every board and part reads, every day with a board holds every part of its figures, and each board written is there with its fingerprint.");
            output.WriteLine(Ahead(today, after));
            if (given.Count < missing.Count)
            {
                output.WriteLine(Count(missing.Count - given.Count) + " days still have no board: run the fill again.");
                return 1;
            }

            return 0;
        }

        /// <summary>Has the engine generate a board for each missing day, checks them, and gives them to the days in order.</summary>
        private static IReadOnlyList<DayBoard> BoardsFor(IReadOnlyList<DailyDay> missing, PoolState before, PoolOptions options, TimeProvider clock, TextWriter output)
        {
            PoolRun run = PoolRun.Start(options.PoolDirectory, options.Ask, clock);
            output.WriteLine("Generating " + Count(missing.Count) + " boards into " + run.Folder + ".");
            EngineGen.Generate(options, run, missing.Count);
            IReadOnlyList<PoolBoard> boards = GeneratedBoards.Read(run.Folder, run.Pack);
            RefuseRepeats(before, boards);
            output.WriteLine("The engine made " + Count(boards.Count) + " boards, all of them checked; it rejected " + Count(missing.Count - boards.Count) + " slots.");
            return missing.Zip(boards, (day, board) => new DayBoard(day, board)).ToList();
        }

        /// <summary>Writes at zero each part of its figures the day lacked when the state was read.</summary>
        private static void WriteMissingParts(UgsCustomItems items, PoolState before, DailyDay day)
        {
            foreach (PartNumber part in before.MissingParts(day))
            {
                items.Create(FiguresParts.CustomIdOf(day), FiguresParts.KeyOf(day, part), FiguresPart.Zero.ToJson());
            }
        }

        /// <summary>No two days may share a board: a board the pool holds already, or one the run made twice, stops the fill.</summary>
        private static void RefuseRepeats(PoolState before, IReadOnlyList<PoolBoard> boards)
        {
            var seen = new HashSet<string>(before.Boards.Values.Select(board => board.Fingerprint.Hex), StringComparer.Ordinal);
            if (!boards.All(board => seen.Add(board.Fingerprint.Hex)))
            {
                throw new PoolException("The engine made a board the pool holds already, or the same board twice: run the fill again.");
            }
        }

        private static string Ahead(DailyDay today, PoolState state)
        {
            int ahead = state.DaysAhead(today);
            return ahead == 0
                ? "The pool has no board for today."
                : "The pool holds a board for each day from " + today.Key + " to " + today.Plus(ahead - 1).Key + ": " + Count(ahead) + " days.";
        }

        private static string Count(int count) => count.ToString(CultureInfo.InvariantCulture);
    }
}
