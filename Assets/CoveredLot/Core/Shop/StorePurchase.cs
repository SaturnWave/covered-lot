namespace CoveredLot.Core.Shop
{
    /// <summary>One purchase of the player's as the store has it. Immutable.</summary>
    public sealed class StorePurchase
    {
        public StorePurchase(StoreProduct product, PurchaseId id, PurchaseState state)
        {
            Product = product;
            Id = id;
            State = state;
        }

        public StoreProduct Product { get; }

        public PurchaseId Id { get; }

        public PurchaseState State { get; }
    }
}
