namespace CoveredLot.Core.Development
{
    /// <summary>The test ad that covers the game (<see cref="TestAds"/>). Closed set.</summary>
    public enum TestAd
    {
        /// <summary>One that comes between two levels.</summary>
        BetweenLevels,

        /// <summary>One that the player chose, whose reward they lose by closing it now.</summary>
        BeforeItsReward,

        /// <summary>One that the player has watched for as long as its reward asks.</summary>
        RewardDue,
    }
}
