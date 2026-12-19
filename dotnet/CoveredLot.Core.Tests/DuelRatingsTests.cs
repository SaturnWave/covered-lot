using System;
using CoveredLot.Core.Online;
using CoveredLotCloud;
using PuzzleCore;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The duel rating's rules (Q194): a new player starts at 1500 with a deviation of 500 and a volatility of 0.09; a first
    /// duel between two new players moves them apart by the same amount; the deviation grows with the time since the last
    /// change, so that a settled 60 is back at 110 after a year, never past 500, and not at all without a last change or with
    /// a clock behind it; a duel after a long break moves the value further; a rating keeps its bounds; the phone shows a
    /// whole number, with a "?" from a deviation of 110, and the board takes a rating up to 75; and each number is a finite
    /// one, read back in invariant digits.
    /// </summary>
    public sealed class DuelRatingsTests
    {
        private static readonly DateTimeOffset Now = new(2026, 12, 19, 12, 0, 0, TimeSpan.Zero);

        private static readonly DuelRating Settled = Rating(1800, 60, 0.06);

        [Fact]
        public void A_new_player_starts_at_1500_with_a_deviation_of_500_and_a_volatility_of_0_09()
        {
            Assert.Equal(Rating(1500, 500, 0.09), DuelRatings.Start);
            Assert.True(DuelRatings.IsProvisional(DuelRatings.Start.Deviation));
            Assert.False(DuelRatings.IsSettled(DuelRatings.Start.Deviation));
        }

        [Fact]
        public void A_first_duel_between_two_new_players_moves_them_apart_by_the_same_amount_and_narrows_both()
        {
            DuelRating won = FirstDuel(DuelOutcome.Won);
            DuelRating drawn = FirstDuel(DuelOutcome.Drawn);
            DuelRating lost = FirstDuel(DuelOutcome.Lost);

            // Glicko-2's steps worked through apart, in double precision: 1741.475866 and 1258.524134, each with a
            // deviation of 396.689817, and a volatility of 0.08999830 after a win or a loss.
            Assert.Equal(1741.475866, won.Value.Points, 0.000001);
            Assert.Equal(1500, drawn.Value.Points, 0.000000001);
            Assert.Equal(1258.524134, lost.Value.Points, 0.000001);
            Assert.Equal(396.689817, won.Deviation.Points, 0.000001);
            Assert.Equal(won.Deviation, drawn.Deviation);
            Assert.Equal(won.Deviation, lost.Deviation);
            Assert.Equal(0.08999830, won.Volatility.Value, 0.00000001);
            Assert.Equal(1741, DuelRatings.Shown(won.Value));
            Assert.True(DuelRatings.IsProvisional(won.Deviation));
        }

        [Fact]
        public void The_deviation_grows_with_the_time_away_so_that_a_settled_60_is_back_at_110_after_a_year()
        {
            RatingDeviation afterAYear = DuelRatings.DeviationAt(Settled, Option.Some(Now), Now.AddDays(365));

            Assert.Equal(110, afterAYear.Points, 0.01);
            Assert.True(DuelRatings.IsProvisional(afterAYear), afterAYear.ToString());
        }

        [Fact]
        public void The_deviation_grows_no_further_than_500()
        {
            Assert.Equal(new RatingDeviation(500), DuelRatings.DeviationAt(Settled, Option.Some(Now), Now.AddYears(100)));
            Assert.Equal(new RatingDeviation(500), DuelRatings.DeviationAt(DuelRatings.Start, Option.Some(Now), Now.AddDays(3)));
        }

        [Fact]
        public void The_deviation_does_not_grow_without_a_last_change_or_with_a_clock_behind_it()
        {
            Assert.Equal(60, DuelRatings.DeviationAt(Settled, Option.None<DateTimeOffset>(), Now).Points, 0.000000001);
            Assert.Equal(60, DuelRatings.DeviationAt(Settled, Option.Some(Now), Now).Points, 0.000000001);
            Assert.Equal(60, DuelRatings.DeviationAt(Settled, Option.Some(Now.AddHours(1)), Now).Points, 0.000000001);
        }

        [Fact]
        public void A_duel_after_a_long_break_moves_the_value_further_than_one_right_after_the_last()
        {
            Glicko2Game win = Glicko2Game.Against(Settled, DuelOutcome.Won);

            DuelRating rightAfter = DuelRatings.After(Settled, Option.Some(Now), win, Now);
            DuelRating afterAYear = DuelRatings.After(Settled, Option.Some(Now.AddDays(-365)), win, Now);

            Assert.True(rightAfter.Value.Points > 1800, rightAfter.Value.ToString());
            Assert.True(afterAYear.Value.Points > rightAfter.Value.Points, afterAYear.Value.ToString());
        }

        [Fact]
        public void A_rating_keeps_its_value_between_400_and_4000_and_its_deviation_from_45()
        {
            DuelRating top = Rating(4000, 45, 0.06);
            DuelRating bottom = Rating(400, 45, 0.06);

            DuelRating topWins = DuelRatings.After(top, Option.Some(Now), Glicko2Game.Against(top, DuelOutcome.Won), Now);
            DuelRating bottomLoses = DuelRatings.After(bottom, Option.Some(Now), Glicko2Game.Against(bottom, DuelOutcome.Lost), Now);

            Assert.Equal(new RatingValue(4000), topWins.Value);
            Assert.Equal(new RatingDeviation(45), topWins.Deviation);
            Assert.Equal(new RatingValue(400), bottomLoses.Value);
            Assert.Equal(new RatingDeviation(45), bottomLoses.Deviation);
        }

        [Fact]
        public void A_rating_keeps_its_volatility_at_most_0_1_after_an_upset()
        {
            DuelRating strong = Rating(1500, 50, 0.1);

            DuelRating upset = DuelRatings.After(strong, Option.Some(Now), Glicko2Game.Against(Rating(1000, 50, 0.06), DuelOutcome.Lost), Now);

            Assert.Equal(new RatingVolatility(0.1), upset.Volatility);
        }

        [Theory]
        [InlineData(1500.4, 1500)]
        [InlineData(1500.5, 1501)]
        [InlineData(1499.5, 1500)]
        [InlineData(1258.524134, 1259)]
        public void The_phone_shows_the_value_rounded_to_a_whole_number_halves_away_from_zero(double value, int shown) =>
            Assert.Equal(shown, DuelRatings.Shown(new RatingValue(value)));

        [Theory]
        [InlineData(500, true, false)]
        [InlineData(110, true, false)]
        [InlineData(109.99, false, false)]
        [InlineData(75.01, false, false)]
        [InlineData(75, false, true)]
        [InlineData(45, false, true)]
        public void A_rating_shows_a_question_mark_from_a_deviation_of_110_and_goes_on_the_board_up_to_75(
            double deviation, bool provisional, bool settled)
        {
            Assert.Equal(provisional, DuelRatings.IsProvisional(new RatingDeviation(deviation)));
            Assert.Equal(settled, DuelRatings.IsSettled(new RatingDeviation(deviation)));
        }

        [Theory]
        [InlineData(double.NaN)]
        [InlineData(double.PositiveInfinity)]
        [InlineData(double.NegativeInfinity)]
        public void A_value_is_a_finite_number(double points) =>
            Assert.Throws<ArgumentOutOfRangeException>(() => new RatingValue(points));

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        [InlineData(double.NaN)]
        [InlineData(double.PositiveInfinity)]
        public void A_deviation_and_a_volatility_are_finite_numbers_above_zero(double number)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new RatingDeviation(number));
            Assert.Throws<ArgumentOutOfRangeException>(() => new RatingVolatility(number));
        }

        [Fact]
        public void Each_number_reads_back_in_invariant_digits_whatever_the_culture()
        {
            Assert.Equal("1741.5", new RatingValue(1741.5).ToString());
            Assert.Equal("62.25", new RatingDeviation(62.25).ToString());
            Assert.Equal("0.06", new RatingVolatility(0.06).ToString());
        }

        private static DuelRating FirstDuel(DuelOutcome outcome) =>
            DuelRatings.After(DuelRatings.Start, Option.None<DateTimeOffset>(), Glicko2Game.Against(DuelRatings.Start, outcome), Now);

        private static DuelRating Rating(double value, double deviation, double volatility) =>
            new(new RatingValue(value), new RatingDeviation(deviation), new RatingVolatility(volatility));
    }
}
