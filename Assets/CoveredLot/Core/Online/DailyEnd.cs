namespace CoveredLot.Core.Online
{
    /// <summary>How a counted attempt of the Daily Lot ended. Closed set: an attempt still in play is not counted.</summary>
    public enum DailyEnd
    {
        Won,

        Failed,

        /// <summary>The player gave the attempt up, before a fail or after one.</summary>
        Conceded,
    }
}
