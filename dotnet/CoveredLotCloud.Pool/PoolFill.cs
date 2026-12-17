using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace CoveredLotCloud.Pool
{
    /// <summary>A missing day and the board the fill gives it.</summary>
    public sealed record DayBoard(DailyDay Day, DailyBoard Board);

    /// <summary>
    /// One fill of the Daily Lot's pool (tools/daily-pool.sh). It reads and checks what the pool and the figures hold, has
    /// the engine generate a board for each day from today on that has none, and checks the boards. Then, for each such day
    /// in order, it writes the day's figures at zero when the day has none, and the day's board, so that no day already
    /// written changes and no two days share a board; and it reads the whole state back. It prints days and counts, never a board or the run's pack id.
    /// </summary>
    public static class PoolFill
    {
        /// <summary>Runs the fill: 0 when the pool holds a board for every day asked for, 1 when some still have none.</summary>
        public static int Run(PoolOptions options, TimeProvider clock, TextWriter output)
        {
            DailyDay today = DailyDay.Today(clock);
            var items = new UgsCustomItems(options);
            PoolState before = PoolState.Read(items);
            IReadOnlyList<DailyDay> missing = before.MissingBoards(today, options.Days);
            output.WriteLine(
                "Today is " + today.Key + " (UTC). The pool holds " + Count(before.Boards.Count) + " boards and " + Count(before.Figures.Count)
                + " days' figures, all of which read; it has a board for " + Count(options.Days - missing.Count) + " of the " + Count(options.Days)
                + " days from today on.");
            if (missing.Count == 0)
            {
                output.WriteLine(Ahead(today, before));
                return 0;
            }

            PoolRun run = PoolRun.Start(options.PoolDirectory, clock);
            output.WriteLine("Generating " + Count(missing.Count) + " boards into " + run.Folder + ".");
            EngineGen.Generate(options, run, missing.Count);
            IReadOnlyList<DailyBoard> boards = GeneratedBoards.Read(run.Folder, run.Pack);
            RefuseRepeats(before, boards);
            output.WriteLine("The engine made " + Count(boards.Count) + " boards, all of them checked; it rejected " + Count(missing.Count - boards.Count) + " slots.");
            List<DayBoard> given = missing.Zip(boards, (day, board) => new DayBoard(day, board)).ToList();
            if (given.Count == 0)
            {
                output.WriteLine("No board to write: run the fill again.");
                return 1;
            }

            if (options.DryRun)
            {
                output.WriteLine("Dry run: nothing written. The fill would write " + Count(given.Count) + " days, " + given[0].Day.Key + " to " + given[^1].Day.Key + ".");
                return given.Count == missing.Count ? 0 : 1;
            }

            foreach (DayBoard entry in given)
            {
                if (!before.Figures.ContainsKey(entry.Day))
                {
                    items.Create(DailyFigures.CustomId, entry.Day.Key, DailyFigures.Zero.ToJson());
                }

                items.Create(DailyBoard.CustomId, entry.Day.Key, entry.Board.ToJson());
                output.WriteLine("Wrote " + entry.Day.Key + ".");
            }

            PoolState after = PoolState.Read(items);
            foreach (DayBoard entry in given)
            {
                if (!after.Boards.TryGetValue(entry.Day, out DailyBoard? stored) || !after.Figures.ContainsKey(entry.Day))
                {
                    throw new PoolException("The board or the figures of " + entry.Day.Key + " are not there after the write.");
                }

                if (!stored.Fingerprint.Equals(entry.Board.Fingerprint))
                {
                    throw new PoolException("The pool's board of " + entry.Day.Key + " is not the board written.");
                }
            }

            output.WriteLine("Read back: every board and day's figures reads, and each board written is there with its fingerprint.");
            output.WriteLine(Ahead(today, after));
            if (given.Count < missing.Count)
            {
                output.WriteLine(Count(missing.Count - given.Count) + " days still have no board: run the fill again.");
                return 1;
            }

            return 0;
        }

        /// <summary>No two days may share a board: a board the pool holds already, or one the run made twice, stops the fill.</summary>
        private static void RefuseRepeats(PoolState before, IReadOnlyList<DailyBoard> boards)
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
