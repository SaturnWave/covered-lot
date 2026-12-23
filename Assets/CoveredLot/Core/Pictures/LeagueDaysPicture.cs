using System.Collections.Generic;
using CoveredLot.Core.Daily;
using CoveredLot.Core.Online;
using PuzzleCore;

namespace CoveredLot.Core.Pictures
{
    /// <summary>
    /// A day of a league period: a punched hole with the points its first try earned, none included, once that try has ended;
    /// a printed ring while it can still be played; whole paper for a past day not played.
    /// </summary>
    public sealed class LeagueDayPicture
    {
        internal LeagueDayPicture(DailyRowDay day)
        {
            if (DailyMarks.PointsOf(day.Mark).TryGet(out LeaguePoints points))
            {
                Hole = DayHole.Punched;
                Points = Option.Some(Copy.LeagueNumber(points.Value));
            }
            else
            {
                Hole = day.Place == RowDayPlace.Past ? DayHole.None : DayHole.Ring;
                Points = Option.None<string>();
            }
        }

        public DayHole Hole { get; }

        /// <summary>"3"; None while the day has none to show.</summary>
        public Option<string> Points { get; }
    }

    /// <summary>The days of a league period in weeks from Monday: a week's one row of seven, or a month's calendar.</summary>
    public sealed class LeagueDaysPicture
    {
        private const int DaysInWeek = 7;

        private static readonly ReadOnlyArray<Weekday> FromMonday = ReadOnlyArray.Of(
            Weekday.Monday, Weekday.Tuesday, Weekday.Wednesday, Weekday.Thursday, Weekday.Friday, Weekday.Saturday, Weekday.Sunday);

        private LeagueDaysPicture(ReadOnlyArray<ReadOnlyArray<Option<LeagueDayPicture>>> weeks)
        {
            var names = new List<string>(DaysInWeek);
            foreach (Weekday weekday in FromMonday)
            {
                names.Add(Copy.ShortNameOf(weekday));
            }

            Names = ReadOnlyArray.CopyOf(names);
            Weeks = weeks;
        }

        /// <summary>"MON" to "SUN", over the seven columns.</summary>
        public ReadOnlyArray<string> Names { get; }

        /// <summary>The weeks, each of seven places; None at a place before the period's first day or after its last.</summary>
        public ReadOnlyArray<ReadOnlyArray<Option<LeagueDayPicture>>> Weeks { get; }

        /// <summary>The days in their weeks; the first one's weekday says how many places before it are empty.</summary>
        internal static LeagueDaysPicture Of(ReadOnlyArray<DailyRowDay> days)
        {
            var places = new List<Option<LeagueDayPicture>>();
            for (int before = days.IsEmpty ? 0 : ColumnOf(days[0]); before > 0; before--)
            {
                places.Add(Option.None<LeagueDayPicture>());
            }

            foreach (DailyRowDay day in days)
            {
                places.Add(Option.Some(new LeagueDayPicture(day)));
            }

            var weeks = new List<ReadOnlyArray<Option<LeagueDayPicture>>>();
            for (int start = 0; start < places.Count; start += DaysInWeek)
            {
                var week = new List<Option<LeagueDayPicture>>(DaysInWeek);
                for (int place = start; place < start + DaysInWeek; place++)
                {
                    week.Add(place < places.Count ? places[place] : Option.None<LeagueDayPicture>());
                }

                weeks.Add(ReadOnlyArray.CopyOf(week));
            }

            return new LeagueDaysPicture(ReadOnlyArray.CopyOf(weeks));
        }

        private static int ColumnOf(DailyRowDay day) => (int)CalendarDate.Of(day.Day).Weekday - (int)Weekday.Monday;
    }
}
