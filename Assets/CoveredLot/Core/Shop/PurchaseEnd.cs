namespace CoveredLot.Core.Shop
{
    /// <summary>How the store's own window closed. Anyone who stands for a store makes one of its cases. Closed set.</summary>
    public abstract class PurchaseEnd
    {
        private PurchaseEnd()
        {
        }

        /// <summary>The player has paid.</summary>
        public sealed class Bought : PurchaseEnd
        {
            /// <param name="purchase">What they paid for (<see cref="PurchaseState.Paid"/>).</param>
            public Bought(StorePurchase purchase) => Purchase = purchase;

            public StorePurchase Purchase { get; }
        }

        /// <summary>The player has chosen to pay later. Once they have, the store has news (<see cref="IAppStore.HasNews"/>).</summary>
        public sealed class PaidLater : PurchaseEnd
        {
        }

        /// <summary>The store does not sell the product again: the player has it, and this phone has not heard of it.</summary>
        public sealed class TheirsAlready : PurchaseEnd
        {
        }

        /// <summary>The player left the store's window, or the store refused the payment, which it says itself.</summary>
        public sealed class NotBought : PurchaseEnd
        {
        }
    }
}
