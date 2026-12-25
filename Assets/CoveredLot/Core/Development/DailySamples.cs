using System;
using System.Collections.Generic;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Daily;
using CoveredLot.Core.Online;
using CoveredLot.Core.Session;
using CoveredLot.Core.Testing;
using PuzzleCore;
using PuzzleCore.Jam;
using PuzzleCore.Records;
using SharedClient;

namespace CoveredLot.Core.Development
{
    /// <summary>
    /// The Daily Lot of the player the picked design is drawn for (docs/design-q198/kit/data.js, Q199), for the captures run
    /// and the screens' tests: Thursday 17 December 2026, Level 34 next, 23 days solved, the last six of them in a row, and
    /// everyone's first tries of the day. The day's lot is a level the game ships, with the design's par and bays. The desk
    /// of a sample keeps its book in memory and asks a server that gives the lot and answers no record.
    /// </summary>
    public static class DailySamples
    {
        private const string Today = "2026-12-17";
        private const string FirstDayPlayed = "2026-11-20";

        /// <summary>The marks from the first day played to yesterday: runs of 6, 11 and 6 days solved, two days missed between them.</summary>
        private const string MarksToYesterday = "555555" + "00" + "55555555555" + "00" + "324545";

        /// <summary>The days solved in a row behind the longest totals the page has room for, and the longest line of a reward to come.</summary>
        private const int DaysOfAYearButOne = 364;

        /// <summary>The most players a bar of the chart counts in full, in four figures; more are whole thousands.</summary>
        private const int LongestCount = 9_999;

        private const int Par = 3;
        private const int Bays = 6;
        private const int LastLevelWon = 33;

        /// <summary>When the samples are seen: noon on their day, UTC.</summary>
        public static UtcInstant Noon { get; } = new(1_797_508_800);

        /// <summary>The save of the design's player, the owner on form A.</summary>
        public static TestSave Save { get; } = SaveUpTo(LastLevelWon);

        /// <summary>The desk of the design's player with the day standing so.</summary>
        /// <param name="texts">Where the shipped levels' texts are read from, one of which is the day's lot.</param>
        public static DailyDesk DeskOf(DailySample sample, ILevelTexts texts) => DeskOf(sample, EveryonesFirstTries(), texts);

        /// <summary>
        /// The same on a day whose lot was easy: as many first tries solved it at par as with one bay more, and those are the
        /// chart's two fullest bars, side by side, with the longest counts there are.
        /// </summary>
        public static DailyDesk DeskOnAnEasyDay(DailySample sample, ILevelTexts texts) => DeskOf(sample, FirstTriesOfAnEasyDay(), texts);

        /// <summary>The desk of a player who has solved the lot of every day of a year but today's, still to be played.</summary>
        public static DailyDesk DeskAfterAYear(ILevelTexts texts) => DeskAfterSolving(DaysOfAYearButOne, texts);

        /// <summary>The desk of a player who has solved the lot of so many days in a row up to yesterday, today's still to be played.</summary>
        internal static DailyDesk DeskAfterSolving(int days, ILevelTexts texts) => DeskAfter(new string('5', days), texts);

        /// <summary>The desk of a player who has just solved today's lot, for so many days solved in a row.</summary>
        internal static DailyDesk DeskOnSolving(int days, ILevelTexts texts) =>
            DeskOver(DaysOf(new UtcDay(DayOf(Today).Number - days + 1), new string('5', days)), Noon, texts);

        /// <summary>
        /// The desk of a player with these days behind them at this time, for the league's samples: today's lot is solved at par
        /// when the days say so, and still to be played otherwise.
        /// </summary>
        internal static DailyDesk DeskOver(DailyDays days, UtcInstant now, ILevelTexts texts)
        {
            DailyBook book = days.Of(now.Day) == DailyMark.SolvedForThreePoints
                ? Book(days, FirstTry(BoardFrom(texts), DailyEnd.Won, Par, EveryonesFirstTries()), Option.None<DailyResult>())
                : Book(days, Option.None<DailyTry>(), Option.None<DailyResult>());
            return new DailyDesk(new Books(book), new Server(Option.None<DailyAnswer>()), () => now, StoppedClock.Instance);
        }

        /// <summary>The save of the design's player had they won no level past this one.</summary>
        internal static TestSave SaveUpTo(int lastWon)
        {
            TestSave save = TestSave.Start(new TestPlayer.Owner(TestForm.A));
            for (int level = 1; level <= lastWon; level++)
            {
                save = save.WithLevelWon(new LevelNumber(level), level % 4 == 0 ? StarRating.Two : StarRating.Three);
            }

            return save;
        }

        /// <summary>The first covered level of form A with the design's par and bays, as the server serves a day's lot.</summary>
        internal static ServedBoard BoardFrom(ILevelTexts texts)
        {
            if (LevelCatalogue.Load(texts, TestForm.A) is CatalogueResult.Ready ready)
            {
                foreach (CatalogueEntry entry in ready.Entries)
                {
                    if (IsLikeTheDesigns(entry)
                        && entry.Reference.TryGet(out LevelRef? level)
                        && texts.Read(new LevelTextName.Level(level.Pack, level.Level)).TryGet(out string? text))
                    {
                        return new ServedBoard(Today, text, entry.PeakPar);
                    }
                }
            }

            throw new InvalidOperationException("The game ships no level for the samples' lot.");
        }

        private static DailyDesk DeskOf(DailySample sample, DailyTally firstTries, ILevelTexts texts)
        {
            ServedBoard board = BoardFrom(texts);
            Option<DailyAnswer> answer = sample == DailySample.Offline ? Option.None<DailyAnswer>() : Option.Some<DailyAnswer>(new DailyAnswer.Open(board));
            return new DailyDesk(new Books(BookOf(sample, board, firstTries)), new Server(answer), () => Noon, StoppedClock.Instance);
        }

