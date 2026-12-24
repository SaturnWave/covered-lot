using System;
using CoveredLot.Core.Daily;
using CoveredLot.Core.Languages;
using CoveredLot.Core.Leagues;
using CoveredLot.Core.Online;
using CoveredLot.Core.Session;
using PuzzleCore;

namespace CoveredLot.Core
{
    /// <summary>The league's words (Q184 to Q190), as the design the user picked has them (Q199, docs/design-q198/STATES.md).</summary>
    public static partial class Copy
    {
        /// <summary>The league's name: its page's title, the plate on the Daily Lot's page, home's ticket and the settings' heading in capitals.</summary>
        public static string LeagueTitle => Say("LEAGUE");

        /// <summary>The page's two tabs.</summary>
        public static string LeagueWeekTab => Say("WEEK");

        public static string LeagueMonthTab => Say("MONTH");

        /// <summary>How a day's points come: a win at par, one bay over it, and any other win.</summary>
        public static string LeagueAtPar => Say("AT PAR");

        public static string LeagueOneOver => Say("ONE OVER");

        public static string LeagueOtherWins => Say("OTHER WINS");

        /// <summary>Under the tags a period can win: when the player's shows.</summary>
        public static string LeagueTagNextWeek => Say("Your tag shows beside your name next week.");

        public static string LeagueTagNextMonth => Say("Your tag shows beside your name next month.");

        /// <summary>How the league works, told once: its heading in two parts, what the rewards are, the two answers, and the line at the foot.</summary>
        internal static ReadOnlyArray<string> LeagueIntroLines => SayLines("THE\nLEAGUE");

        public static string LeagueRewards => Say("The best rewards are tags beside your name.");

        public static string LeagueIn => Say("I AM IN");

        public static string LeagueOut => Say("STAY OUT");

        public static string LeagueInSettings => Say("You can change this in SETTINGS.");

        /// <summary>
        /// Before the player's first counted Daily Lot of a week or of a month: what it waits for, in the lines of a narrow
        /// window's ticket or the open phone's, of a tablet's held upright, and of one's held sideways.
        /// </summary>
        internal static ReadOnlyArray<string> LeagueWeekStartsInThree => SayLines("YOUR WEEK\nSTARTS WITH\nTODAY'S LOT");

        internal static ReadOnlyArray<string> LeagueWeekStartsInTwo => SayLines("YOUR WEEK STARTS\nWITH TODAY'S LOT");

        internal static ReadOnlyArray<string> LeagueWeekStartsWide => SayLines("YOUR WEEK STARTS WITH\nTODAY'S LOT");

        internal static ReadOnlyArray<string> LeagueMonthStartsInThree => SayLines("YOUR MONTH\nSTARTS WITH\nTODAY'S LOT");

        internal static ReadOnlyArray<string> LeagueMonthStartsInTwo => SayLines("YOUR MONTH STARTS\nWITH TODAY'S LOT");

        internal static ReadOnlyArray<string> LeagueMonthStartsWide => SayLines("YOUR MONTH STARTS WITH\nTODAY'S LOT");

        /// <summary>A closed period's result: its heading, how long the tag shows, and the plate that leads on.</summary>
        public static string LeagueLastWeek => Say("LAST WEEK");

        public static string LeagueLastMonth => Say("LAST MONTH");

        public static string LeagueTagUntilMonday => Say("It shows beside your name until Monday.");

        public static string LeagueThisWeek => Say("THIS WEEK");

        public static string LeagueThisMonth => Say("THIS MONTH");

        /// <summary>The slip's sentence when no answer came with the table.</summary>
        internal static ReadOnlyArray<string> LeagueTableNeedsTheInternet => SayLines("Your table needs\nthe internet.");

        /// <summary>The choice of the sign beside the player's name: its heading, who sees it, and the plate for none.</summary>
        public static string YourSign => Say("YOUR SIGN");

        public static string SignIsSeen => Say("Everyone in your group sees it.");

        public static string NoSign => Say("NONE");

        private static string TopTag => Say("TOP");

        /// <summary>A player's name in the league and the duels: "Quiet Marten", a word of each list (<see cref="NameWords"/>).</summary>
        public static string NameOf(LeagueName name) => FirstWordOf(name) + " " + SecondWordOf(name);

        internal static string FirstWordOf(LeagueName name) => NameWords.At(NameWords.First, name.First);

        internal static string SecondWordOf(LeagueName name) => NameWords.At(NameWords.Second, name.Second);

