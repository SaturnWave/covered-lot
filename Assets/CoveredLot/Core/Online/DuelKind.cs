namespace CoveredLot.Core.Online
{
    /// <summary>The duels' two kinds (Q168, docs/duel-server.md). Closed set.</summary>
    public enum DuelKind
    {
        /// <summary>Two players the pairing finds by rating (Q191). Its result changes both ratings (Q194).</summary>
        Rated,

        /// <summary>A player and the friend who types their code (Q196). It changes no rating.</summary>
        Friend,
    }
}
