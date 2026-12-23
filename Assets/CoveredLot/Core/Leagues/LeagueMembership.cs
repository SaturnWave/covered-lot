namespace CoveredLot.Core.Leagues
{
    /// <summary>
    /// Whether the player plays in the league (Q190): everyone can from their first counted Daily Lot on, once the game has
    /// told them how it works and they have said so, and they can stay out, then or later. The phone keeps it: the server
    /// has no switch, and puts a player who calls it into a group. Closed set.
    /// </summary>
    public enum LeagueMembership
    {
        /// <summary>The player has not been told how the league works yet, so the server has not been called for them.</summary>
        NotAsked,

        In,

        /// <summary>The player stays out, and the server has not taken them out of their groups yet.</summary>
        Leaving,

        Out,
    }
}
