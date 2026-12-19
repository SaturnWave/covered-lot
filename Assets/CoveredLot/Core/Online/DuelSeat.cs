namespace CoveredLot.Core.Online
{
    /// <summary>
    /// A player's side of a duel (docs/duel-server.md). The first player opens the duel and plays its board first; the second
    /// takes it once the first result is in, through the pairing in a rated duel (Q191) or the code in a friend duel (Q196).
    /// Closed set.
    /// </summary>
    public enum DuelSeat
    {
        First,

        Second,
    }
}
