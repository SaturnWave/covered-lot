using System;
using CoveredLot.Core.Online;
using CoveredLotCloud;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// Glicko-2 as Mark Glickman's paper sets it out: its worked example comes out as the paper prints it; a period without
    /// games grows only the deviation, by the paper's rule, and a period of no time changes nothing; a draw between equal
    /// ratings leaves the value where it was; a win and a loss between equals move the value the same amount either way; an
    /// upset raises the volatility and an expected result lowers it; and inputs that are no rating's are refused.
    /// </summary>
    public sealed class Glicko2Tests
    {
        /// <summary>The paper's τ.</summary>
        private static readonly Glicko2 Paper = new(0.5);

        private static readonly DuelRating PaperPlayer = Rating(1500, 200, 0.06);

        [Fact]
        public void The_paper_s_worked_example_comes_out_as_the_paper_prints_it()
        {
            Glicko2Game[] games =
            {
                new(new RatingValue(1400), new RatingDeviation(30), DuelOutcome.Won),
                new(new RatingValue(1550), new RatingDeviation(100), DuelOutcome.Lost),
                new(new RatingValue(1700), new RatingDeviation(300), DuelOutcome.Lost),
            };

            DuelRating after = Paper.Rate(PaperPlayer, games, 1);

            // The paper prints 1464.06, 151.52 and 0.05999 from steps it rounds; unrounded steps give 1464.0507, 151.5165
            // and 0.059996.
            Assert.Equal(1464.06, after.Value.Points, 0.01);
            Assert.Equal(151.52, after.Deviation.Points, 0.01);
            Assert.Equal(0.05999, after.Volatility.Value, 0.00001);
        }

        [Fact]
        public void A_period_without_games_grows_only_the_deviation_by_the_paper_s_rule()
        {
            DuelRating after = Paper.Rate(PaperPlayer, Array.Empty<Glicko2Game>(), 1);

            Assert.Equal(PaperPlayer.Value, after.Value);
            Assert.Equal(PaperPlayer.Volatility, after.Volatility);
            Assert.Equal(Math.Sqrt(Math.Pow(200 / 173.7178, 2) + 0.06 * 0.06) * 173.7178, after.Deviation.Points, 0.000001);
            Assert.Equal(after.Deviation, Glicko2.Aged(PaperPlayer, 1));
        }

        [Fact]
        public void A_period_of_no_time_without_games_changes_nothing()
        {
            DuelRating after = Paper.Rate(PaperPlayer, Array.Empty<Glicko2Game>(), 0);

            Assert.Equal(PaperPlayer.Value, after.Value);
            Assert.Equal(200, after.Deviation.Points, 0.000000001);
            Assert.Equal(PaperPlayer.Volatility, after.Volatility);
        }

        [Fact]
        public void A_draw_between_equal_ratings_leaves_the_value_where_it_was_and_narrows_the_deviation()
        {
            DuelRating player = Rating(1620, 80, 0.06);

            DuelRating after = Paper.Rate(player, new[] { Glicko2Game.Against(player, DuelOutcome.Drawn) }, 1);

            Assert.Equal(1620, after.Value.Points, 0.000000001);
            Assert.True(after.Deviation.Points < 80, after.Deviation.ToString());
        }

        [Fact]
        public void A_win_and_a_loss_between_equal_ratings_move_the_value_the_same_amount_either_way()
        {
            DuelRating player = Rating(1500, 350, 0.06);

            DuelRating won = Paper.Rate(player, new[] { Glicko2Game.Against(player, DuelOutcome.Won) }, 1);
            DuelRating lost = Paper.Rate(player, new[] { Glicko2Game.Against(player, DuelOutcome.Lost) }, 1);

            Assert.True(won.Value.Points > 1500, won.Value.ToString());
            Assert.Equal(won.Value.Points - 1500, 1500 - lost.Value.Points, 0.000000001);
            Assert.Equal(won.Deviation, lost.Deviation);
            Assert.Equal(won.Volatility, lost.Volatility);
        }

        [Fact]
        public void An_upset_raises_the_volatility_and_an_expected_result_lowers_it()
        {
            DuelRating strong = Rating(1900, 50, 0.06);
            DuelRating weak = Rating(1300, 50, 0.06);

            DuelRating upset = Paper.Rate(strong, new[] { Glicko2Game.Against(weak, DuelOutcome.Lost) }, 1);
            DuelRating expected = Paper.Rate(strong, new[] { Glicko2Game.Against(weak, DuelOutcome.Won) }, 1);

            Assert.True(upset.Volatility.Value > 0.06, upset.Volatility.ToString());
            Assert.True(expected.Volatility.Value < 0.06, expected.Volatility.ToString());
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-0.5)]
        [InlineData(double.NaN)]
        [InlineData(double.PositiveInfinity)]
        public void A_tau_that_is_not_a_finite_number_above_zero_is_refused(double tau) =>
            Assert.Throws<ArgumentOutOfRangeException>(() => new Glicko2(tau));

        [Theory]
        [InlineData(-1)]
        [InlineData(double.NaN)]
        [InlineData(double.PositiveInfinity)]
        public void A_period_that_spans_no_finite_time_from_0_up_is_refused(double periods)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Paper.Rate(PaperPlayer, Array.Empty<Glicko2Game>(), periods));
            Assert.Throws<ArgumentOutOfRangeException>(() => Glicko2.Aged(PaperPlayer, periods));
        }

        [Fact]
        public void No_rating_is_refused_as_the_player_or_as_the_opponent()
        {
            Glicko2Game game = Glicko2Game.Against(PaperPlayer, DuelOutcome.Won);
            Glicko2Game againstNone = new(new RatingValue(1500), default, DuelOutcome.Won);

            Assert.Throws<ArgumentException>(() => Paper.Rate(default, new[] { game }, 1));
            Assert.Throws<ArgumentException>(() => Glicko2.Aged(default, 1));
            Assert.Throws<ArgumentException>(() => Paper.Rate(PaperPlayer, new[] { againstNone }, 1));
        }

        [Fact]
        public void An_outcome_outside_the_set_is_refused() =>
            Assert.Throws<ArgumentOutOfRangeException>(
                () => Paper.Rate(PaperPlayer, new[] { Glicko2Game.Against(PaperPlayer, (DuelOutcome)3) }, 1));

        [Fact]
        public void Games_whose_expected_scores_are_certain_tell_nothing_and_are_refused()
        {
            DuelRating faraway = Rating(1e300, 200, 0.06);

            Assert.Throws<InvalidOperationException>(
                () => Paper.Rate(faraway, new[] { Glicko2Game.Against(PaperPlayer, DuelOutcome.Won) }, 1));
        }

        private static DuelRating Rating(double value, double deviation, double volatility) =>
            new(new RatingValue(value), new RatingDeviation(deviation), new RatingVolatility(volatility));
    }
}
