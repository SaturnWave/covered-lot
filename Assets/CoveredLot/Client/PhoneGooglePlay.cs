using System;
using System.Linq;
using System.Threading;
using CoveredLot.Core;
using CoveredLot.Core.Shop;
using PuzzleCore;
using PuzzleCore.Json;
using UnityEngine;
using UnityEngine.Android;
using UnityEngine.Scripting;

namespace CoveredLot.Client
{
    /// <summary>
    /// The phone's piece that speaks with Google Play, as the game calls it (P15 item 6, Q236): Java, in a library that only a
    /// release build with Google Play's billing holds (Plugins/Android/GooglePlayBilling.androidlib). What Google says comes as
    /// a line of JSON on Android's own main thread, and is heard on the game's, in its next frame.
    /// </summary>
    internal sealed class PhoneGooglePlay : IGooglePlay
    {
        private const string JavaClass = "com.saturnwave.deduce.billing.GooglePlay";

        /// <summary>The Java piece. The game has it for as long as it runs, so nothing lets go of it.</summary>
        private readonly AndroidJavaObject _piece;

        /// <summary>Makes the piece, from the game's thread.</summary>
        /// <param name="key">Google Play's key of this app, by which the piece knows what Google has signed.</param>
        public PhoneGooglePlay(string key)
        {
            SynchronizationContext game = SynchronizationContext.Current
                ?? throw new InvalidOperationException("The game's thread makes the piece that speaks with Google Play.");
            _piece = new AndroidJavaObject(JavaClass, AndroidApplication.currentActivity, key, new Listener(line => game.Post(_ => Hear(line), null)));
        }

        public Action<GooglePlayAnswer> Says { get; set; } = _ => { };

        public void AskForPrices(int question, ReadOnlyArray<StoreProduct> products) =>
            _piece.Call("askForPrices", question, products.Select(StoreProducts.NameOf).ToArray());

        public void AskForPurchases(int question) => _piece.Call("askForPurchases", question);

        public void OpenWindow(StoreProduct product) => _piece.Call("openWindow", StoreProducts.NameOf(product));

        public void UseUp(PurchaseId purchase) => _piece.Call("useUp", purchase.Text);

        public void Acknowledge(PurchaseId purchase) => _piece.Call("acknowledge", purchase.Text);

        private void Hear(string line)
        {
            FileLoadResult<GooglePlayAnswer> answer = GooglePlayAnswerJson.Read(line);
            switch (answer)
            {
                case FileLoadResult<GooglePlayAnswer>.Loaded loaded:
                    Says(loaded.Value);
                    break;
                case FileLoadResult<GooglePlayAnswer>.Invalid invalid:
                    Debug.LogError("The piece that speaks with Google Play wrote what the game does not read, at "
                        + string.Join(", ", invalid.Problems.Select(problem => problem.Path)) + ".");
                    break;
                default:
                    throw new UnknownEngineCaseException(answer);
            }
        }

        /// <summary>The piece's listener, which Android calls on its main thread.</summary>
        private sealed class Listener : AndroidJavaProxy
        {
            private readonly Action<string> _heard;

            public Listener(Action<string> heard)
                : base(JavaClass + "$Listener") => _heard = heard;

            /// <summary>Java calls it by this name, the one its interface gives it.</summary>
            [Preserve]
            public void said(string answer) => _heard(answer);
        }
    }
}
