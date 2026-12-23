namespace CoveredLot.Core.Navigation
{
    /// <summary>
    /// Where the league's pages lead back to: the player opened them from the Daily Lot's page, or was on their way home
    /// from it when the game had something to show them. Closed set.
    /// </summary>
    public enum LeagueWayBack
    {
        DailyPage,

        Home,
    }
}
