using System;
using PuzzleCore;

namespace CoveredLot.Core.Shop
{
    /// <summary>
    /// The phone's piece that speaks with Google Play (Plugins/Android/GooglePlayBilling.androidlib), as the store asks it
    /// (<see cref="GooglePlayStore"/>). It decides nothing: it passes on what Google says, but for a purchase that Google has
    /// not signed. A question has a number, which its answer names; one that Google leaves open for half a minute is answered
    /// with silence.
    /// </summary>
    public interface IGooglePlay
    {
        /// <summary>What hears all that Google Play says, on the game's thread.</summary>
        Action<GooglePlayAnswer> Says { get; set; }

        /// <summary>Asks what the products cost this player.</summary>
        void AskForPrices(int question, ReadOnlyArray<StoreProduct> products);

        /// <summary>Asks for every purchase of the player's that is there.</summary>
        void AskForPurchases(int question);

        /// <summary>
        /// Opens Google's own window, in which the player pays for the product, at the price Google gave last. It does not open
        /// for one that Google never gave a price for.
        /// </summary>
        void OpenWindow(StoreProduct product);

        /// <summary>Uses the purchase up, which the player has what it brought of: its product can be bought again.</summary>
        void UseUp(PurchaseId purchase);

        /// <summary>Tells that the player has what the purchase brought, and it stays theirs.</summary>
        void Acknowledge(PurchaseId purchase);
    }
}
