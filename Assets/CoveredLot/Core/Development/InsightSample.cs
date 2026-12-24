namespace CoveredLot.Core.Development
{
    /// <summary>How the Insight of the design's player stands in a sample of a covered level (<see cref="InsightSamples"/>). Closed set.</summary>
    public enum InsightSample
    {
        /// <summary>They have not been taught it, and the level does.</summary>
        Due,

        /// <summary>It has lifted its cover on the level, and two charges are left.</summary>
        UsedHere,

        /// <summary>They hold no charge.</summary>
        NoCharge,

        /// <summary>They hold one, and winning the level earns another beside its gold.</summary>
        OneToEarn,

        /// <summary>They hold every charge, so winning the level pays its gold alone.</summary>
        EveryChargeHeld,
    }
}
