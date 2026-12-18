using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Online;
using CoveredLot.Core.Session;
using PuzzleCore;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The league's rules (docs/league-server.md): a day's points by the star rule, and none for a fail or a concession
    /// (Q184); a week's points are its best 5 days' and a month's its best 20 days' (Q184, Q189), so at most 15 and 60; a
    /// week's groups are filled with 30 players and a month's with 100 (Q186, Q189); equal points share a place, and the
    /// next place counts every player above it (Q187); and a place's band, the same for both kinds (Q186, Q189).
    /// </summary>
    public sealed class LeagueRulesTests
    {
        [Theory]
        [InlineData(4, 4, 3)]
        [InlineData(5, 4, 2)]
        [InlineData(6, 4, 1)]
        [InlineData(9, 4, 1)]
        [InlineData(1, 1, 3)]
        public void A_win_scores_its_stars_3_at_par_2_at_par_plus_1_and_1_for_any_other(int peak, int par, int points) =>
            Assert.Equal(new LeaguePoints(points), LeaguePoints.Of(Result(DailyEnd.Won, peak, par)));

        [Theory]
        [InlineData(DailyEnd.Failed)]
        [InlineData(DailyEnd.Conceded)]
        public void A_fail_or_a_concession_scores_nothing_whatever_its_peak(DailyEnd end)
        {
            Assert.Equal(default, LeaguePoints.Of(Result(end, 4, 4)));
            Assert.Equal(default, LeaguePoints.Of(Result(end, 0, 4)));
        }

        [Fact]
        public void Points_are_never_below_zero_and_none_is_zero()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new LeaguePoints(-1));
            Assert.Equal(new LeaguePoints(0), default);
        }

        [Fact]
        public void A_week_counts_its_best_5_days_and_a_month_its_best_20()
        {
            Assert.Equal(5, LeagueRules.DaysCounted(LeagueKind.Weekly));
            Assert.Equal(20, LeagueRules.DaysCounted(LeagueKind.Monthly));
        }

        [Theory]
        [InlineData(new[] { 3, 3, 3, 3, 3, 3, 3 }, 15)]
        [InlineData(new[] { 1, 2, 3, 0, 3, 2, 1 }, 11)]
        [InlineData(new[] { 0, 0, 0, 0, 0, 1, 1 }, 2)]
        [InlineData(new[] { 3, 0 }, 3)]
        [InlineData(new int[0], 0)]
        public void A_week_s_points_are_its_best_5_days_added_up(int[] days, int total) =>
            Assert.Equal(new LeaguePoints(total), LeagueRules.TotalOf(LeagueKind.Weekly, Points(days)));

        [Fact]
        public void A_month_s_points_are_its_best_20_days_added_up_at_most_60()
        {
            Assert.Equal(new LeaguePoints(60), LeagueRules.TotalOf(LeagueKind.Monthly, Points(Enumerable.Repeat(3, 31))));
            Assert.Equal(new LeaguePoints(60), LeagueRules.TotalOf(LeagueKind.Monthly, Points(Enumerable.Repeat(1, 11).Concat(Enumerable.Repeat(3, 20)))));
            Assert.Equal(new LeaguePoints(59), LeagueRules.TotalOf(LeagueKind.Monthly, Points(Enumerable.Repeat(3, 19).Concat(Enumerable.Repeat(2, 12)))));
            Assert.Equal(new LeaguePoints(24), LeagueRules.TotalOf(LeagueKind.Monthly, Points(Enumerable.Repeat(2, 12))));
        }

        [Theory]
        [InlineData(new[] { 15, 15, 12 }, new[] { 1, 1, 3 })]
        [InlineData(new[] { 12, 15, 15 }, new[] { 3, 1, 1 })]
        [InlineData(new[] { 15, 12, 12, 12, 9 }, new[] { 1, 2, 2, 2, 5 })]
        [InlineData(new[] { 0, 0 }, new[] { 1, 1 })]
        [InlineData(new[] { 7 }, new[] { 1 })]
        [InlineData(new int[0], new int[0])]
        public void Equal_points_share_a_place_and_the_next_place_counts_every_player_above_it(int[] group, int[] places) =>
            Assert.Equal(places.Select(place => new LeaguePlace(place)), LeagueRules.PlacesOf(Points(group).ToList()));

        [Theory]
        [InlineData(1, LeagueBand.First)]
        [InlineData(2, LeagueBand.Second)]
        [InlineData(3, LeagueBand.Third)]
        [InlineData(4, LeagueBand.FourthToTenth)]
        [InlineData(10, LeagueBand.FourthToTenth)]
        [InlineData(11, LeagueBand.EleventhToTwentieth)]
        [InlineData(20, LeagueBand.EleventhToTwentieth)]
        [InlineData(21, LeagueBand.TwentyFirstOn)]
        [InlineData(30, LeagueBand.TwentyFirstOn)]
        [InlineData(100, LeagueBand.TwentyFirstOn)]
        [InlineData(101, LeagueBand.TwentyFirstOn)]
        public void A_place_s_band_is_1st_2nd_3rd_4th_to_10th_11th_to_20th_or_21st_and_later(int place, LeagueBand band) =>
            Assert.Equal(band, LeagueRules.BandOf(new LeaguePlace(place)));

        [Fact]
        public void A_tie_for_2nd_gives_both_players_the_second_band_and_the_next_player_the_fourth()
        {
            IReadOnlyList<LeagueBand> bands = LeagueRules.PlacesOf(Points(new[] { 14, 12, 12, 11 }).ToList()).Select(LeagueRules.BandOf).ToList();

            Assert.Equal(new[] { LeagueBand.First, LeagueBand.Second, LeagueBand.Second, LeagueBand.FourthToTenth }, bands);
        }

        [Fact]
        public void A_place_counts_from_1_and_no_place_has_no_band()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new LeaguePlace(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => LeagueRules.BandOf(default));
        }

        [Fact]
        public void A_kind_that_is_not_a_league_s_counts_no_days() =>
            Assert.Throws<ArgumentOutOfRangeException>(() => LeagueRules.DaysCounted((LeagueKind)2));

        [Fact]
        public void A_week_s_groups_are_filled_with_30_players_and_a_month_s_with_100()
        {
            Assert.Equal(30, LeagueRules.GroupSize(LeagueKind.Weekly));
            Assert.Equal(100, LeagueRules.GroupSize(LeagueKind.Monthly));
            Assert.Throws<ArgumentOutOfRangeException>(() => LeagueRules.GroupSize((LeagueKind)2));
        }

        [Fact]
        public void A_week_scores_at_most_15_points_and_a_month_60()
        {
            Assert.Equal(new LeaguePoints(15), LeagueRules.MostPoints(LeagueKind.Weekly));
            Assert.Equal(new LeaguePoints(60), LeagueRules.MostPoints(LeagueKind.Monthly));
            Assert.Equal(LeagueRules.MostPoints(LeagueKind.Weekly), LeagueRules.TotalOf(LeagueKind.Weekly, Points(Enumerable.Repeat(3, 7))));
        }

        private static IEnumerable<LeaguePoints> Points(IEnumerable<int> values) => values.Select(value => new LeaguePoints(value));

        private static DailyResult Result(DailyEnd end, int peak, int par) => new(end, new Peak(new CapacityCount(peak)), new PeakPar(new CapacityCount(par)));
    }
}
