using System;
using System.Linq;
using CoveredLot.Core.Daily;
using PuzzleClient;
using PuzzleCore;

namespace CoveredLot.Core.Shop
{
    /// <summary>
    /// What the phone keeps of the shop: the skins the player got for gold, the grounds the Daily Lot gave them, the one their
    /// lots have, the starter pack, and what they have spent, which may have removed the ads. The gold is in the save.
    /// Immutable; the desk turns it over (<see cref="ShopDesk"/>), and <see cref="ShopBookJson"/> writes it.
    /// </summary>
    public sealed class ShopBook
    {
        internal ShopBook(
            ReadOnlyArray<LotSkin> bought, ReadOnlyArray<LotSkin> earned, Option<LotSkin> prize, LotSkin inUse, StarterPackMark starterPack, Spending spending)
        {
            if (bought.Any(skin => !ShopGold.IsForGold(skin)) || bought.Distinct().Count() != bought.Count)
            {
                throw new ArgumentException("The skins bought are ones that gold buys, each once.", nameof(bought));
            }

            if (earned.Any(skin => !DailyReward.Of(skin).HasValue) || earned.Distinct().Count() != earned.Count)
            {
                throw new ArgumentException("The grounds earned are ones the Daily Lot gives, each once.", nameof(earned));
            }

            if (prize.TryGet(out LotSkin given) && !earned.Contains(given))
            {
                throw new ArgumentException("The prize is a ground the player has earned.", nameof(prize));
            }

            Bought = bought;
            Earned = earned;
            Prize = prize;
            StarterPack = starterPack;
            Spending = spending;
            InUse = Has(inUse) ? inUse : throw new ArgumentException("The lots have a skin that is the player's.", nameof(inUse));
        }

        /// <summary>A player's who has not been to the shop.</summary>
        public static ShopBook Empty { get; } = new(
            ReadOnlyArray.Empty<LotSkin>(), ReadOnlyArray.Empty<LotSkin>(), Option.None<LotSkin>(), LotSkin.Concrete, StarterPackMark.NotSeen, Spending.None);

        /// <summary>The skins got for gold, in the order they were.</summary>
        public ReadOnlyArray<LotSkin> Bought { get; }

        /// <summary>The Daily Lot's grounds that are the player's, in the order they came. They stay theirs whatever becomes of the days (Q103).</summary>
        public ReadOnlyArray<LotSkin> Earned { get; }

        /// <summary>The one of them that the player has just earned and has not been shown yet; None while there is none.</summary>
        public Option<LotSkin> Prize { get; }

        /// <summary>The skin the player's lots have.</summary>
        public LotSkin InUse { get; }

        public StarterPackMark StarterPack { get; }

        /// <summary>What the player has paid for with money.</summary>
        public Spending Spending { get; }

        /// <summary>Whether no ad comes between the levels any more: Remove Ads is the player's, or they have spent its price (Q125).</summary>
        public bool AdsRemoved => Spending.Ads != AdEntitlement.Standard;

        /// <summary>Whether the skin is the player's: every player's own, one they got or earned, or the starter pack's with the pack.</summary>
        public bool Has(LotSkin skin) => skin switch
        {
            LotSkin.Concrete => true,
            LotSkin.Slate => StarterPack == StarterPackMark.Bought,
            _ => Bought.Contains(skin) || Earned.Contains(skin),
        };

        internal ShopBook WithSkin(LotSkin skin) => new(ReadOnlyArray.CopyOf(Bought.Append(skin).ToList()), Earned, Prize, InUse, StarterPack, Spending);

        internal ShopBook WithGround(LotSkin ground) => new(Bought, ReadOnlyArray.CopyOf(Earned.Append(ground).ToList()), Prize, InUse, StarterPack, Spending);

        internal ShopBook WithPrize(Option<LotSkin> prize) => new(Bought, Earned, prize, InUse, StarterPack, Spending);

        internal ShopBook WithInUse(LotSkin skin) => new(Bought, Earned, Prize, skin, StarterPack, Spending);

        internal ShopBook WithStarterPack(StarterPackMark mark) => new(Bought, Earned, Prize, InUse, mark, Spending);

        internal ShopBook WithSpending(Spending spending) => new(Bought, Earned, Prize, InUse, StarterPack, spending);
    }
}
