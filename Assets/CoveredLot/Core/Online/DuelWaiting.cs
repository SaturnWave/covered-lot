namespace CoveredLot.Core.Online
{
    /// <summary>
    /// A result of the player's that waits for an opponent (Q193: at most three): the duel, the player's play, and when it
    /// began to wait. After 7 days without an opponent's result the duel is void.
    /// </summary>
    public sealed class DuelWaiting
    {
        public DuelWaiting(DuelId duel, DuelPlay mine, string since)
        {
            Duel = duel;
            Mine = mine;
            Since = since;
        }

        public DuelId Duel { get; }

        public DuelPlay Mine { get; }

        /// <summary>When the result began to wait: a UTC time written <c>yyyy-MM-ddTHH:mm:ssZ</c>, by the server's clock.</summary>
        public string Since { get; }
    }
}
