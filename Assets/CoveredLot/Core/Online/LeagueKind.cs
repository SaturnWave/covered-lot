namespace CoveredLot.Core.Online
{
    /// <summary>
    /// The league's two kinds on the Daily Lot's counted results (Q184, Q189), each with its own periods and groups. Closed
    /// set.
    /// </summary>
    public enum LeagueKind
    {
        /// <summary>A week, Monday to Monday in UTC, which counts its best 5 days.</summary>
        Weekly,

        /// <summary>A calendar month in UTC, which counts its best 20 days.</summary>
        Monthly,
    }
}
