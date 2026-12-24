namespace CoveredLot.Core.Navigation
{
    /// <summary>What the shop's page waits for, or says over itself about the player's purchases. Closed set.</summary>
    public enum ShopNotice
    {
        None,

        /// <summary>The player is in the store's own window, or the store is asked what they have bought: the page takes no press but the way back.</summary>
        AtTheStore,

        /// <summary>Purchases that were missing on this phone are back.</summary>
        Restored,

        /// <summary>Nothing was missing on this phone.</summary>
        NothingMissing,

        /// <summary>The store did not say what the player has bought.</summary>
        StoreSilent,

        /// <summary>The player has chosen to pay later, so what they buy is not theirs yet.</summary>
        PaidLater,
    }
}
