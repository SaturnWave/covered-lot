using System.Linq;
using CoveredLot.Client.Chrome;
using CoveredLot.Client.Drawing;
using CoveredLot.Core.Pictures;
using PuzzleCore;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>
    /// The player's days of a league period (docs/design-q198/pick/league.css, ".week" and ".cal"): a week's seven in a row,
    /// each hole between its day's name and its points, or a month's as a small calendar, each day's points beside its hole.
    /// </summary>
    internal static class LeagueDays
    {
        public static VisualElement Of(Ink ink, LeagueDaysPicture days) =>
            days.Weeks.Count == 1 ? WeekOf(ink, days) : CalendarOf(ink, days);

        private static VisualElement WeekOf(Ink ink, LeagueDaysPicture days)
        {
            VisualElement week = Classed.Element(StyleNames.LeagueWeek, PickingMode.Ignore);
            Label[] names = NamesOf(days);
            for (int index = 0; index < names.Length; index++)
            {
                VisualElement column = Classed.Box(StyleNames.LeagueDay, names[index]);
                AddDay(ink, column, days.Weeks[0][index]);
                week.Add(column);
            }

            return week;
        }

        private static VisualElement CalendarOf(Ink ink, LeagueDaysPicture days)
        {
            VisualElement names = Classed.Box(StyleNames.LeagueCalendarNames, NamesOf(days));
            VisualElement calendar = Classed.Box(StyleNames.LeagueCalendar, names);
            foreach (ReadOnlyArray<Option<LeagueDayPicture>> week in days.Weeks)
            {
                VisualElement row = Classed.Element(StyleNames.LeagueCalendarWeek, PickingMode.Ignore);
                foreach (Option<LeagueDayPicture> day in week)
                {
                    VisualElement place = Classed.Element(StyleNames.LeagueCalendarDay, PickingMode.Ignore);
                    AddDay(ink, place, day);
                    row.Add(place);
                }

                calendar.Add(row);
            }

            return calendar;
        }

        /// <summary>The days' names, all in one size.</summary>
        private static Label[] NamesOf(LeagueDaysPicture days)
        {
            Label[] names = days.Names.Select(PaperText.Caption).ToArray();
            TranslatedLabel.SetAlike(names);

            return names;
        }

        /// <summary>Adds the day's hole and its points to its place, which stays empty before a month's first day and after its last.</summary>
        private static void AddDay(Ink ink, VisualElement place, Option<LeagueDayPicture> day)
        {
            if (day.TryGet(out LeagueDayPicture? shown))
            {
                var hole = new HoleFigure(ink);
                hole.Show(shown.Hole);
                place.Add(hole);
                place.Add(PaperText.Print(StyleNames.LeagueDayPoints, shown.Points.Or(string.Empty)));
            }
        }
    }
}