        private static bool IsLikeTheDesigns(CatalogueEntry entry)
        {
            if (entry.PeakPar.Bays.Value != Par || entry.Level.Bays.Value != Bays)
            {
                return false;
            }

            foreach (Vehicle vehicle in entry.Level.Vehicles)
            {
                if (vehicle.StartsCovered)
                {
                    return true;
                }
            }

            return false;
        }

        private static DailyBook BookOf(DailySample sample, ServedBoard board, DailyTally firstTries) => sample switch
        {
            DailySample.FirstDay => DailyBook.Empty,
            DailySample.NotPlayed or DailySample.Offline => Book(DaysToYesterday(), Option.None<DailyTry>(), Option.None<DailyResult>()),
            DailySample.TryOpen => Book(
                DaysToYesterday(), Option.Some<DailyTry>(new DailyTry.Open(LotOf(board), new GameSession(LotOf(board).Entry).Kept)), Option.None<DailyResult>()),
            DailySample.Solved => Book(DaysWithToday(DailyMark.SolvedForThreePoints), FirstTry(board, DailyEnd.Won, Par, firstTries), Option.None<DailyResult>()),
            DailySample.SolvedOverPar => Book(DaysWithToday(DailyMark.SolvedForTwoPoints), FirstTry(board, DailyEnd.Won, Par + 1, firstTries), Option.None<DailyResult>()),
            DailySample.NotSolved => Book(DaysWithToday(DailyMark.NotSolved), FirstTry(board, DailyEnd.Failed, Bays, firstTries), Option.None<DailyResult>()),
            DailySample.SolvedLater => Book(
                DaysWithToday(DailyMark.SolvedLater), FirstTry(board, DailyEnd.Failed, Bays, firstTries), Option.Some(ResultOn(board, DailyEnd.Won, Par + 1))),
            _ => throw new ArgumentOutOfRangeException(nameof(sample), sample, "Not a sample of the Daily Lot."),
        };

        /// <summary>The player's first try at today's lot, as the server counted it among everyone's.</summary>
        private static Option<DailyTry> FirstTry(ServedBoard board, DailyEnd end, int peak, DailyTally everyones) =>
            Option.Some<DailyTry>(new DailyTry.Counted(LotOf(board), ResultOn(board, end, peak), everyones));

        private static DailyResult ResultOn(ServedBoard board, DailyEnd end, int peak) => new(end, new Peak(new CapacityCount(peak)), board.Par);

        private static DailyBook Book(DailyDays days, Option<DailyTry> newest, Option<DailyResult> bestLater) =>
            new(pageSeen: true, StreakSwitch.On, days, newest, bestLater, Option.None<DailyTry.Ended>());

        private static DailyTally EveryonesFirstTries() => new(opened: 1310, won: 812, failed: 394, conceded: 71, new SortedDictionary<CapacityCount, int>
        {
            [new CapacityCount(3)] = 214,
            [new CapacityCount(4)] = 391,
            [new CapacityCount(5)] = 158,
            [new CapacityCount(6)] = 49,
        });

        private static DailyTally FirstTriesOfAnEasyDay() => new(opened: (2 * LongestCount) + 1, won: 2 * LongestCount, failed: 1, conceded: 0, new SortedDictionary<CapacityCount, int>
        {
            [new CapacityCount(Par)] = LongestCount,
            [new CapacityCount(Par + 1)] = LongestCount,
        });

        /// <summary>The desk of the design's player with these marks for the days before today's lot, still to be played, for the stats' samples.</summary>
        internal static DailyDesk DeskAfter(string marks, ILevelTexts texts) => DeskOver(DaysOf(new UtcDay(DayOf(Today).Number - marks.Length), marks), Noon, texts);

        private static DailyDays DaysToYesterday() => DaysOf(DayOf(FirstDayPlayed), MarksToYesterday);

        private static DailyDays DaysOf(UtcDay first, string marks) => DailyDays.Kept(first, marks).TryGet(out DailyDays? days)
            ? days
            : throw new InvalidOperationException("The samples' marks are none.");

        private static DailyDays DaysWithToday(DailyMark today) => DaysToYesterday().With(DayOf(Today), today);

        private static UtcDay DayOf(string key) => DailyLevel.DayOf(key).TryGet(out UtcDay day)
            ? day
            : throw new InvalidOperationException("The samples' day has no such key.");

        private static DailyLot LotOf(ServedBoard board) => DailyLot.Of(board).TryGet(out DailyLot? lot)
            ? lot
            : throw new InvalidOperationException("The samples' lot does not load.");

        /// <summary>A book kept in memory, gone with the sample.</summary>
        private sealed class Books : IDailyBooks
        {
            private DailyBook _book;

            public Books(DailyBook book) => _book = book;

            public Option<DailyBook> Read() => Option.Some(_book);

            public void Write(DailyBook book) => _book = book;
        }

        /// <summary>A server that gives the same answer for the day's lot at once, and none for a record.</summary>
        private sealed class Server : IDailyServer
        {
            private readonly Option<DailyAnswer> _lot;

            public Server(Option<DailyAnswer> lot) => _lot = lot;

            public void GetDaily(Action<Option<DailyAnswer>> answered) => answered(_lot);

            public void LookAtDaily(Action<Option<DailyAnswer>> answered) => answered(_lot);

            public void SubmitDaily(ActionRecord<Exit> record, Action<Option<DailyRecordAnswer>> answered) => answered(Option.None<DailyRecordAnswer>());
        }
    }
}
