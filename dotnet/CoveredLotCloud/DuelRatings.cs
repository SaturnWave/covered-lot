using System;
using PuzzleCore;

namespace CoveredLotCloud
{
    /// <summary>
    /// The duel rating's rules (Q194, docs/duel-server.md section 3): Glicko-2 with the values Lichess runs it with, a rating
    /// period of its own for each rated duel, the deviation aged by the time since the player's last rating change, the
    /// bounds a rating keeps, and what the phone shows: a whole number, with a "?" while the deviation is high, and on the
    /// board only once it is low. Lichess's values come from its open code (lila's Glicko.scala and scalachess's glicko
    /// model, read on 2026-12-19): a start of 1500 with a deviation of 500 and a volatility of 0.09; τ 0.75; a deviation
    /// between 45 and 500, a volatility of at most 0.1 and a value between 400 and 4000; and 0.21436 rating periods a day,
    /// chosen there so that a settled deviation of 60 grows back to 110 in a year.
    /// </summary>
    public static class DuelRatings
    {
        private const double PeriodsPerDay = 0.21436;

        private const double LowestValue = 400;

        private const double HighestValue = 4000;

        private const double LowestDeviation = 45;

        private const double HighestDeviation = 500;

        private const double HighestVolatility = 0.1;

        /// <summary>The deviation from which the phone shows the rating with a "?".</summary>
        private const double ProvisionalFrom = 110;

        /// <summary>The deviation up to which a rating is settled enough for the rating board.</summary>
        private const double SettledUpTo = 75;

        private static readonly Glicko2 Calculator = new(0.75);

        /// <summary>A new player's rating: 1500, with the highest deviation, 500, and a volatility of 0.09.</summary>
        public static DuelRating Start { get; } =
            new(new RatingValue(1500), new RatingDeviation(HighestDeviation), new RatingVolatility(0.09));

        /// <summary>
        /// The player's rating after a rated duel that came out as the game says, applied at the moment: one rating period with
        /// that one game, spanning the time since <paramref name="lastChanged"/>, the moment of the player's last rating change
        /// (none for a new player, whose deviation is already the highest), and then kept within the bounds.
        /// </summary>
        public static DuelRating After(DuelRating mine, Option<DateTimeOffset> lastChanged, Glicko2Game game, DateTimeOffset now) =>
            Bounded(Calculator.Rate(mine, new[] { game }, PeriodsBetween(lastChanged, now)));

        /// <summary>
        /// The player's deviation at the moment: grown with the time since their last rating change, up to the highest. The
        /// phone's "?" reads it (<see cref="IsProvisional"/>), so a rating shows as unsure again after a long time away.
        /// </summary>
        public static RatingDeviation DeviationAt(DuelRating mine, Option<DateTimeOffset> lastChanged, DateTimeOffset now) =>
            Bounded(Glicko2.Aged(mine, PeriodsBetween(lastChanged, now)));

        /// <summary>The rating the phone shows: its value rounded to a whole number, halves away from zero.</summary>
        public static int Shown(RatingValue value) => (int)Math.Round(value.Points, MidpointRounding.AwayFromZero);

        /// <summary>Whether the phone shows the rating with a "?" (Q194): its deviation is 110 or more.</summary>
        public static bool IsProvisional(RatingDeviation deviation) => deviation.Points >= ProvisionalFrom;

        /// <summary>Whether a rating is settled enough for the rating board (Q194): its deviation is 75 or less.</summary>
        public static bool IsSettled(RatingDeviation deviation) => deviation.Points <= SettledUpTo;

        /// <summary>The rating periods between the last change and the moment: none without a last change, or with a clock behind it.</summary>
        private static double PeriodsBetween(Option<DateTimeOffset> lastChanged, DateTimeOffset now) =>
            lastChanged.TryGet(out DateTimeOffset last) && now > last ? (now - last).TotalDays * PeriodsPerDay : 0;

        private static DuelRating Bounded(DuelRating rating) => new(
            new RatingValue(Math.Clamp(rating.Value.Points, LowestValue, HighestValue)),
            Bounded(rating.Deviation),
            new RatingVolatility(Math.Min(rating.Volatility.Value, HighestVolatility)));

        private static RatingDeviation Bounded(RatingDeviation deviation) =>
            new(Math.Clamp(deviation.Points, LowestDeviation, HighestDeviation));
    }
}