        /// <summary>A number of the league's pages in digits: a place, points.</summary>
        internal static string LeagueNumber(int value) => Number(value);

        /// <summary>The page's head: "WEEK OF 14 DECEMBER", or "DECEMBER".</summary>
        internal static string NameOf(LeagueSpan span)
        {
            CalendarDate first = CalendarDate.Of(span.First);
            return span.Kind == LeagueKind.Monthly
                ? NameOf(first.Month)
                : Filled(WeekOf, Number(first.DayOfMonth), NameOf(first.Month));
        }

        /// <summary>A week by its first day: {0} is the day of the month and {1} the month's name in capitals.</summary>
        private static string WeekOf => Say("WEEK OF {0} {1}");

        /// <summary>The day of the period, at the head's other end: "DAY 4 OF 7".</summary>
        internal static string DayOf(int number, int days) => Filled(DayOfAll, Number(number), Number(days));

        /// <summary>Which day of the week or month it is, and how many it has.</summary>
        private static string DayOfAll => Say("DAY {0} OF {1}");

        /// <summary>How many of the period's days count: "Your best 5 days count."</summary>
        internal static string BestDays(LeagueKind kind) => Filled(BestDaysCount, Number(LeagueRules.DaysCounted(kind)));

        /// <summary>How many days' points are added up, five in a week and more in a month.</summary>
        private static string BestDaysCount => Say("Your best {0} days count.");

        /// <summary>A day's points for a win of these stars: "3".</summary>
        internal static string PointsFor(StarRating stars) => Number((int)stars);

        /// <summary>What a place ends in: "TH" of "14TH", "ST" of "1ST".</summary>
        internal static string OrdinalEnd(LeaguePlace place) => PlaceEnd.For(place.Value);

        /// <summary>What stands small after the number of a place, as "ST" in "1ST".</summary>
        private static OrdinalText PlaceEnd => SayOrdinal("ST", "ND", "RD", "TH");

        /// <summary>The group's size after a place: "OF 30".</summary>
        internal static string OutOf(int size) => Filled(OutOfAll, Number(size));

        /// <summary>How many players there are, after a player's place.</summary>
        private static string OutOfAll => Say("OF {0}");

        /// <summary>The word after so many points.</summary>
        internal static string PointsWord(LeaguePoints points) => PointsAfterACount.For(points.Value);

        /// <summary>The word alone, after a number of points that stands large before it.</summary>
        private static CountedText PointsAfterACount => SayCounted("POINT", "POINTS");

        /// <summary>Points with their word, on the Daily Lot's plate: "11 POINTS".</summary>
        internal static string PointsInFull(LeaguePoints points) => SoManyPoints.For(points.Value, Number(points.Value));

        private static CountedText SoManyPoints => SayCounted("{0} POINT", "{0} POINTS");

        /// <summary>The points a day has added, on the Daily Lot's plate: "+3".</summary>
        internal static string PointsGained(LeaguePoints points) => "+" + Number(points.Value);

        /// <summary>The two parts of a band's tag, "TOP" and "20": the last band's names the size of a group.</summary>
        internal static (string Top, string Number) TopBand(LeagueBand band, LeagueKind kind) => (TopTag, band switch
        {
            LeagueBand.FourthToTenth => Number(10),
            LeagueBand.EleventhToTwentieth => Number(20),
            LeagueBand.TwentyFirstOn => Number(LeagueRules.GroupSize(kind)),
            _ => throw new ArgumentOutOfRangeException(nameof(band), band, "This band's tag says its place."),
        });

        /// <summary>What the league is, told once: "Every week about 30 players play the same seven lots."</summary>
        internal static string LeagueInAWeek() => Filled(LeagueInShort, Number(LeagueRules.GroupSize(LeagueKind.Weekly)));

        private static string LeagueInShort => Say("Every week about {0} players play the same seven lots.");

        /// <summary>Whom the first counted Daily Lot of the period brings the player together with: "You join a group of about 30 players."</summary>
        internal static string GroupJoined(LeagueKind kind) => Filled(YouJoinAGroup, Number(LeagueRules.GroupSize(kind)));

        private static string YouJoinAGroup => Say("You join a group of about {0} players.");

        /// <summary>How long a month's tag shows: "It shows beside your name until February."</summary>
        internal static string TagUntil(Month month) => Filled(TagUntilAMonth, MonthInASentence(month));

        /// <summary>{0} is a month's name.</summary>
        private static string TagUntilAMonth => Say("It shows beside your name until {0}.");
    }
}
