using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace CoveredLotCloud.Pool
{
    /// <summary>
    /// What the Daily Lot's two Private custom items hold, read whole and checked: every key is a day's key, every board
    /// reads (a level's canonical text, its fingerprint and a par it can meet), and every day's figures read. Each fill
    /// reads the state before it writes and again after, so a value that does not read stops it whichever run wrote it.
    /// </summary>
    public sealed class PoolState
    {
        private PoolState(IReadOnlyDictionary<DailyDay, DailyBoard> boards, IReadOnlyDictionary<DailyDay, DailyFigures> figures)
        {
            Boards = boards;
            Figures = figures;
        }

        /// <summary>The pool's boards by their days.</summary>
        public IReadOnlyDictionary<DailyDay, DailyBoard> Boards { get; }

        /// <summary>Each day's figures by its day.</summary>
        public IReadOnlyDictionary<DailyDay, DailyFigures> Figures { get; }

        /// <summary>The state the UGS tool reads now. Throws <see cref="PoolException"/> when a call fails or a value does not read.</summary>
        public static PoolState Read(UgsCustomItems items) =>
            Of(items.Items(DailyBoard.CustomId), items.Items(DailyFigures.CustomId));

        /// <summary>The state of the two items' items. Throws <see cref="PoolException"/> naming the first one that does not read, by its day.</summary>
        public static PoolState Of(IEnumerable<CustomItem> boards, IEnumerable<CustomItem> figures) =>
            new(ByDay(boards, DailyBoard.CustomId, DailyBoard.FromJson), ByDay(figures, DailyFigures.CustomId, DailyFigures.FromJson));

        /// <summary>The days from today on, today included, up to the given number of days, that have no board, in order.</summary>
        public IReadOnlyList<DailyDay> MissingBoards(DailyDay today, int days) =>
            Enumerable.Range(0, days).Select(today.Plus).Where(day => !Boards.ContainsKey(day)).ToList();

        /// <summary>How many days in a row the pool holds a board for, from today on: 0 when it has none for today.</summary>
        public int DaysAhead(DailyDay today)
        {
            int ahead = 0;
            while (Boards.ContainsKey(today.Plus(ahead)))
            {
                ahead++;
            }

            return ahead;
        }

        private static IReadOnlyDictionary<DailyDay, T> ByDay<T>(IEnumerable<CustomItem> items, string customId, Func<JToken, T> read)
        {
            var byDay = new Dictionary<DailyDay, T>();
            foreach (CustomItem item in items)
            {
                // The key is not quoted: only this tool and the module write these items, so it may be anything.
                if (!DailyDay.Parse(item.Key).TryGet(out DailyDay day))
                {
                    throw new PoolException("The custom item " + customId + " holds a key that is not a day's key.");
                }

                T value;
                try
                {
                    value = read(item.Value);
                }
                catch (FormatException unreadable)
                {
                    throw new PoolException("The value of " + day.Key + " in " + customId + " does not read: " + unreadable.Message, unreadable);
                }

                if (!byDay.TryAdd(day, value))
                {
                    throw new PoolException("The custom item " + customId + " gave the key " + day.Key + " twice.");
                }
            }

            return byDay;
        }
    }
}
