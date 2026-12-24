using System;
using CoveredLot.Core.Daily;
using PuzzleCore;
using PuzzleMeta;

namespace CoveredLot.Core
{
    /// <summary>
    /// The Daily Lot's words (Q182), as the design the user picked has them (Q199, docs/design-q198/STATES.md).
    /// </summary>
    public static partial class Copy
    {
        /// <summary>The page's title, the play screen's kicker, the ticket's name and the heading of its slips, in capitals.</summary>
        public const string DailyTitle = "DAILY LOT";

        /// <summary>Before the first try: what the Daily Lot is.</summary>
        public const string DailySameForAll = "One lot a day, the same for everyone.";

        public const string DailyFirstTryCounts = "Your first try counts.";

        public const string DailyLaterTries = "Later tries still earn gold.";

        /// <summary>While the first try is open: the two parts of one line, each kept whole.</summary>
        public const string DailyTryOpenStart = "YOUR FIRST";

        public const string DailyTryOpenEnd = "TRY IS OPEN";

        public const string DailyFinishToday = "Finish it today.";

        /// <summary>The stamp of a day solved.</summary>
        public const string DailySolved = "SOLVED";

        /// <summary>Under the stamp of a day a later try solved.</summary>
        public const string DailyOnALaterTry = "ON A LATER TRY";

        /// <summary>The stamp of a day whose first try did not solve it.</summary>
        public const string DailyNotSolved = "NOT SOLVED";

        /// <summary>Under that stamp: the three parts of one sentence, each kept whole.</summary>
        public const string DailyLaterEarnsStart = "A later try still";

        public const string DailyLaterEarnsDay = "earns the day";

        public const string DailyLaterEarnsGold = "and its gold.";

        /// <summary>The word beside the most bays the win had in use.</summary>
        public const string DailyBays = "BAYS";

        /// <summary>That word when it was one bay.</summary>
        public const string DailyBay = "BAY";

        /// <summary>The word before the lot's par.</summary>
        public const string DailyPar = "PAR";

        /// <summary>The word after the gold a win paid.</summary>
        public const string DailyGold = "GOLD";

        /// <summary>The word beside the share of everyone's first tries that solved the lot.</summary>
        public const string DailySolvedIt = "SOLVED IT";

        /// <summary>The word at the player's own bar of everyone's first tries.</summary>
        public const string DailyYou = "YOU";

        /// <summary>In place of everyone's figures while the server has not counted the player's try.</summary>
        public const string DailyFiguresLater = "How everyone did shows once you are online.";

        /// <summary>In place of everyone's figures when the server refused the player's try.</summary>
        public const string DailyNotCounted = "This try could not be counted.";

        /// <summary>In place of everyone's figures once the player has had their online data deleted (Q115).</summary>
        public const string DailyOnlineDataDeleted = "This day's online data is deleted.";

        /// <summary>The totals' words: the days solved and the running count, each on two lines, and the longest run.</summary>
        public const string DailyDaysSolvedTop = "DAYS";

        /// <summary>The first of them after a single day.</summary>
        public const string DailyDaySolvedTop = "DAY";

        public const string DailyDaysSolvedBottom = "SOLVED";

        public const string DailyInARowTop = "IN A";

        public const string DailyInARowBottom = "ROW";

        public const string DailyBest = "BEST";

        /// <summary>The words of the longest run where it stands without the running count.</summary>
        public const string DailyBestStreak = "BEST STREAK";

        /// <summary>The page's plate before the first try, while it is open, once it has ended, and while the server is asked.</summary>
        public const string DailyPlay = "PLAY";

        public const string DailyContinue = "CONTINUE";

        public const string DailyPlayAgain = "PLAY AGAIN";

        public const string DailyAsking = "ONE MOMENT";

        /// <summary>The plate that sends a picture of a day the first try solved.</summary>
        public const string DailyShare = "SHARE";

        /// <summary>The slip when no answer came: its heading, its two parts of one sentence, its line and its plates.</summary>
        public const string NoConnection = "NO CONNECTION";

        public const string NoConnectionStart = "Today's lot needs";

        public const string NoConnectionEnd = "the internet.";

        public const string LevelsNeedNoConnection = "Levels play without it.";

        public const string TryAgain = "TRY AGAIN";

        /// <summary>The slip on a day without a lot: its two parts of one sentence and its line.</summary>
        public const string NoLotTodayStart = "There is no";

        public const string NoLotTodayEnd = "lot today.";

        public const string LevelsAreOpen = "Levels are open as always.";

        /// <summary>The slip over a try the player leaves: its question, and what becomes of the first try or of a later one.</summary>
        public const string LeaveTheTry = "Leave this try?";

        public const string TryStaysOpen = "Your try stays open.";

        public const string LaterTryIsLost = "A later try is not kept.";

