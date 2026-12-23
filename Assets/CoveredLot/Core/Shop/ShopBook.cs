using System;
using System.Linq;
using PuzzleCore;

namespace CoveredLot.Core.Shop
{
    /// <summary>
    /// What the phone keeps of the shop: the skins the player got for gold, the one their lots have, the starter pack, and
    /// whether the ads are removed. The gold is in the save. Immutable; the desk turns it over (<see cref="ShopDesk"/>), and
    /// <see cref="ShopBookJson"/> writes it.
    /// </summary>
    public sealed class ShopBook
    {
        internal ShopBook(ReadOnlyArray<LotSkin> bought, LotSkin inUse, StarterPackMark starterPack, bool adsRemoved)
        {
            if (bought.Any(skin => !ShopGold.IsForGold(skin)) || bought.Distinct().Count() != bought.Count)
            {
                throw new ArgumentException("The skins bought are ones that gold buys, each once.", nameof(bought));
            }

            Bought = bought;
            StarterPack = starterPack;
            AdsRemoved = adsRemoved;
            InUse = Has(inUse) ? inUse : throw new ArgumentException("The lots have a skin that is the player's.", nameof(inUse));
        }

        /// <summary>A player's who has not been to the shop.</summary>
        public static ShopBook Empty { get; } = new(ReadOnlyArray.Empty<LotSkin>(), LotSkin.Concrete, StarterPackMark.NotSeen, adsRemoved: false);

        /// <summary>The skins got for gold, in the order they were.</summary>
        public ReadOnlyArray<LotSkin> Bought { get; }

        /// <summary>The skin the player's lots have.</summary>
        public LotSkin InUse { get; }

        public StarterPackMark StarterPack { get; }

        public bool AdsRemoved { get; }

        /// <summary>Whether the skin is the player's: every player's own, one they got, or the starter pack's with the pack.</summary>
        public bool Has(LotSkin skin) => skin switch
        {
            LotSkin.Concrete => true,
            LotSkin.Slate => StarterPack == StarterPackMark.Bought,
            _ => Bought.Contains(skin),
        };

        internal ShopBook WithSkin(LotSkin skin) => new(ReadOnlyArray.CopyOf(Bought.Append(skin).ToList()), InUse, StarterPack, AdsRemoved);

        internal ShopBook WithInUse(LotSkin skin) => new(Bought, skin, StarterPack, AdsRemoved);

        internal ShopBook WithStarterPack(StarterPackMark mark) => new(Bought, InUse, mark, AdsRemoved);

        internal ShopBook WithAdsRemoved() => new(Bought, InUse, StarterPack, adsRemoved: true);
    }
}
