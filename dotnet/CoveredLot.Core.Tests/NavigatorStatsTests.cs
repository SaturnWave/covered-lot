using System;
using System.Globalization;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Daily;
using CoveredLot.Core.Insights;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Session;
using CoveredLot.Core.Stats;
using CoveredLot.Core.Testing;
using CoveredLot.Core.Tests.Support;
using PuzzleCore;
using SharedClient;
using Xunit;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The player's stats through the navigator (Q101): in the test build the owner's alone, from the first level they win on.
    /// A level passed counts once, by its best win, and stays counted when an update has taken it off the map (Q166). The
    /// covered ones need a desk that keeps the covers Insight lifted, which NavigatorInsightChargesTests holds, and the Daily
    /// Lot's days come with the lot itself, at level 20's win.
    /// </summary>
    public sealed class NavigatorStatsTests
    {
        /// <summary>Form A's levels up to its first covered one, Level 10.</summary>
        private const string UpToTheFirstCovered = "3333333333";

        private static readonly OwnerCode TestOwner = new(OwnerCode.Sha256Of("TESTOWNER2345678"));

        private static readonly TesterCode FormBCode =
            TesterCode.Parse("K7Q2MU").TryGet(out TesterCode? code) ? code : throw new XunitException("no code");

        [Fact]
        public void The_stats_come_with_the_first_win_and_a_tester_has_none()
        {
            Navigator tester = Started(TestSave.Of(new TestPlayer.Tester(FormBCode), new LevelNumber(6)).WithLevelWon(new LevelNumber(5), StarRating.Three));
            Navigator owner = Started(OwnerWith(string.Empty));
            bool before = owner.Stats.HasValue;
            Win(owner, level: 1);

            Assert.False(tester.Stats.HasValue);
            Assert.False(before);
            Assert.Equal((1, 3), (StatsOf(owner).LevelsPassed, StatsOf(owner).Stars));
        }

        [Fact]
        public void A_level_passed_counts_once_by_its_best_win()
        {
            Navigator navigator = Started(OwnerWith("31021"));
            PlayerStats before = StatsOf(navigator);
            Win(navigator, level: 2);
            PlayerStats after = StatsOf(navigator);

            Assert.Equal((1, 1, 2), (before.WonAtPar, before.WonOneOver, before.WonWithMore));
            Assert.Equal((4, 7), (before.LevelsPassed, before.Stars));
            Assert.Equal((2, 1, 1), (after.WonAtPar, after.WonOneOver, after.WonWithMore));
            Assert.Equal((4, 9), (after.LevelsPassed, after.Stars));
        }

        [Fact]
        public void A_level_that_has_left_the_map_stays_in_the_stats()
        {
            TestSave save = OwnerWith("333");
            LevelStars stars = save.Stars.WithOffTheMap(ReadOnlyArray.Of(StarRating.Two));

            PlayerStats stats = StatsOf(Started(new TestSave(save.Player, save.Pack, save.Next, save.Gold, save.FirstGame, save.FreeSpares, stars)));

            Assert.Equal((4, 11), (stats.LevelsPassed, stats.Stars));
        }

        [Fact]
        public void The_covered_levels_count_from_the_first_one_won_where_a_desk_keeps_their_covers()
        {
            var insight = new InsightDesk(new MemoryInsightBooks());
            Navigator navigator = Started(OwnerWith(UpToTheFirstCovered.Substring(1)), Desks.None.With(insight));
            bool before = StatsOf(navigator).Covered.HasValue;
            Win(navigator, level: UpToTheFirstCovered.Length);
            CoveredWins covered = Held(StatsOf(navigator).Covered);

            Assert.False(before);
            Assert.Equal((1, 1), (covered.Levels, covered.WithoutInsight));
            Assert.False(StatsOf(Started(OwnerWith(UpToTheFirstCovered))).Covered.HasValue);
        }

        [Fact]
        public void The_Daily_Lot_is_said_to_open_at_level_20_until_it_is_won()
        {
            Navigator navigator = Started(OwnerWith(new string('3', 19)), Desks.None.With(DailyDeskOfAPlayerNewToIt()));
            DailyStats before = StatsOf(navigator).Daily;
            Win(navigator, level: 20);

            Assert.Equal(20, Assert.IsType<DailyStats.NotOpen>(before).OpensAt.Value);
            Assert.IsType<DailyStats.NoneSolved>(StatsOf(navigator).Daily);
        }

        [Theory]
        [InlineData("1", "none")]
        [InlineData("2", "1, 0 on the first try, best 1")]
        [InlineData("555201001255", "7, 5 on the first try, best 4")]
        public void The_days_solved_are_told_once_there_is_one(string marks, string says)
        {
            DailyStats daily = StatsOf(KeptDailyBooks.Started(KeptDailyBooks.Days("2026-12-01", marks))).Daily;

            Assert.Equal(says, daily is DailyStats.Totals { Counts: var counts }
                ? Number(counts.Solved) + ", " + Number(counts.OnTheFirstTry) + " on the first try, best " + Number(counts.Best)
                : "none");
        }

        private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);

        private static PlayerStats StatsOf(Navigator navigator) => Held(navigator.Stats);

        private static T Held<T>(Option<T> value)
            where T : class => value.TryGet(out T? held) ? held : throw new XunitException("There is none.");

        private static DailyDesk DailyDeskOfAPlayerNewToIt()
        {
            var noon = new DateTimeOffset(2026, 12, 17, 12, 0, 0, TimeSpan.Zero);
            return new DailyDesk(new MemoryDailyBooks(), new ModuleDailyServer(noon) { IsOffline = true }, () => new UtcInstant(noon.ToUnixTimeSeconds()), new ManualClock(0));
        }

        /// <summary>Plays the level at par from the owner's list.</summary>
        private static void Win(Navigator navigator, int level)
        {
            navigator.Open(level);
            LotPlays.WinAtPar(Held(navigator.Screen.SessionInPlay));
        }

        private static Navigator Started(TestSave save) => Started(save, Desks.None);

        private static Navigator Started(TestSave save, Desks desks) => new(
            new MemorySaves(save),
            new RecordingCatalogues().Load,
            TestOwner,
            new ManualClock(0),
            new RecordingAttemptLog(),
            new RecordingOfferBook(),
            new LaterAnalyst(),
            desks);

        /// <summary>The save of an owner whose levels have these stars from Level 1 on, 0 for one not won.</summary>
        private static TestSave OwnerWith(string stars)
        {
            TestSave save = TestSave.Start(new TestPlayer.Owner(TestForm.A));
            for (int index = 0; index < stars.Length; index++)
            {
                save = stars[index] == '0' ? save : save.WithLevelWon(new LevelNumber(index + 1), (StarRating)(stars[index] - '0'));
            }

            return save;
        }
    }
}
