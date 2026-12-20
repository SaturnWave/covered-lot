using System;
using System.Linq;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Online;
using CoveredLot.Core.Session;
using PuzzleCore;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The duels' rules (docs/duel-server.md): a win beats a fail, a concession or an unsent attempt; between two wins the
    /// fewer bays at the peak wins and equal peaks draw; two plays that are not wins draw whatever their peaks (Q192); the
    /// other player's outcome mirrors a player's; equal ratings share a place on the rating board; and the limits are the ones
    /// the user decided (Q193, Q194).
    /// </summary>
    public sealed class DuelRulesTests
    {
        [Theory]
        [InlineData(4, 5, DuelOutcome.Won)]
        [InlineData(5, 4, DuelOutcome.Lost)]
        [InlineData(5, 5, DuelOutcome.Drawn)]
        [InlineData(1, 9, DuelOutcome.Won)]
        public void Between_two_wins_the_fewer_bays_at_the_peak_wins_and_equal_peaks_draw(int mine, int theirs, DuelOutcome outcome) =>
            Assert.Equal(outcome, DuelRules.Compare(Won(mine), Won(theirs)));

        [Theory]
        [InlineData(DailyEnd.Failed)]
        [InlineData(DailyEnd.Conceded)]
        public void A_win_beats_a_fail_or_a_concession_whatever_their_peaks(DailyEnd end)
        {
            Assert.Equal(DuelOutcome.Won, DuelRules.Compare(Won(9), Counted(end, 1)));
            Assert.Equal(DuelOutcome.Lost, DuelRules.Compare(Counted(end, 1), Won(9)));
        }

        [Fact]
        public void A_win_beats_an_attempt_not_sent_in_time()
        {
            Assert.Equal(DuelOutcome.Won, DuelRules.Compare(Won(9), new DuelPlay.Unsent()));
            Assert.Equal(DuelOutcome.Lost, DuelRules.Compare(new DuelPlay.Unsent(), Won(9)));
        }

        [Theory]
        [InlineData(DailyEnd.Failed, DailyEnd.Failed)]
        [InlineData(DailyEnd.Failed, DailyEnd.Conceded)]
        [InlineData(DailyEnd.Conceded, DailyEnd.Conceded)]
        public void Two_plays_that_are_not_wins_draw_whatever_their_peaks(DailyEnd mine, DailyEnd theirs)
        {
            Assert.Equal(DuelOutcome.Drawn, DuelRules.Compare(Counted(mine, 3), Counted(theirs, 9)));
            Assert.Equal(DuelOutcome.Drawn, DuelRules.Compare(Counted(mine, 9), Counted(theirs, 3)));
            Assert.Equal(DuelOutcome.Drawn, DuelRules.Compare(Counted(mine, 9), new DuelPlay.Unsent()));
        }

        [Fact]
        public void Two_attempts_not_sent_in_time_draw() =>
            Assert.Equal(DuelOutcome.Drawn, DuelRules.Compare(new DuelPlay.Unsent(), new DuelPlay.Unsent()));

        [Fact]
        public void Only_a_win_has_a_peak_the_comparison_reads()
        {
            Assert.Equal(Option.Some(new Peak(new CapacityCount(4))), Won(4).WinningPeak);
            Assert.Equal(Option.None<Peak>(), Counted(DailyEnd.Failed, 4).WinningPeak);
            Assert.Equal(Option.None<Peak>(), Counted(DailyEnd.Conceded, 4).WinningPeak);
            Assert.Equal(Option.None<Peak>(), new DuelPlay.Unsent().WinningPeak);
        }

        [Theory]
        [InlineData(DuelOutcome.Won, DuelOutcome.Lost)]
        [InlineData(DuelOutcome.Drawn, DuelOutcome.Drawn)]
        [InlineData(DuelOutcome.Lost, DuelOutcome.Won)]
        public void The_other_player_s_outcome_mirrors_a_player_s(DuelOutcome mine, DuelOutcome theirs) =>
            Assert.Equal(theirs, DuelRules.ForOpponent(mine));

        [Fact]
        public void The_comparison_gives_the_other_player_the_mirrored_outcome_for_every_pair_of_plays()
        {
            DuelPlay[] plays =
            {
                Won(3), Won(4), Won(4), Counted(DailyEnd.Failed, 9), Counted(DailyEnd.Conceded, 2), new DuelPlay.Unsent(),
            };

            foreach (DuelPlay mine in plays)
            {
                foreach (DuelPlay theirs in plays)
                {
                    Assert.Equal(DuelRules.ForOpponent(DuelRules.Compare(mine, theirs)), DuelRules.Compare(theirs, mine));
                }
            }
        }

        [Fact]
        public void An_outcome_outside_the_set_has_no_mirror() =>
            Assert.Throws<ArgumentOutOfRangeException>(() => DuelRules.ForOpponent((DuelOutcome)3));

        [Theory]
        [InlineData(new[] { 2100, 1840, 1840, 1790 }, new[] { 1, 2, 2, 4 })]
        [InlineData(new[] { 1840, 1840, 1840 }, new[] { 1, 1, 1 })]
        [InlineData(new[] { 1500 }, new[] { 1 })]
        [InlineData(new int[0], new int[0])]
        public void Equal_ratings_share_a_place_and_the_next_place_counts_every_player_above_it(int[] ratings, int[] places) =>
            Assert.Equal(places.Select(place => new LeaguePlace(place)), DuelRules.PlacesOf(ratings));

        [Fact]
        public void The_limits_are_the_ones_the_user_decided()
        {
            Assert.Equal(1, DuelRules.MostOpenAttempts);
            Assert.Equal(3, DuelRules.MostWaiting);
            Assert.Equal(100, DuelRules.ResultsKept);
            Assert.Equal(100, DuelRules.BoardTop);
            Assert.Equal(5, DuelRules.BoardNeighbours);
        }

        private static DuelPlay Won(int peak) => Counted(DailyEnd.Won, peak);

        private static DuelPlay Counted(DailyEnd end, int peak) =>
            new DuelPlay.Counted(new DailyResult(end, new Peak(new CapacityCount(peak)), new PeakPar(new CapacityCount(4))));
    }
}
