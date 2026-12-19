namespace CoveredLot.Core.Online
{
    /// <summary>
    /// How a duel came out for one of its two players (Q168, Q192). Closed set. A rated duel's rating scores it as Glicko-2
    /// scores a game: 1 for a win, a half for a draw and 0 for a loss.
    /// </summary>
    public enum DuelOutcome
    {
        Won,

        Drawn,

        Lost,
    }
}
