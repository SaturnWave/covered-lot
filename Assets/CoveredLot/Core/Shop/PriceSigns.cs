using System;
using System.Linq;

namespace CoveredLot.Core.Shop
{
    /// <summary>
    /// The signs a price is shown with as the store writes it: those that every font of the game has. Google writes a price for
    /// the player's own currency and language, so it can hold any sign there is; a price with one that is missing here is
    /// written with its currency's code instead (<see cref="StorePrice.FromTheStore"/>). The fonts are cuts of the design's
    /// Archivo, which has no hryvnia, baht, shekel, tenge or lari sign and no letters but Latin ones.
    /// </summary>
    public static class PriceSigns
    {
        /// <summary>The printable ASCII: letters, digits and marks, the dollar among them.</summary>
        private static readonly string Ascii = Every(from: ' ', to: '~');

        /// <summary>The second half of Latin-1: the pound, the yen, the cent, the space at which no line breaks, and the letters of Western Europe.</summary>
        private static readonly string Latin = Every(from: '\u00A0', to: '\u00FF');

        /// <summary>The colon, naira, won, dong, euro, peso, guarani, cedi, rupee, lira and rouble, and the letters of the zloty and the koruna.</summary>
        private const string Further = "\u20A1\u20A6\u20A9\u20AB\u20AC\u20B1\u20B2\u20B5\u20B9\u20BA\u20BD\u0142\u010D";

        /// <summary>Every one of them.</summary>
        public static string All { get; } = Ascii + Latin + Further;

        /// <summary>Whether the fonts have every sign of the text.</summary>
        public static bool HaveAllOf(string text) => text.All(sign => All.Contains(sign, StringComparison.Ordinal));

        private static string Every(char from, char to) => new string(Enumerable.Range(from, to - from + 1).Select(code => (char)code).ToArray());
    }
}
