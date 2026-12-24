namespace CoveredLot.Core.Insights
{
    /// <summary>What Insight can do on the level on screen, for a player who has it. Closed set.</summary>
    public enum InsightStanding
    {
        /// <summary>It can lift a cover now.</summary>
        Ready,

        /// <summary>It has lifted the one cover it may on this level.</summary>
        UsedHere,

        /// <summary>The player holds no charge for it.</summary>
        NoCharge,

        /// <summary>It has lifted none here, and there is none for it to lift: no cover is down, or the level is over.</summary>
        NothingToLift,
    }
}
