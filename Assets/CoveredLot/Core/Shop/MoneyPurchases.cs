namespace CoveredLot.Core.Shop
{
    /// <summary>
    /// Whether the player can buy for money (Q110): off for a player under 18, and while their age is not known, until a parent
    /// turns it on in the settings. Closed set.
    /// </summary>
    public enum MoneyPurchases
    {
        Off,

        On,
    }
}
