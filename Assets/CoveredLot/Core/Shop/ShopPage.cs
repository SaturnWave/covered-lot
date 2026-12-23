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

    /// <summary>The shop as the player finds it: their gold, what costs money, and the skins.</summary>
    public sealed class ShopPage
    {
        internal ShopPage(Gold gold, MoneyGoods moneyGoods, StarterPackOffer starterPack, bool adsRemoved, ReadOnlyArray<ShopSkin> skins)
        {
            Gold = gold;
            MoneyGoods = moneyGoods;
            StarterPack = starterPack;
            AdsRemoved = adsRemoved;
            Skins = skins;
        }

        public Gold Gold { get; }

        public MoneyGoods MoneyGoods { get; }

        public StarterPackOffer StarterPack { get; }

        /// <summary>Whether no ads play between the levels any more, so that Remove Ads is not sold again.</summary>
        public bool AdsRemoved { get; }

        /// <summary>The skins in the shop's order: the player's own and those that gold buys. The starter pack's is not among them until the pack is the player's.</summary>
        public ReadOnlyArray<ShopSkin> Skins { get; }

        /// <summary>How the skin stands with the player; None for one that is not in the shop.</summary>
        public Option<SkinHold> HoldOf(LotSkin skin)
        {
            foreach (ShopSkin one in Skins)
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
