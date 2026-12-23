using System;
using System.Globalization;
using CoveredLot.Core.Shop;
using PuzzleCore;
using PuzzleMeta;

namespace CoveredLot.Core
{
    /// <summary>
    /// The shop's words (Q107 to Q110), as the design the user picked has them (Q199, docs/design-q198/STATES.md). Where the
    /// design has no words, for a skin the player's gold pays for and for purchases that are restored, they are in its manner.
    /// </summary>
    public static partial class Copy
    {
        /// <summary>The page's title, beside its way back.</summary>
        public const string ShopHeading = "SHOP";

        /// <summary>The starter pack's name, on two lines of its tarp, and under it how often a player can buy it.</summary>
        public const string StarterPackTop = "STARTER";

        public const string StarterPackBottom = "PACK";

        public const string StarterPackOnce = "ONCE PER PLAYER";

        /// <summary>The plate that sells Remove Ads, what it brings, and the tile in its place once it is bought.</summary>
        public const string RemoveAds = "REMOVE ADS";

        public const string RemoveAdsBrings = "No more ads between levels.";

        public const string AdsRemoved = "ADS REMOVED";

        public const string RestorePurchases = "RESTORE PURCHASES";

        /// <summary>Under the skins, and under one that is looked at.</summary>
        public const string SkinsRule = "Skins change how the lot looks, never how it plays.";

        /// <summary>Under the skin the player's lots have, on the plate under another of the player's own, and on the plate of one that gold buys.</summary>
        public const string SkinInUse = "IN USE";

        public const string UseSkin = "USE";

        public const string GetSkin = "GET IT";

        /// <summary>The names of the skins.</summary>
        public const string SkinConcrete = "CONCRETE";

        public const string SkinSlate = "SLATE";

        public const string SkinAsphalt = "ASPHALT";

        public const string SkinSandstone = "SANDSTONE";

        public const string SkinBrick = "BRICK";

        /// <summary>On the tarp over the goods while the player cannot buy for money: three lines, or two where the first two stand side by side.</summary>
        public const string MoneyOffTop = "MONEY";

        public const string MoneyOffMiddle = "PURCHASES";

        public const string MoneyOffBottom = "ARE OFF";

        public const string MoneyOffWhy = "A parent can turn them on in SETTINGS.";

        /// <summary>In the goods' empty place when the store did not answer: two lines, or three on a large window.</summary>
        public const string StoreSilentTop = "The store did";

        public const string StoreSilentBottom = "not answer.";

        public const string StoreSilentFirst = "The store";

        public const string StoreSilentSecond = "did not";

        public const string StoreSilentThird = "answer.";

        /// <summary>What came of restoring the purchases: they are back, or none was missing.</summary>
        public const string RestoredTop = "Your purchases";

        public const string RestoredBottom = "are back.";

        public const string NothingMissingTop = "You have all";

        public const string NothingMissingBottom = "your purchases.";

        /// <summary>The slip a development build shows where a phone's store opens its own window, and its plate.</summary>
        public const string TestStoreHeading = "TEST STORE";

        public const string TestStoreTakesNothing = "No money is taken.";

        public const string BuyWord = "BUY";

        /// <summary>What that slip asks: "Buy the starter pack" "for $1.99?"</summary>
        internal static ReadOnlyArray<string> TestStoreAsks(StoreProduct product, StorePrice price) => ReadOnlyArray.Of(
            "Buy " + InASentence(product),
            "for " + price.Text + QuestionMark);

        /// <summary>An amount of gold, its thousands apart: "1,250".</summary>
        internal static string GoldFigure(Gold gold) => InThousands(gold.Value);

        /// <summary>A price in gold: "2,100 GOLD".</summary>
        internal static string GoldPriceTag(Gold price) => GoldFigure(price) + " " + DailyGold;

        /// <summary>What a gold price is in money (K24): "WORTH $6.97".</summary>
        internal static string Worth(string money) => "WORTH " + money;

        /// <summary>What the starter pack holds: "1,200 GOLD AND THE SLATE SKIN".</summary>
        internal static string StarterPackHolds(Gold gold) => GoldPriceTag(gold) + " AND THE " + SkinSlate + " SKIN";

        /// <summary>The gold the player has beside a skin's price: "You have 1,250. 850 more to go.", "You have 2,450. You keep 350."</summary>
        internal static string GoldBeside(Gold have, Gold price)
        {
            int left = have.Value - price.Value;
            string rest = left < 0 ? InThousands(-left) + " more to go."
                : left > 0 ? "You keep " + InThousands(left) + "."
                : "Just enough.";
            return YouHave(have) + " " + rest;
        }

        /// <summary>"You have 350."</summary>
        internal static string YouHave(Gold gold) => "You have " + GoldFigure(gold) + ".";

        internal static string NameOf(LotSkin skin) => skin switch
        {
            LotSkin.Concrete => SkinConcrete,
            LotSkin.Slate => SkinSlate,
            LotSkin.Asphalt => SkinAsphalt,
            LotSkin.Sandstone => SkinSandstone,
            LotSkin.Brick => SkinBrick,
            _ => throw new ArgumentOutOfRangeException(nameof(skin), skin, "The skin has no name."),
        };

        private static string InASentence(StoreProduct product) => product switch
        {
            StoreProduct.StarterPack => "the starter pack",
            StoreProduct.RemoveAds => "Remove Ads",
            _ => GoldFigure(ShopGold.In(product)) + " gold",
        };

        /// <summary>A whole number with its thousands apart: "1,586".</summary>
        private static string InThousands(int value) => value.ToString("#,##0", CultureInfo.InvariantCulture);
    }
}
