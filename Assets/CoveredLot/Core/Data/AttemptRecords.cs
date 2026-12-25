namespace CoveredLot.Core.Data
{
    /// <summary>Whether a log holds each attempt's record, move by move, beside its events. Closed set.</summary>
    public enum AttemptRecords
    {
        /// <summary>It does: a tester's, whose attempts are played over again to look at the levels.</summary>
        Kept,

        /// <summary>It does not: a player's who shares how they play, as the statistics take events alone.</summary>
        LeftOut,
    }
}
