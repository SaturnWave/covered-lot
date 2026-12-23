using CoveredLot.Core.Daily;
using CoveredLot.Core.Leagues;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Online;
using PuzzleCore;

namespace CoveredLot.Core.Pictures
{
    /// <summary>
    /// What a closed league period came to for the player, shown once: their place, their points, a week's days, and the tag
    /// won, hanging from the ticket as large as the window allows.
    /// </summary>
    public sealed class LeagueClosedPicture
    {
        private LeagueClosedPicture(ClosedPeriod closed)
        {
            LeagueResult result = closed.Result;
            bool isMonth = result.Kind == LeagueKind.Monthly;
            Heading = !closed.IsTheLast ? Copy.NameOf(closed.Span) : isMonth ? Copy.LeagueLastMonth : Copy.LeagueLastWeek;
            Place = new PlacePicture(result.Place, result.Size);
            Points = Copy.LeagueNumber(result.Points.Value);
            PointsWord = Copy.PointsWord(result.Points);
            Days = isMonth ? Option.None<LeagueDaysPicture>() : Option.Some(LeagueDaysPicture.Of(closed.Days));
            Tag = PlaceTagPicture.Of(result.Band, result.Kind);
            TagShows = !closed.IsTheLast ? Option.None<string>()
                : Option.Some(isMonth ? Copy.TagUntil(MonthTheTagEnds(closed.Span)) : Copy.LeagueTagUntilMonday);
            Plate = isMonth ? Copy.LeagueThisMonth : Copy.LeagueThisWeek;
        }

        /// <summary>The page's title, beside its way back.</summary>
        public string Title { get; } = Copy.LeagueTitle;

        /// <summary>"LAST WEEK", or the name of a period before the last one: "WEEK OF 30 NOVEMBER".</summary>
        public string Heading { get; }

        public PlacePicture Place { get; }

        /// <summary>"12"</summary>
        public string Points { get; }

        /// <summary>"POINTS"</summary>
        public string PointsWord { get; }

        /// <summary>A week's seven days; None for a month, whose calendar its own page shows.</summary>
        public Option<LeagueDaysPicture> Days { get; }

        public PlaceTagPicture Tag { get; }

        /// <summary>"It shows beside your name until Monday."; None for a period before the last one, whose tag shows no more.</summary>
        public Option<string> TagShows { get; }

        /// <summary>The plate that leads to the present period: "THIS WEEK".</summary>
        public string Plate { get; }

        public static LeagueClosedPicture Of(AppScreen.LeagueClosed screen) => new(screen.Closed);

        /// <summary>The month after the one the tag stands beside the name in, which is the one after the closed month.</summary>
        private static Month MonthTheTagEnds(LeagueSpan closed)
        {
            LeagueSpan present = LeagueSpan.Of(LeagueKind.Monthly, closed.DayAt(closed.Days));
            return CalendarDate.Of(present.DayAt(present.Days)).Month;
        }
    }
}
