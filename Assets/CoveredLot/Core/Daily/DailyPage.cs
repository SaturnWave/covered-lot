using System.Collections.Generic;
using PuzzleCore;
using SharedClient;

namespace CoveredLot.Core.Daily
{
    /// <summary>Where a day of the page's row stands to the page's own day.</summary>
    public enum RowDayPlace
    {
        Past,

        /// <summary>The page's own day.</summary>
        Today,

        ToCome,
    }

    /// <summary>A day in a page's row: the Daily Lot's seven, or a league period's.</summary>
    public sealed class DailyRowDay
    {
        internal DailyRowDay(UtcDay day, RowDayPlace place, DailyMark mark)
        {
            Day = day;
            Place = place;
            Mark = mark;
        }

        public UtcDay Day { get; }

        public RowDayPlace Place { get; }

        public DailyMark Mark { get; }

        /// <summary>The day on a page of today's, with its mark in the player's days.</summary>
        internal static DailyRowDay Of(UtcDay day, UtcDay today, DailyDays days) => new(day, PlaceOf(day, today), days.Of(day));

        private static RowDayPlace PlaceOf(UtcDay day, UtcDay today) =>
            day == today ? RowDayPlace.Today : day < today ? RowDayPlace.Past : RowDayPlace.ToCome;
    }

    /// <summary>
    /// A day of the Daily Lot as its page shows it, and the home's ticket in short: how the player stands with the day's lot,
    /// their totals, and the row of seven days.
    /// </summary>
    public sealed class DailyPage
    {
        private const int DaysInRow = 7;

        private DailyPage(
            UtcDay day, DailyStanding standing, DailyMark mark, DailyCounts counts, ReadOnlyArray<DailyRowDay> row, bool isFirstLot, bool isNew, StreakSwitch streak)
        {
            Day = day;
            Standing = standing;
            Mark = mark;
            Counts = counts;
            Row = row;
            IsFirstLot = isFirstLot;
            IsNew = isNew;
            Streak = streak;
        }

        public UtcDay Day { get; }

        public DailyStanding Standing { get; }

        /// <summary>What the day has come to, later tries included.</summary>
        public DailyMark Mark { get; }

        public DailyCounts Counts { get; }

        /// <summary>The seven days the page shows (<see cref="DailyDays.RowStartOn"/>).</summary>
        public ReadOnlyArray<DailyRowDay> Row { get; }

        /// <summary>Whether no try of the player's has ended yet, at this day's lot or any other.</summary>
        public bool IsFirstLot { get; }

        /// <summary>Whether the player has never been on the page, which the home's ticket says.</summary>
        public bool IsNew { get; }

        /// <summary>Whether the page shows the player's days in a row and the row of seven, or their totals alone.</summary>
        public StreakSwitch Streak { get; }

        /// <param name="day">The page's day.</param>
        /// <param name="standing">How the player stands with its lot.</param>
        /// <param name="book">The player's book, for their days, whether they have been on the page and whether they see their streak.</param>
        internal static DailyPage Of(UtcDay day, DailyStanding standing, DailyBook book)
        {
            UtcDay first = book.Days.RowStartOn(day);
            var row = new List<DailyRowDay>(DaysInRow);
            for (int index = 0; index < DaysInRow; index++)
            {
                row.Add(DailyRowDay.Of(new UtcDay(first.Number + index), day, book.Days));
            }

            return new DailyPage(
                day,
                standing,
                book.Days.Of(day),
                book.Days.CountsOn(day),
                ReadOnlyArray.CopyOf(row),
                isFirstLot: book.Days.IsEmpty,
                isNew: !book.PageSeen,
                book.Streak);
        }
    }
}
