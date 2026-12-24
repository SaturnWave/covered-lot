using System.Collections.Generic;
using System.Linq;
using PuzzleCore;
using PuzzleMeta;

namespace CoveredLot.Core.Shop
{
    /// <summary>A skin as the shop has it for the player.</summary>
    public sealed class ShopSkin
    {
        internal ShopSkin(LotSkin skin, SkinHold hold)
        {
            Skin = skin;
            Hold = hold;
        }

        public LotSkin Skin { get; }

        public SkinHold Hold { get; }
    }

    /// <summary>The Daily Lot's grounds as the shop shows them (Q103): the player's, and those that more days solved will give.</summary>
    public sealed class ShopGrounds
    {
        internal ShopGrounds(int daysSolved, ReadOnlyArray<ShopSkin> all)
        {
            DaysSolved = daysSolved;
            All = all;
        }

        /// <summary>How many days the player has solved.</summary>
        public int DaysSolved { get; }

        /// <summary>From the one for the fewest days to the one for the most.</summary>
        public ReadOnlyArray<ShopSkin> All { get; }

        /// <summary>How one of them stands with the player.</summary>
        internal SkinHold HoldOf(LotSkin ground) => All.Single(one => one.Skin == ground).Hold;
    }

    /// <summary>The shop as the player finds it: their gold, what costs money, the skins, and the Daily Lot's grounds.</summary>
    public sealed class ShopPage
    {
        internal ShopPage(
            Gold gold, MoneyGoods moneyGoods, StarterPackOffer starterPack, bool adsRemoved, ReadOnlyArray<ShopSkin> skins, Option<ShopGrounds> grounds)
        {
            Gold = gold;
            MoneyGoods = moneyGoods;
            StarterPack = starterPack;
            AdsRemoved = adsRemoved;
            Skins = skins;
            Grounds = grounds;
        }

        public Gold Gold { get; }

        public MoneyGoods MoneyGoods { get; }

        public StarterPackOffer StarterPack { get; }

        /// <summary>Whether no ads play between the levels any more, so that Remove Ads is not sold: it is the player's, or they have spent its price (Q125).</summary>
        public bool AdsRemoved { get; }

        /// <summary>The skins in the shop's order: the player's own and those that gold buys. The starter pack's is not among them until the pack is the player's.</summary>
        public ReadOnlyArray<ShopSkin> Skins { get; }

        /// <summary>None while the Daily Lot is not open to the player.</summary>
        public Option<ShopGrounds> Grounds { get; }

        private IEnumerable<ShopSkin> Everything => Grounds.TryGet(out ShopGrounds? grounds) ? Skins.Concat(grounds.All) : Skins;

        /// <summary>How the skin stands with the player; None for one that is not in the shop.</summary>
        public Option<SkinHold> HoldOf(LotSkin skin)
        {
            foreach (ShopSkin one in Everything)
            {
                if (one.Skin == skin)
                {
                    return Option.Some(one.Hold);
                }
            }

            return Option.None<SkinHold>();
        }

        /// <summary>Whether the player's gold pays for a skin.</summary>
        public bool CanPayForASkin => Gold.Value >= ShopGold.SkinPrice.Value;

        /// <summary>Whether the player can buy the product for money: the store has given its prices, and it is not theirs for good already.</summary>
        public bool Sells(StoreProduct product) => MoneyGoods is MoneyGoods.OnSale && product switch
        {
            StoreProduct.StarterPack => StarterPack != StarterPackOffer.None,
            StoreProduct.RemoveAds => !AdsRemoved,
            _ => true,
        };
    }
}
