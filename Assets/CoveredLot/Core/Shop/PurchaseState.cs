namespace CoveredLot.Core.Shop
{
    /// <summary>How far a purchase has come at the store. Closed set.</summary>
    public enum PurchaseState
    {
        /// <summary>The player has chosen to pay later, in a shop for one. Nothing is theirs before they do.</summary>
        ToBePaid,

        /// <summary>The player has paid, and the store has not heard yet that they have what it brings.</summary>
        Paid,

        /// <summary>The player has paid, and the store knows that they have what it brings.</summary>
        Settled,
    }
}
