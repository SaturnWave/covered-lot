namespace CoveredLot.Core.Shop
{
    /// <summary>Whether the shop has the starter pack for the player (Q107): from level 20's win until they buy it. Closed set.</summary>
    public enum StarterPackOffer
    {
        /// <summary>It is not open to the player yet, or it is theirs.</summary>
        None,

        /// <summary>The player sees it for the first time.</summary>
        New,

        Open,
    }
}
