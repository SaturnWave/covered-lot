using CoveredLot.Core.Daily;
using CoveredLot.Core.Session;

namespace CoveredLot.Core.Pictures
{
    /// <summary>
    /// What the picture says that SHARE sends of a day the first try solved (docs/design-q198/pick/share.html): the day, the
    /// stamp with the win's stars, and the bays it used beside par. It is the one thing people outside the game see, so it
    /// tells nothing of the board and nothing of who played it (docs/grilling/p14/design.md).
    /// </summary>
    public sealed class SharedDayPicture
    {
        internal SharedDayPicture(CalendarDate date, DailyWinPicture firstTry)
        {
            DayOfMonth = Copy.DailyNumber(date.DayOfMonth);
            Month = Copy.NameOf(date.Month);
            Stamp = firstTry.Stamp;
            Stars = firstTry.Stars;
            Bays = firstTry.Bays;
            BaysWord = firstTry.BaysWord;
            ParWord = firstTry.ParWord;
            Par = firstTry.Par;
        }

        /// <summary>"DAILY LOT", over the day.</summary>
        public string Name { get; } = Copy.DailyTitle;

        /// <summary>"17", the picture's largest figure.</summary>
        public string DayOfMonth { get; }

        /// <summary>"DECEMBER", under it.</summary>
        public string Month { get; }

        public string Stamp { get; }

        public StarRating Stars { get; }

        /// <summary>The most bays in use at once: "3", before <see cref="BaysWord"/>.</summary>
        public string Bays { get; }

        public string BaysWord { get; }

        /// <summary>"PAR", before <see cref="Par"/>.</summary>
        public string ParWord { get; }

        public string Par { get; }
    }
}
