using System.Collections.Generic;
using PuzzleCore;

namespace CoveredLot.Core.Shop
{
    /// <summary>What Google Play says to the game (<see cref="IGooglePlay"/>). Closed set.</summary>
    public abstract class GooglePlayAnswer
    {
        private GooglePlayAnswer()
        {
        }

        /// <summary>What the products of the question cost this player. One that Google does not sell them is missing.</summary>
        public sealed class Prices : GooglePlayAnswer
        {
            internal Prices(int question, IReadOnlyDictionary<StoreProduct, StorePrice> all)
            {
                Question = question;
                All = all;
            }

            public int Question { get; }

            public IReadOnlyDictionary<StoreProduct, StorePrice> All { get; }
        }

        /// <summary>Every purchase of the player's that is there, as the question asked.</summary>
        public sealed class Purchases : GooglePlayAnswer
        {
            internal Purchases(int question, ReadOnlyArray<StorePurchase> all)
            {
                Question = question;
                All = all;
            }

            public int Question { get; }

            public ReadOnlyArray<StorePurchase> All { get; }
        }

        /// <summary>Google Play had no answer to the question: there is no connection, no account, or something went wrong there.</summary>
        public sealed class Silence : GooglePlayAnswer
        {
            internal Silence(int question) => Question = question;

            public int Question { get; }
        }

        /// <summary>Something became of these purchases, in the window or while nobody asked. None of them is left when Google had signed none.</summary>
        public sealed class News : GooglePlayAnswer
        {
            internal News(ReadOnlyArray<StorePurchase> purchases) => Purchased = purchases;

            public ReadOnlyArray<StorePurchase> Purchased { get; }
        }

        /// <summary>The window did not sell the product, which is the player's already.</summary>
        public sealed class TheirsAlready : GooglePlayAnswer
        {
            internal TheirsAlready()
            {
            }
        }

        /// <summary>The window closed, or did not open, and the player has not bought anything.</summary>
        public sealed class Closed : GooglePlayAnswer
        {
            internal Closed()
            {
            }
        }
    }
}
