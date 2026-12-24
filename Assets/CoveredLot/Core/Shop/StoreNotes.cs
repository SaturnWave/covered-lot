using System;
using System.Collections.Generic;
using System.Linq;
using PuzzleCore;
using SharedClient;

namespace CoveredLot.Core.Shop
{
    /// <summary>
    /// What the phone notes of its dealings with the store: the purchases it handed to the player last, so that none is handed
    /// out twice however often the store tells of it, and since when a product of theirs that lasts has been missing from the
    /// store's answers. Immutable.
    /// </summary>
    public sealed class StoreNotes
    {
        /// <summary>
        /// How many of the purchases handed out are noted. The store tells of one again only until it has heard that the player
        /// has it, which is long before so many more are bought.
        /// </summary>
        public const int MostHandedOut = 20;

        internal StoreNotes(ReadOnlyArray<PurchaseId> handedOut, Option<UtcInstant> starterPackMissingSince, Option<UtcInstant> removeAdsMissingSince)
        {
            if (handedOut.Count > MostHandedOut || handedOut.Distinct().Count() != handedOut.Count)
            {
                throw new ArgumentException("The last purchases handed out are noted, each once.", nameof(handedOut));
            }

            HandedOut = handedOut;
            StarterPackMissingSince = starterPackMissingSince;
            RemoveAdsMissingSince = removeAdsMissingSince;
        }

        /// <summary>The notes of a player who has bought nothing.</summary>
        public static StoreNotes None { get; } = new(ReadOnlyArray.Empty<PurchaseId>(), Option.None<UtcInstant>(), Option.None<UtcInstant>());

        /// <summary>The purchases handed to the player on this phone, the latest last.</summary>
        public ReadOnlyArray<PurchaseId> HandedOut { get; }

        /// <summary>Since when the store's answers have lacked the starter pack, which is the player's; None while they have it.</summary>
        public Option<UtcInstant> StarterPackMissingSince { get; }

        /// <summary>The same for Remove Ads.</summary>
        public Option<UtcInstant> RemoveAdsMissingSince { get; }

        internal bool HasHandedOut(PurchaseId purchase) => HandedOut.Contains(purchase);

        /// <summary>The player has been handed what they paid for. The store has the purchase, so what it was for is not missing there.</summary>
        internal StoreNotes WithHandedOut(StorePurchase purchase)
        {
            IEnumerable<PurchaseId> latest = HandedOut.Append(purchase.Id).Skip(Math.Max(0, HandedOut.Count + 1 - MostHandedOut));
            var notes = new StoreNotes(ReadOnlyArray.CopyOf(latest.ToList()), StarterPackMissingSince, RemoveAdsMissingSince);
            return StoreProducts.Lasting.Contains(purchase.Product) ? notes.WithoutMissing(purchase.Product) : notes;
        }

        internal Option<UtcInstant> MissingSince(StoreProduct lasting) => lasting switch
        {
            StoreProduct.StarterPack => StarterPackMissingSince,
            StoreProduct.RemoveAds => RemoveAdsMissingSince,
            _ => throw NoLastingProduct(lasting),
        };

        /// <summary>The store's answers lack the product from this moment on.</summary>
        internal StoreNotes WithMissing(StoreProduct lasting, UtcInstant since) => With(lasting, Option.Some(since));

        /// <summary>The store's answer has the product, or it is not the player's any more.</summary>
        internal StoreNotes WithoutMissing(StoreProduct lasting) => With(lasting, Option.None<UtcInstant>());

        private StoreNotes With(StoreProduct lasting, Option<UtcInstant> missingSince) => lasting switch
        {
            StoreProduct.StarterPack => new StoreNotes(HandedOut, missingSince, RemoveAdsMissingSince),
            StoreProduct.RemoveAds => new StoreNotes(HandedOut, StarterPackMissingSince, missingSince),
            _ => throw NoLastingProduct(lasting),
        };

        private static ArgumentOutOfRangeException NoLastingProduct(StoreProduct product) =>
            new(nameof(product), product, "Only a product that lasts can be missing from the store.");
    }
}
