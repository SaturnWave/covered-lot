using System;
using System.Collections.Generic;
using System.Linq;

namespace CoveredLotCloud.Pool
{
    /// <summary>
    /// What the Daily Lot's Private custom items hold, read whole and checked: the pool, with a board for each day (a level's
    /// canonical text, its fingerprint and a par it can meet), and the months' items of the figures' parts (Q185), with a
    /// part for each day and part number. Every key names a day, or a day of the item's month and a part; every value reads;
    /// and the parts of each day that holds them all add up as the phone reads figures. Each fill reads the state before it
    /// writes and again after, so a value that does not read stops it whichever run wrote it.
    /// </summary>
    public sealed class PoolState
    {
        /// <summary>The parts each day holds, by its day; a day that holds none has no entry.</summary>
        private readonly IReadOnlyDictionary<DailyDay, Dictionary<PartNumber, FiguresPart>> _parts;

        private PoolState(
            IReadOnlyDictionary<DailyDay, PoolBoard> boards,
            IReadOnlyDictionary<DailyDay, Dictionary<PartNumber, FiguresPart>> parts,
            IReadOnlyDictionary<DailyDay, DailyFigures> figures)
        {
            Boards = boards;
            _parts = parts;
            Figures = figures;
        }

        /// <summary>The pool's boards by their days.</summary>
        public IReadOnlyDictionary<DailyDay, PoolBoard> Boards { get; }

        /// <summary>The figures of each day that holds every part, by its day: the parts added up.</summary>
        public IReadOnlyDictionary<DailyDay, DailyFigures> Figures { get; }

        /// <summary>
        /// The state the UGS tool reads now: the pool, and the parts' items of the months of its days and of the days asked
        /// for. Throws <see cref="PoolException"/> when a call fails, a value does not read, or a day's parts do not add up.
        /// </summary>
        public static PoolState Read(UgsCustomItems items, IEnumerable<DailyDay> asked) =>
            Of(items.Items(DailyPoolItem.CustomId), items.Items, asked);

        /// <summary>
        /// The state of the pool's items, and of the parts' items that <paramref name="partsOf"/> gives by their custom ids:
        /// those of the months of the pool's days and of the days asked for. Throws <see cref="PoolException"/> naming the
        /// first value that does not read, by its day, or the first day whose parts do not add up.
        /// </summary>
        public static PoolState Of(IEnumerable<CustomItem> boards, Func<string, IReadOnlyList<CustomItem>> partsOf, IEnumerable<DailyDay> asked)
        {
            IReadOnlyDictionary<DailyDay, PoolBoard> boardsByDay = BoardsByDay(boards);
            var parts = new Dictionary<DailyDay, Dictionary<PartNumber, FiguresPart>>();
            IEnumerable<string> partItems = boardsByDay.Keys.Concat(asked)
                .Select(FiguresParts.CustomIdOf)
                .Distinct(StringComparer.Ordinal)
                .OrderBy(customId => customId, StringComparer.Ordinal);
            foreach (string customId in partItems)
            {
                AddParts(parts, customId, partsOf(customId));
            }

            Dictionary<DailyDay, DailyFigures> figures = parts
                .Where(day => day.Value.Count == PartNumber.Count)
                .ToDictionary(day => day.Key, day => FiguresOf(day.Key, day.Value.Values));
            return new PoolState(boardsByDay, parts, figures);
        }

        /// <summary>
        /// The pool's boards by their days as the UGS tool reads them now, without the figures' parts. Throws
        /// <see cref="PoolException"/> when a call fails or a value does not read.
        /// </summary>
        public static IReadOnlyDictionary<DailyDay, PoolBoard> ReadBoards(UgsCustomItems items) => BoardsByDay(items.Items(DailyPoolItem.CustomId));

        /// <summary>The days from today on, today included, up to the given number of days, that have no board, in order.</summary>
        public IReadOnlyList<DailyDay> MissingBoards(DailyDay today, int days) =>
            Enumerable.Range(0, days).Select(today.Plus).Where(day => !Boards.ContainsKey(day)).ToList();

        /// <summary>The days with a board that lack a part of their figures, in order.</summary>
        public IReadOnlyList<DailyDay> BoardDaysMissingParts() =>
            Boards.Keys.Where(day => !Figures.ContainsKey(day)).OrderBy(day => day).ToList();

        /// <summary>The parts of its figures the day lacks, in the order of their numbers.</summary>
        public IReadOnlyList<PartNumber> MissingParts(DailyDay day) =>
            PartNumber.All.Where(part => !(_parts.TryGetValue(day, out Dictionary<PartNumber, FiguresPart>? held) && held.ContainsKey(part))).ToList();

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

        private static IReadOnlyDictionary<DailyDay, PoolBoard> BoardsByDay(IEnumerable<CustomItem> items)
        {
            var byDay = new Dictionary<DailyDay, PoolBoard>();
            foreach (CustomItem item in items)
            {
                // The key is not quoted: only this tool and the module write these items, so it may be anything.
                if (!DailyDay.Parse(item.Key).TryGet(out DailyDay day))
                {
                    throw new PoolException("The custom item " + DailyPoolItem.CustomId + " holds a key that is not a day's key.");
                }

                PoolBoard board;
                try
                {
                    board = PoolBoard.FromJson(item.Value);
                }
                catch (FormatException unreadable)
                {
                    throw new PoolException("The value of " + day.Key + " in " + DailyPoolItem.CustomId + " does not read: " + unreadable.Message, unreadable);
                }

                if (!byDay.TryAdd(day, board))
                {
                    throw new PoolException("The custom item " + DailyPoolItem.CustomId + " gave the key " + day.Key + " twice.");
                }
            }

            return byDay;
        }

        private static void AddParts(Dictionary<DailyDay, Dictionary<PartNumber, FiguresPart>> parts, string customId, IEnumerable<CustomItem> items)
        {
            foreach (CustomItem item in items)
            {
                // The key is not quoted, as in the pool's item.
                if (!FiguresParts.ParseKey(item.Key).TryGet(out (DailyDay Day, PartNumber Part) named) || FiguresParts.CustomIdOf(named.Day) != customId)
                {
                    throw new PoolException("The custom item " + customId + " holds a key that is not a part of a day of its month.");
                }

                FiguresPart part;
                try
                {
                    part = FiguresPart.FromJson(item.Value);
                }
                catch (FormatException unreadable)
                {
                    throw new PoolException("Part " + named.Part + " of " + named.Day.Key + " in " + customId + " does not read: " + unreadable.Message, unreadable);
                }

                if (!parts.TryGetValue(named.Day, out Dictionary<PartNumber, FiguresPart>? held))
                {
                    held = new Dictionary<PartNumber, FiguresPart>();
                    parts.Add(named.Day, held);
                }

                if (!held.TryAdd(named.Part, part))
                {
                    throw new PoolException("The custom item " + customId + " gave part " + named.Part + " of " + named.Day.Key + " twice.");
                }
            }
        }

        private static DailyFigures FiguresOf(DailyDay day, IEnumerable<FiguresPart> parts)
        {
            try
            {
                return DailyFigures.Of(parts);
            }
            catch (FormatException unreadable)
            {
                throw new PoolException("The parts of the figures of " + day.Key + " do not add up: " + unreadable.Message, unreadable);
            }
        }
    }
}