        public const string KeepPlaying = "KEEP PLAYING";

        public const string LeaveTry = "LEAVE";

        public const string GiveUpTheTry = "GIVE UP";

        /// <summary>Under GIVE UP.</summary>
        public const string GivenUpIsNotSolved = "It ends as not solved.";

        /// <summary>The ticket's states: no try yet, the first one open, the lot solved on a later try. The others are the stamp's words.</summary>
        public const string TicketNotPlayed = "NOT PLAYED YET";

        public const string TicketTryOpen = "TRY IS OPEN";

        public const string TicketSolvedLater = "SOLVED LATER";

        /// <summary>The badge of a ticket whose page the player has not been on.</summary>
        public const string NewBadge = "NEW";

        /// <summary>A number of the Daily Lot's page in digits: a day of the month, a count of days, league points.</summary>
        internal static string DailyNumber(int value) => Number(value);

        /// <summary>The words after a count of days solved, on two lines: "DAYS" over "SOLVED", or "DAY" for a single one.</summary>
        internal static ReadOnlyArray<string> DaysSolvedLines(int days) => ReadOnlyArray.Of(days == 1 ? DailyDaySolvedTop : DailyDaysSolvedTop, DailyDaysSolvedBottom);

        /// <summary>The flag after par's bay: "PAR 3".</summary>
        internal static string DailyParFlag(int bays) => DailyPar + " " + Number(bays);

        /// <summary>The gold tag on the covered lot: "10 GOLD A STAR".</summary>
        internal static string GoldTag(Gold aStar) => Number(aStar.Value) + " " + DailyGold + " A STAR";

        /// <summary>The gold a win paid, before its word: "+30".</summary>
        internal static string GoldWon(Gold gold) => "+" + Number(gold.Value);

        /// <summary>A share of everyone, in percent: "64%".</summary>
        internal static string Percent(int percent) => Number(percent) + "%";

        /// <summary>
        /// A count of players over a bar, which is narrow: "391", and from ten thousand on in whole thousands, "12K", then in
        /// whole millions, "3M".
        /// </summary>
        internal static string PlayerCount(int players) =>
            players < 10_000 ? Number(players)
            : players < 1_000_000 ? Number(players / 1_000) + "K"
            : Number(players / 1_000_000) + "M";

        /// <summary>The next reward of the days solved: "At 30 days:".</summary>
        internal static string RewardDays(DailyReward reward) => "At " + Number(reward.DaysSolved) + " days:";

        /// <summary>What it gives, the gold and the ground for the player's lots, kept on one line: "300 gold and a skin."</summary>
        internal static string RewardGiven(DailyReward reward) => GoldFigure(reward.Gold) + " gold and a skin.";

        /// <summary>A reward on the day that earned it: "30 days:".</summary>
        internal static string RewardReached(DailyReward reward) => Number(reward.DaysSolved) + " days:";

        /// <summary>What it has just paid: "+300 gold and a skin."</summary>
        internal static string RewardPaid(DailyReward reward) => "+" + RewardGiven(reward);

        /// <summary>The day's weekday over its number: "THURSDAY".</summary>
        internal static string NameOf(Weekday weekday) => weekday switch
        {
            Weekday.Monday => "MONDAY",
            Weekday.Tuesday => "TUESDAY",
            Weekday.Wednesday => "WEDNESDAY",
            Weekday.Thursday => "THURSDAY",
            Weekday.Friday => "FRIDAY",
            Weekday.Saturday => "SATURDAY",
            Weekday.Sunday => "SUNDAY",
            _ => throw new ArgumentOutOfRangeException(nameof(weekday), weekday, "Copy has no name for this weekday."),
        };

        /// <summary>The weekday in the row of seven days and on the play screen's plate: "THU".</summary>
        internal static string ShortNameOf(Weekday weekday) => NameOf(weekday).Substring(0, 3);

        /// <summary>The day's month under its number: "DECEMBER".</summary>
        internal static string NameOf(Month month) => Caps(MonthInASentence(month));

        /// <summary>A month's name as a sentence has it: "December".</summary>
        internal static string MonthInASentence(Month month) => month switch
        {
            Month.January => "January",
            Month.February => "February",
            Month.March => "March",
            Month.April => "April",
            Month.May => "May",
            Month.June => "June",
            Month.July => "July",
            Month.August => "August",
            Month.September => "September",
            Month.October => "October",
            Month.November => "November",
            Month.December => "December",
            _ => throw new ArgumentOutOfRangeException(nameof(month), month, "Copy has no name for this month."),
        };

        /// <summary>The day on the play screen's plate: "THU 17".</summary>
        internal static string PlateDay(CalendarDate date) => ShortNameOf(date.Weekday) + " " + Number(date.DayOfMonth);
    }
}
