using System;
using CoveredLot.Core.Daily;
using CoveredLot.Core.Languages;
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
        public static string DailyTitle => Say("DAILY LOT");

        /// <summary>Before the first try: what the Daily Lot is.</summary>
        public static string DailySameForAll => Say("One lot a day, the same for everyone.");

        public static string DailyFirstTryCounts => Say("Your first try counts.");

        public static string DailyLaterTries => Say("Later tries still earn gold.");

        /// <summary>While the first try is open: the two parts of one line, each kept whole.</summary>
        internal static ReadOnlyArray<string> DailyTryOpenLines => SayLines("YOUR FIRST\nTRY IS OPEN");

        public static string DailyFinishToday => Say("Finish it today.");

        /// <summary>The stamp of a day solved.</summary>
        public static string DailySolved => Say("SOLVED");

        /// <summary>Under the stamp of a day a later try solved.</summary>
        public static string DailyOnALaterTry => Say("ON A LATER TRY");

        /// <summary>The stamp of a day whose first try did not solve it.</summary>
        public static string DailyNotSolved => Say("NOT SOLVED");

        /// <summary>Under that stamp: one sentence, in the three lines of a square window's ticket and in the two of a wide one's.</summary>
        internal static ReadOnlyArray<string> DailyLaterEarnsInThree => SayLines("A later try still\nearns the day\nand its gold.");

        internal static ReadOnlyArray<string> DailyLaterEarnsInTwo => SayLines("A later try still\nearns the day and its gold.");

        /// <summary>The word before the lot's par.</summary>
        public static string DailyPar => Say("PAR");

        /// <summary>The word after the gold a win paid.</summary>
        public static string DailyGold => Say("GOLD");

        /// <summary>The word beside the share of everyone's first tries that solved the lot.</summary>
        public static string DailySolvedIt => Say("SOLVED IT");

        /// <summary>The word at the player's own bar of everyone's first tries.</summary>
        public static string DailyYou => Say("YOU");

        /// <summary>In place of everyone's figures while the server has not counted the player's try.</summary>
        public static string DailyFiguresLater => Say("How everyone did shows once you are online.");

        /// <summary>In place of everyone's figures when the server refused the player's try.</summary>
        public static string DailyNotCounted => Say("This try could not be counted.");

        /// <summary>In place of everyone's figures once the player has had their online data deleted (Q115).</summary>
        public static string DailyOnlineDataDeleted => Say("This day's online data is deleted.");

        /// <summary>The totals' words: the running count, on two lines after its number, and the longest run, before its own.</summary>
        internal static ReadOnlyArray<string> DailyInARowLines => SayLines("IN A\nROW");

        public static string DailyBest => Say("BEST");

        /// <summary>The words of the longest run where it stands without the running count.</summary>
        public static string DailyBestStreak => Say("BEST STREAK");

        /// <summary>The page's plate before the first try, while it is open, once it has ended, and while the server is asked.</summary>
        public static string DailyPlay => Say("PLAY");

        public static string DailyContinue => Say("CONTINUE");

        public static string DailyPlayAgain => Say("PLAY AGAIN");

        public static string DailyAsking => Say("ONE MOMENT");

        /// <summary>The plate that sends a picture of a day the first try solved.</summary>
        public static string DailyShare => Say("SHARE");

        /// <summary>The slip when no answer came: its heading, its two parts of one sentence, its line and its plates.</summary>
        public static string NoConnection => Say("NO CONNECTION");

        internal static ReadOnlyArray<string> DailyNeedsTheInternet => SayLines("Today's lot needs\nthe internet.");

        public static string LevelsNeedNoConnection => Say("Levels play without it.");

        public static string TryAgain => Say("TRY AGAIN");

        /// <summary>The slip on a day without a lot: its two parts of one sentence and its line.</summary>
        internal static ReadOnlyArray<string> NoLotTodayLines => SayLines("There is no\nlot today.");

        public static string LevelsAreOpen => Say("Levels are open as always.");

        /// <summary>The slip over a try the player leaves: its question, and what becomes of the first try or of a later one.</summary>
        public static string LeaveTheTry => Say("Leave this try?");

        public static string TryStaysOpen => Say("Your try stays open.");

        public static string LaterTryIsLost => Say("A later try is not kept.");

        public static string KeepPlaying => Say("KEEP PLAYING");

        public static string LeaveTry => Say("LEAVE");

        public static string GiveUpTheTry => Say("GIVE UP");

        /// <summary>Under GIVE UP.</summary>
        public static string GivenUpIsNotSolved => Say("It ends as not solved.");

        /// <summary>The ticket's states: no try yet, the first one open, the lot solved on a later try. The others are the stamp's words.</summary>
        public static string TicketNotPlayed => Say("NOT PLAYED YET");

        public static string TicketTryOpen => Say("TRY IS OPEN");

        public static string TicketSolvedLater => Say("SOLVED LATER");

        /// <summary>The badge of a ticket whose page the player has not been on.</summary>
        public static string NewBadge => Say("NEW");

        /// <summary>A number of the Daily Lot's page in digits: a day of the month, a count of days, league points.</summary>
        internal static string DailyNumber(int value) => Number(value);

        /// <summary>The words after a count of days solved, on two lines: "DAYS" over "SOLVED", or "DAY" for a single one.</summary>
        internal static ReadOnlyArray<string> DaysSolvedLines(int days) => LinesOf(DaysSolved.For(days));

        /// <summary>The words alone, after a number of days that stands large before them.</summary>
        private static CountedText DaysSolved => SayCounted("DAY\nSOLVED", "DAYS\nSOLVED");

        /// <summary>The flag after par's bay: "PAR 3".</summary>
        internal static string DailyParFlag(int bays) => Filled(ParWithItsNumber, Number(bays));

        /// <summary>The gold tag on the covered lot: "10 GOLD A STAR".</summary>
        internal static string GoldTag(Gold aStar) => Filled(GoldForAStar, Number(aStar.Value));

        /// <summary>The gold each star of a Daily Lot's win pays.</summary>
        private static string GoldForAStar => Say("{0} GOLD A STAR");

        /// <summary>The gold a win paid, before its word: "+30".</summary>
        internal static string GoldWon(Gold gold) => "+" + Number(gold.Value);

        /// <summary>A share of everyone, in percent: "64%".</summary>
        internal static string Percent(int percent) => Filled(InPercent, Number(percent));

        /// <summary>A number in percent, with the sign where the language has it.</summary>
        private static string InPercent => Say("{0}%");

        /// <summary>
        /// A count of players over a bar, which is narrow: "391", and from ten thousand on in whole thousands, "12K", then in
        /// whole millions, "3M".
        /// </summary>
        internal static string PlayerCount(int players) =>
            players < 10_000 ? Number(players)
            : players < 1_000_000 ? Filled(ThousandsInShort, Number(players / 1_000))
            : Filled(MillionsInShort, Number(players / 1_000_000));

        /// <summary>So many thousands, as short as they can be said.</summary>
        private static string ThousandsInShort => Say("{0}K");

        /// <summary>So many millions, as short as they can be said.</summary>
        private static string MillionsInShort => Say("{0}M");

        /// <summary>The next reward of the days solved: "At 30 days:".</summary>
        internal static string RewardDays(DailyReward reward) => Filled(AtSoManyDays, Number(reward.DaysSolved));

        /// <summary>The number of days solved, 7 or more, that earns the reward named after it.</summary>
        private static string AtSoManyDays => Say("At {0} days:");

        /// <summary>What it gives, the gold and the ground for the player's lots, kept on one line: "300 gold and a skin."</summary>
        internal static string RewardGiven(DailyReward reward) => Filled(GoldAndASkin, GoldFigure(reward.Gold));

        /// <summary>A reward: gold, and a new look for the player's lots.</summary>
        private static string GoldAndASkin => Say("{0} gold and a skin.");

        /// <summary>A reward on the day that earned it: "30 days:".</summary>
        internal static string RewardReached(DailyReward reward) => Filled(SoManyDays, Number(reward.DaysSolved));

        /// <summary>The number of days solved, 7 or more, that has earned the reward named after it.</summary>
        private static string SoManyDays => Say("{0} days:");

        /// <summary>What it has just paid: "+300 gold and a skin."</summary>
        internal static string RewardPaid(DailyReward reward) => "+" + RewardGiven(reward);

        /// <summary>The day's weekday over its number: "THURSDAY".</summary>
        internal static string NameOf(Weekday weekday) => Caps(WeekdayInASentence(weekday));

        /// <summary>A weekday as a sentence has it: "Thursday".</summary>
        private static string WeekdayInASentence(Weekday weekday) => weekday switch
        {
            Weekday.Monday => Monday,
            Weekday.Tuesday => Tuesday,
            Weekday.Wednesday => Wednesday,
            Weekday.Thursday => Thursday,
            Weekday.Friday => Friday,
            Weekday.Saturday => Saturday,
            Weekday.Sunday => Sunday,
            _ => throw new ArgumentOutOfRangeException(nameof(weekday), weekday, "Copy has no name for this weekday."),
        };

        /// <summary>The weekday in the row of seven days and on the play screen's plate: "THU".</summary>
        internal static string ShortNameOf(Weekday weekday) => weekday switch
        {
            Weekday.Monday => MondayInShort,
            Weekday.Tuesday => TuesdayInShort,
            Weekday.Wednesday => WednesdayInShort,
            Weekday.Thursday => ThursdayInShort,
            Weekday.Friday => FridayInShort,
            Weekday.Saturday => SaturdayInShort,
            Weekday.Sunday => SundayInShort,
            _ => throw new ArgumentOutOfRangeException(nameof(weekday), weekday, "Copy has no short name for this weekday."),
        };

        /// <summary>The day's month under its number: "DECEMBER".</summary>
        internal static string NameOf(Month month) => Caps(MonthInASentence(month));

        /// <summary>A month's name as a sentence has it: "December".</summary>
        internal static string MonthInASentence(Month month) => month switch
        {
            Month.January => January,
            Month.February => February,
            Month.March => March,
            Month.April => April,
            Month.May => May,
            Month.June => June,
            Month.July => July,
            Month.August => August,
            Month.September => September,
            Month.October => October,
            Month.November => November,
            Month.December => December,
            _ => throw new ArgumentOutOfRangeException(nameof(month), month, "Copy has no name for this month."),
        };

        /// <summary>The day on the play screen's plate: "THU 17".</summary>
        internal static string PlateDay(CalendarDate date) => Filled(WeekdayAndDay, ShortNameOf(date.Weekday), Number(date.DayOfMonth));

        /// <summary>A weekday's short name and the day of the month.</summary>
        private static string WeekdayAndDay => Say("{0} {1}");

        /// <summary>The weekdays as a sentence has them: "Send it by Thursday, 14:20." The Daily Lot's page prints them in capitals.</summary>
        private static string Monday => Say("Monday");

        private static string Tuesday => Say("Tuesday");

        private static string Wednesday => Say("Wednesday");

        private static string Thursday => Say("Thursday");

        private static string Friday => Say("Friday");

        private static string Saturday => Say("Saturday");

        private static string Sunday => Say("Sunday");

        /// <summary>The weekdays as short as a plate a finger wide has them, in capitals.</summary>
        private static string MondayInShort => Say("MON");

        private static string TuesdayInShort => Say("TUE");

        private static string WednesdayInShort => Say("WED");

        private static string ThursdayInShort => Say("THU");

        private static string FridayInShort => Say("FRI");

        private static string SaturdayInShort => Say("SAT");

        private static string SundayInShort => Say("SUN");

        /// <summary>The months as a sentence has them: "It shows beside your name until February." The pages' heads print them in capitals.</summary>
        private static string January => Say("January");

        private static string February => Say("February");

        private static string March => Say("March");

        private static string April => Say("April");

        private static string May => Say("May");

        private static string June => Say("June");

        private static string July => Say("July");

        private static string August => Say("August");

        private static string September => Say("September");

        private static string October => Say("October");

        private static string November => Say("November");

        private static string December => Say("December");
    }
}
