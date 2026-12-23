using System;
using CoveredLot.Core.Daily;
using CoveredLot.Core.Leagues;
using CoveredLot.Core.Online;
using CoveredLot.Core.Session;

namespace CoveredLot.Core
{
    /// <summary>The league's words (Q184 to Q190), as the design the user picked has them (Q199, docs/design-q198/STATES.md).</summary>
    public static partial class Copy
    {
        /// <summary>The league's name: its page's title, the plate on the Daily Lot's page, home's ticket and the settings' heading in capitals.</summary>
        public const string LeagueTitle = "LEAGUE";

        /// <summary>The page's two tabs.</summary>
        public const string LeagueWeekTab = "WEEK";

        public const string LeagueMonthTab = "MONTH";

        /// <summary>The word after a count of league points, and after a single one.</summary>
        public const string LeaguePointsWord = "POINTS";

        public const string LeaguePointWord = "POINT";

        /// <summary>How a day's points come: a win at par, one bay over it, and any other win.</summary>
        public const string LeagueAtPar = "AT PAR";

        public const string LeagueOneOver = "ONE OVER";

        public const string LeagueOtherWins = "OTHER WINS";

        /// <summary>Under the tags a period can win: when the player's shows.</summary>
        public const string LeagueTagNextWeek = "Your tag shows beside your name next week.";

        public const string LeagueTagNextMonth = "Your tag shows beside your name next month.";

        /// <summary>How the league works, told once: its heading in two parts, what the rewards are, the two answers, and the line at the foot.</summary>
        public const string LeagueIntroTop = "THE";

        public const string LeagueIntroBottom = "LEAGUE";

        public const string LeagueRewards = "The best rewards are tags beside your name.";

        public const string LeagueIn = "I AM IN";

        public const string LeagueOut = "STAY OUT";

        public const string LeagueInSettings = "You can change this in SETTINGS.";

        /// <summary>Before the player's first counted Daily Lot of a week or of a month: what it waits for, in the parts that stay whole.</summary>
        public const string LeagueYourWeek = "YOUR WEEK";

        public const string LeagueYourMonth = "YOUR MONTH";

        public const string LeagueStarts = "STARTS";

        public const string LeagueWith = "WITH";

        public const string LeagueTodaysLot = "TODAY'S LOT";

        /// <summary>A closed period's result: its heading, how long the tag shows, and the plate that leads on.</summary>
        public const string LeagueLastWeek = "LAST WEEK";

        public const string LeagueLastMonth = "LAST MONTH";

        public const string LeagueTagUntilMonday = "It shows beside your name until Monday.";

        public const string LeagueThisWeek = "THIS WEEK";

        public const string LeagueThisMonth = "THIS MONTH";

        /// <summary>The first part of the slip's sentence when no answer came with the table; the second is <see cref="NoConnectionEnd"/>.</summary>
        public const string LeagueTableNeeds = "Your table needs";

        /// <summary>The choice of the sign beside the player's name: its heading, who sees it, and the plate for none.</summary>
        public const string YourSign = "YOUR SIGN";

        public const string SignIsSeen = "Everyone in your group sees it.";

        public const string NoSign = "NONE";

        private const string TopTag = "TOP";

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
                : LeagueWeekTab + " OF " + Number(first.DayOfMonth) + " " + NameOf(first.Month);
        }

        /// <summary>The day of the period, at the head's other end: "DAY 4 OF 7".</summary>
        internal static string DayOf(int number, int days) => "DAY " + Number(number) + " OF " + Number(days);

        /// <summary>How many of the period's days count: "Your best 5 days count."</summary>
        internal static string BestDays(LeagueKind kind) => "Your best " + Number(LeagueRules.DaysCounted(kind)) + " days count.";

        /// <summary>A day's points for a win of these stars: "3".</summary>
        internal static string PointsFor(StarRating stars) => Number((int)stars);

        /// <summary>What a place ends in: "TH" of "14TH", "ST" of "1ST".</summary>
        internal static string OrdinalEnd(LeaguePlace place) => (place.Value % 100) is >= 11 and <= 13
            ? "TH"
            : (place.Value % 10) switch
            {
                1 => "ST",
                2 => "ND",
                3 => "RD",
                _ => "TH",
            };

        /// <summary>The group's size after a place: "OF 30".</summary>
        internal static string OutOf(int size) => "OF " + Number(size);

        /// <summary>The word after so many points.</summary>
        internal static string PointsWord(LeaguePoints points) => points.Value == 1 ? LeaguePointWord : LeaguePointsWord;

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
        internal static string LeagueInAWeek() => "Every week about " + Number(LeagueRules.GroupSize(LeagueKind.Weekly)) + " players play the same seven lots.";

        /// <summary>Whom the first counted Daily Lot of the period brings the player together with: "You join a group of about 30 players."</summary>
        internal static string GroupJoined(LeagueKind kind) => "You join a group of about " + Number(LeagueRules.GroupSize(kind)) + " players.";

        /// <summary>How long a month's tag shows: "It shows beside your name until February."</summary>
        internal static string TagUntil(Month month) => "It shows beside your name until " + MonthInASentence(month) + ".";
    }
}
