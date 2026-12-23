using System;
using CoveredLot.Core.Leagues;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Online;
using CoveredLot.Core.Session;
using PuzzleCore;

namespace CoveredLot.Core.Pictures
{
    /// <summary>One of the three ways a day's points come: "AT PAR" "3".</summary>
    public sealed class PointsRule
    {
        private PointsRule(string win, StarRating stars)
        {
            Win = win;
            Points = Copy.PointsFor(stars);
        }

        public string Win { get; }

        public string Points { get; }

        /// <summary>The three, from the most points down.</summary>
        internal static ReadOnlyArray<PointsRule> All { get; } = ReadOnlyArray.Of(
            new PointsRule(Copy.LeagueAtPar, StarRating.Three),
            new PointsRule(Copy.LeagueOneOver, StarRating.Two),
            new PointsRule(Copy.LeagueOtherWins, StarRating.One));
    }

    /// <summary>
    /// What the league's page shows of a period before the player's first counted Daily Lot of it: what it waits for, in
    /// place of a table, and the plate that leads there.
    /// </summary>
    public sealed class LeagueStartPicture
    {
        private readonly string _your;

        internal LeagueStartPicture(LeagueKind kind)
        {
            _your = kind == LeagueKind.Monthly ? Copy.LeagueYourMonth : Copy.LeagueYourWeek;
            Group = Copy.GroupJoined(kind);
        }

        /// <summary>"You join a group of about 30 players."</summary>
        public string Group { get; }

        /// <summary>The page's plate: "DAILY LOT".</summary>
        public string Plate { get; } = Copy.DailyTitle;

        /// <summary>"YOUR WEEK STARTS WITH TODAY'S LOT" in the lines the design breaks it into on the window's ticket: two on the wide papers, else three.</summary>
        public ReadOnlyArray<string> LinesOn(TicketForm form) => form switch
        {
            TicketForm.Phone or TicketForm.Split or TicketForm.Square =>
                ReadOnlyArray.Of(_your, Copy.LeagueStarts + " " + Copy.LeagueWith, Copy.LeagueTodaysLot),
            TicketForm.Tall => ReadOnlyArray.Of(_your + " " + Copy.LeagueStarts, Copy.LeagueWith + " " + Copy.LeagueTodaysLot),
            TicketForm.Wide => ReadOnlyArray.Of(_your + " " + Copy.LeagueStarts + " " + Copy.LeagueWith, Copy.LeagueTodaysLot),
            _ => throw new ArgumentOutOfRangeException(nameof(form), form, "There are no lines for this ticket."),
        };
    }

    /// <summary>What the league's page has in its table's place. Closed set.</summary>
    public abstract class LeagueBodyPicture
    {
        private LeagueBodyPicture()
        {
        }

        public sealed class Table : LeagueBodyPicture
        {
            internal Table(LeagueTablePicture table) => Group = table;

            public LeagueTablePicture Group { get; }
        }

        public sealed class Start : LeagueBodyPicture
        {
            internal Start(LeagueStartPicture start) => Waiting = start;

            public LeagueStartPicture Waiting { get; }
        }

        /// <summary>The server is being asked for the table.</summary>
        public sealed class Asking : LeagueBodyPicture
        {
            internal Asking()
            {
            }

            /// <summary>What the page says once the answer takes a while: "ONE MOMENT".</summary>
            public string OneMoment { get; } = Copy.DailyAsking;
        }

        /// <summary>There is no table to show, which the slip over the page says.</summary>
        public sealed class Empty : LeagueBodyPicture
        {
            internal Empty()
            {
            }
        }
    }

    /// <summary>
    /// What the league's page shows (Q184 to Q190), as the design the user picked draws it (Q199,
    /// docs/design-q198/pick/league.html): the present week or month with its days, how points come and the tags it can win,
    /// the player's group in a table or what the page has in its place, and over them the slip when no table came, or the
    /// choice of the player's sign. It holds every string the page shows.
    /// </summary>
    public sealed class LeaguePicture
    {
        private LeaguePicture(AppScreen.League screen)
        {
            LeaguePage page = screen.Page;
            Kind = page.Span.Kind;
            Period = Copy.NameOf(page.Span);
            Day = Copy.DayOf(page.Span.NumberOf(page.Today), page.Span.Days);
            Days = LeagueDaysPicture.Of(page.Days);
            BestDays = Copy.BestDays(Kind);
            Tags = PlaceTagPicture.AllOf(Kind);
            TagsShow = Kind == LeagueKind.Monthly ? Copy.LeagueTagNextMonth : Copy.LeagueTagNextWeek;
            Body = page.Standing switch
            {
                LeagueStanding.Ranked ranked => new LeagueBodyPicture.Table(new LeagueTablePicture(ranked.Table, Kind)),
                LeagueStanding.NotStarted => new LeagueBodyPicture.Start(new LeagueStartPicture(Kind)),
                LeagueStanding.Asked => new LeagueBodyPicture.Asking(),
                LeagueStanding.NoAnswer => new LeagueBodyPicture.Empty(),
                _ => throw new ArgumentOutOfRangeException(nameof(screen), "The league's page has no picture for this standing."),
            };
            Slip = page.Standing is LeagueStanding.NoAnswer ? Option.Some(SlipPicture.NoTable) : Option.None<SlipPicture>();
            Signs = screen.Choice.TryGet(out SignChoice? choice) ? Option.Some(new SignsPicture(choice, Kind)) : Option.None<SignsPicture>();
        }

        /// <summary>The page's title, beside its way back.</summary>
        public string Title { get; } = Copy.LeagueTitle;

        /// <summary>Which of the two tabs the page is on.</summary>
        public LeagueKind Kind { get; }

        /// <summary>"WEEK"</summary>
        public string WeekTab { get; } = Copy.LeagueWeekTab;

        /// <summary>"MONTH"</summary>
        public string MonthTab { get; } = Copy.LeagueMonthTab;

        /// <summary>"WEEK OF 14 DECEMBER", or "DECEMBER".</summary>
        public string Period { get; }

        /// <summary>"DAY 4 OF 7"</summary>
        public string Day { get; }

        public LeagueDaysPicture Days { get; }

        /// <summary>"Your best 5 days count."</summary>
        public string BestDays { get; }

        /// <summary>How a day's points come.</summary>
        public ReadOnlyArray<PointsRule> Points { get; } = PointsRule.All;

        /// <summary>The tags the period can win, the 1st place's first.</summary>
        public ReadOnlyArray<PlaceTagPicture> Tags { get; }

        /// <summary>"Your tag shows beside your name next week."</summary>
        public string TagsShow { get; }

        public LeagueBodyPicture Body { get; }

        /// <summary>The slip over the page; None when a table came, or is still to come.</summary>
        public Option<SlipPicture> Slip { get; }

        /// <summary>The choice of the player's sign over the page; None while they are not choosing.</summary>
        public Option<SignsPicture> Signs { get; }

        public static LeaguePicture Of(AppScreen.League screen) => new(screen);
    }
}
