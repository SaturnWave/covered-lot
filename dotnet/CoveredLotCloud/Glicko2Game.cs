using CoveredLot.Core.Online;

namespace CoveredLotCloud
{
    /// <summary>
    /// One game of a Glicko-2 rating period (<see cref="Glicko2"/>): the opponent's rating value and deviation, and how the
    /// game came out for the player being rated. The opponent's volatility plays no part in the player's change. A game
    /// against no deviation, default(RatingDeviation), is refused.
    /// </summary>
    public readonly record struct Glicko2Game(RatingValue OpponentValue, RatingDeviation OpponentDeviation, DuelOutcome Outcome)
    {
        /// <summary>A game against the opponent's rating, which came out for the player being rated as the outcome says.</summary>
        public static Glicko2Game Against(DuelRating opponent, DuelOutcome outcome) => new(opponent.Value, opponent.Deviation, outcome);
    }
}
