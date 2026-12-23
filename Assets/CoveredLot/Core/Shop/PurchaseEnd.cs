namespace CoveredLot.Core.Shop
{
    /// <summary>How a purchase at the store ended. Closed set.</summary>
    public enum PurchaseEnd
    {
        Bought,

        /// <summary>The player left the store's window, or the store refused the payment, which it says itself.</summary>
        NotBought,
    }
}
