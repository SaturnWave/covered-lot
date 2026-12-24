namespace CoveredLot.Core.Session
{
    /// <summary>
    /// Whether a fail screen may offer a rewarded ad: simulated, as in the greybox test and the trial build, where a short
    /// screen stands in for the ad (P12 item 5); or none, as in a release build, which shows no ad until it has an ad
    /// network's (Q200). Closed.
    /// </summary>
    public enum RewardedAds
    {
        Simulated,
        None,
    }
}
