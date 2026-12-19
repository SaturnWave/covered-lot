namespace CoveredLotCloud
{
    /// <summary>
    /// A player's duel rating (Q194, docs/duel-server.md section 3): Glicko-2's three numbers. The value is the rating
    /// itself; the deviation says how unsure the value is, so a new or long-idle player's is high; and the volatility says
    /// how much the value is expected to move. <see cref="DuelRatings"/> gives the start, changes it after each rated duel
    /// and says what the phone shows. default(DuelRating) is no rating, which <see cref="Glicko2"/> refuses.
    /// </summary>
    public readonly record struct DuelRating(RatingValue Value, RatingDeviation Deviation, RatingVolatility Volatility);
}
