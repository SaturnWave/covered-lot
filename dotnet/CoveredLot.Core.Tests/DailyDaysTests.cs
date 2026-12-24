using System;
using System.Linq;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Daily;
using CoveredLot.Core.Online;
using CoveredLot.Core.Session;
using PuzzleCore;
using PuzzleMeta;
using SharedClient;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The player's days with the Daily Lot (Q103). A day counts as solved on any try, and its mark holds its first try's
    /// league points. The running count goes on over one missed day in any seven, which it does not count, and starts again
    /// after a second one; today is not missed while it lasts; the days solved and the best run never go down. A later try
    /// never lowers a day. The row starts at the player's first day until seven days are full, then it is the last seven.
    /// The totals pay gold at 7, 30, 100 and 365 days, once each. In the tests' rows a digit is a day's mark: 0 not played,
    /// 1 not solved, 2 solved on a later try, 3 to 5 solved on the first for 1 to 3 points.
    /// </summary>
    public sealed class DailyDaysTests
    {
        /// <summary>The first day of the tests' rows: a Monday.</summary>
        private static readonly UtcDay First = DailyLevel.DayOf("2026-12-14").TryGet(out UtcDay day) ? day : throw new Xunit.Sdk.XunitException("no day");

        [Theory]
        [InlineData(DailyEnd.Won, 3, 3, DailyMark.SolvedForThreePoints, 3)]
        [InlineData(DailyEnd.Won, 4, 3, DailyMark.SolvedForTwoPoints, 2)]
        [InlineData(DailyEnd.Won, 5, 3, DailyMark.SolvedForOnePoint, 1)]
        [InlineData(DailyEnd.Won, 6, 3, DailyMark.SolvedForOnePoint, 1)]
        [InlineData(DailyEnd.Failed, 6, 3, DailyMark.NotSolved, 0)]
        [InlineData(DailyEnd.Conceded, 1, 3, DailyMark.NotSolved, 0)]
        public void A_first_try_marks_its_day_by_the_league_points_it_earned(DailyEnd end, int peak, int par, DailyMark mark, int points)
        {
            DailyMark marked = DailyMarks.Of(new DailyResult(end, new Peak(new CapacityCount(peak)), new PeakPar(new CapacityCount(par))));

            Assert.Equal(mark, marked);
            Assert.Equal(Option.Some(new LeaguePoints(points)), DailyMarks.PointsOf(marked));
            Assert.Equal(end == DailyEnd.Won, DailyMarks.IsSolved(marked));
        }

        [Fact]
        public void A_day_not_played_has_no_points_and_one_solved_later_has_none_to_the_good()
        {
            Assert.Equal(Option.None<LeaguePoints>(), DailyMarks.PointsOf(DailyMark.NotPlayed));
            Assert.Equal(Option.Some(new LeaguePoints(0)), DailyMarks.PointsOf(DailyMark.SolvedLater));
            Assert.False(DailyMarks.IsSolved(DailyMark.NotPlayed));
            Assert.True(DailyMarks.IsSolved(DailyMark.SolvedLater));
        }

        [Theory]
        [InlineData("5", 1, 1, 1)]
        [InlineData("555", 3, 3, 3)]
        [InlineData("1", 0, 0, 0)]
        [InlineData("2", 1, 1, 1)]
        // Today, the last of the row, is not missed yet, played or not.
        [InlineData("550", 2, 2, 2)]
        [InlineData("551", 2, 2, 2)]
        // One missed day is forgiven and not counted.
        [InlineData("5505", 3, 3, 3)]
        [InlineData("5515", 3, 3, 3)]
        // Two in a row are not.
        [InlineData("55005", 3, 1, 2)]
        [InlineData("5500", 2, 2, 2)]
        [InlineData("55000", 2, 0, 2)]
        // Nor is a second within seven days of the first; one seven days after it is.
        [InlineData("5055505", 5, 1, 4)]
        [InlineData("50555505", 6, 1, 5)]
        [InlineData("505555505", 7, 1, 6)]
        [InlineData("5055555505", 8, 8, 8)]
        // The best run stays when the running count starts again.
        [InlineData("55555005", 6, 1, 5)]
        public void The_running_count_forgives_one_missed_day_in_any_seven(string row, int solved, int running, int best)
        {
            DailyDays days = DaysOf(row);

            DailyCounts counts = days.CountsOn(new UtcDay(First.Number + row.Length - 1));

            Assert.Equal((solved, running, best), (counts.Solved, counts.Running, counts.Best));
        }

        [Theory]
        [InlineData("0", 0)]
        [InlineData("1", 0)]
        [InlineData("2", 0)]
        [InlineData("345", 3)]
        [InlineData("5230120154", 4)]
        public void The_days_solved_on_the_first_try_are_counted_among_them(string row, int onTheFirstTry)
        {
            // A row of the kept text begins and ends with a day played, so one more such day stands on either side.
            DailyCounts counts = DaysOf("5" + row + "5").CountsOn(new UtcDay(First.Number + row.Length + 1));

            Assert.Equal(onTheFirstTry + 2, counts.OnTheFirstTry);
            Assert.True(counts.OnTheFirstTry <= counts.Solved);
        }

        [Fact]
        public void The_days_solved_and_the_best_run_never_go_down_as_the_days_pass()
        {
            const string row = "555055010055505555010000000002";
            DailyDays days = DaysOf(row);

            DailyCounts[] counts = Enumerable.Range(0, row.Length + 10).Select(index => days.CountsOn(new UtcDay(First.Number + index))).ToArray();

            Assert.All(counts.Zip(counts.Skip(1)), pair =>
            {
                Assert.True(pair.Second.Solved >= pair.First.Solved);
                Assert.True(pair.Second.Best >= pair.First.Best);
            });
        }

        [Fact]
        public void No_day_played_counts_nothing_and_its_row_starts_today()
        {
            DailyCounts counts = DailyDays.None.CountsOn(First);

            Assert.True(DailyDays.None.IsEmpty);
            Assert.Equal((0, 0, 0, 0), (counts.Solved, counts.OnTheFirstTry, counts.Running, counts.Best));
            Assert.Equal(First, DailyDays.None.RowStartOn(First));
            Assert.Equal(Option.None<UtcDay>(), DailyDays.None.First);
            Assert.Equal(Option.None<UtcDay>(), DailyDays.None.Last);
        }

        [Fact]
        public void A_later_try_raises_a_day_and_never_lowers_one()
        {
            DailyDays failed = DailyDays.None.With(First, DailyMark.NotSolved);

            Assert.Equal(DailyMark.SolvedLater, failed.With(First, DailyMark.SolvedLater).Of(First));
            Assert.Equal(DailyMark.SolvedForOnePoint, failed.With(First, DailyMark.SolvedForOnePoint).With(First, DailyMark.SolvedLater).Of(First));
            Assert.Equal(DailyMark.NotSolved, failed.With(First, DailyMark.NotPlayed).Of(First));
        }

        [Fact]
        public void A_day_before_the_first_one_played_is_taken_in_and_the_days_between_are_not_played()
        {
            DailyDays days = DailyDays.None.With(Later(3), DailyMark.SolvedForThreePoints).With(First, DailyMark.NotSolved);

            Assert.Equal("1005", days.Digits);
            Assert.Equal(Option.Some(First), days.First);
            Assert.Equal(Option.Some(Later(3)), days.Last);
            Assert.Equal(DailyMark.NotPlayed, days.Of(Later(4)));
        }

        [Theory]
        [InlineData(0, 0)]
        [InlineData(1, 0)]
        [InlineData(6, 0)]
        [InlineData(7, 1)]
        [InlineData(30, 24)]
        public void The_row_starts_at_the_first_day_until_seven_are_full_then_ends_today(int today, int start)
        {
            DailyDays days = DaysOf("5");

            Assert.Equal(Later(start), days.RowStartOn(Later(today)));
        }

        [Fact]
        public void The_days_kept_read_back_and_a_text_that_is_not_theirs_does_not()
        {
            DailyDays days = DaysOf("500213");

            Assert.Equal(Option.Some(days), DailyDays.Kept(First, days.Digits));
            Assert.All(new[] { "", "0", "05", "50", "56", "5x", "5 5" }, digits => Assert.Equal(Option.None<DailyDays>(), DailyDays.Kept(First, digits)));
        }

        [Fact]
        public void The_totals_pay_at_7_30_100_and_365_days_and_name_the_next()
        {
            Assert.Equal(
                new[] { (7, 100), (30, 300), (100, 1000), (365, 3650) },
                DailyReward.All.Select(reward => (reward.DaysSolved, reward.Gold.Value)));
            Assert.Equal(
                new[] { 7, 30, 100, 365 },
                Enumerable.Range(0, 400).Where(solved => DailyReward.At(solved).HasValue));
            Assert.Equal(
                new[] { (0, 7), (6, 7), (7, 30), (29, 30), (30, 100), (364, 365) },
                new[] { 0, 6, 7, 29, 30, 364 }.Select(solved => (solved, DailyReward.After(solved).TryGet(out DailyReward? next) ? next.DaysSolved : 0)));
            Assert.False(DailyReward.After(365).HasValue);
        }

        private static UtcDay Later(int days) => new(First.Number + days);

        /// <summary>The days of a row of marks, the first of which is <see cref="First"/>; the not played at its ends are left out, as no mark is kept for them.</summary>
        private static DailyDays DaysOf(string row)
        {
            DailyDays days = DailyDays.None;
            for (int index = 0; index < row.Length; index++)
            {
                days = days.With(Later(index), (DailyMark)(row[index] - '0'));
            }

            return days;
        }
    }
}
