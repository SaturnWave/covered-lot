using System;
using System.Linq;
using CoveredLot.Core.Shop;
using PuzzleCore;

namespace CoveredLot.Client
{
    /// <summary>
    /// The phone's piece that speaks with Google Play, as the game calls it (P15 item 6, Q236): Java, in a library that only a
    /// release build with Google Play's billing holds (Plugins/Android/GooglePlayBilling.androidlib).
    /// </summary>
    internal sealed class PhoneGooglePlay : IGooglePlay
    {
        private const string JavaClass = "com.saturnwave.deduce.billing.GooglePlay";

        private readonly JavaPiece<GooglePlayAnswer> _piece;

        /// <summary>Makes the piece, from the game's thread.</summary>
        /// <param name="key">Google Play's key of this app, by which the piece knows what Google has signed.</param>
        public PhoneGooglePlay(string key) => _piece = new JavaPiece<GooglePlayAnswer>(JavaClass, GooglePlayAnswerJson.Read, answer => Says(answer), key);

        public Action<GooglePlayAnswer> Says { get; set; } = _ => { };

        public void AskForPrices(int question, ReadOnlyArray<StoreProduct> products) =>
            _piece.Call("askForPrices", question, products.Select(StoreProducts.NameOf).ToArray());

        public void AskForPurchases(int question) => _piece.Call("askForPurchases", question);

        public void OpenWindow(StoreProduct product) => _piece.Call("openWindow", StoreProducts.NameOf(product));

        public void UseUp(PurchaseId purchase) => _piece.Call("useUp", purchase.Text);

        public void Acknowledge(PurchaseId purchase) => _piece.Call("acknowledge", purchase.Text);
    }
}
