namespace CoveredLot.Core.Ads
{
    /// <summary>How an ad ended that the player chose to watch. Closed set.</summary>
    public enum RewardedAdEnd
    {
        /// <summary>They watched it for as long as its reward asks.</summary>
        Earned,

        /// <summary>They closed it sooner, or it did not open: it brings nothing.</summary>
        NotEarned,
    }
}
