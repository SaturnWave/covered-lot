namespace CoveredLot.Core.Session
{
    /// <summary>
    /// Whether a fail screen may offer a rewarded ad: simulated, as in the greybox test, where a short screen stands in for
    /// the ad (P12 item 5); or none, as in the release build of Play's closed test, which shows no ad at all (Q200). Closed.
    /// </summary>
    public enum RewardedAds
    {
        Simulated,
        None,
    }
}
