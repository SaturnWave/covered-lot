namespace CoveredLot.Core.Development
{
    /// <summary>The day's lot just solved that brings the player's total to one that gives a ground (<see cref="PrizeSamples"/>). Closed set.</summary>
    public enum PrizeSample
    {
        /// <summary>7 days: COBBLE.</summary>
        Week,

        /// <summary>30 days: TIMBER, which the design draws.</summary>
        Month,

        /// <summary>100 days: MARBLE.</summary>
        Hundred,

        /// <summary>365 days: BRASS.</summary>
        Year,
    }
}
