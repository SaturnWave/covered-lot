using System;
using System.Globalization;
using CoveredLot.Core.Daily;
using CoveredLot.Core.Shop;
using PuzzleCore;
using PuzzleMeta;

namespace CoveredLot.Core
{
    /// <summary>
    /// The shop's words (Q107 to Q110), as the design the user picked has them (Q199, docs/design-q198/STATES.md). Where the
    /// design has no words, for a skin the player's gold pays for and for purchases that are restored or paid later, they are in
    /// its manner.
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

        public const string SkinCobble = "COBBLE";

        public const string SkinTimber = "TIMBER";

        public const string SkinMarble = "MARBLE";

        public const string SkinBrass = "BRASS";

        /// <summary>The stamp on the stub of a ground of the player's, over the days it took (Q103, docs/design-q198/STATES-Q228.md, 2.4).</summary>
        public const string GroundEarned = "EARNED";

        /// <summary>The plate that puts a ground in use, on its page and on the card that gives it.</summary>
        public const string UseGround = "USE IT";

        /// <summary>On that card: the ground stays the player's whatever becomes of their days.</summary>
        public const string GroundIsTheirs = "It is yours for good.";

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

        /// <summary>After the player has chosen at the store to pay later: what the slip is headed, and its two lines.</summary>
        public const string NotPaidYet = "NOT PAID YET";

        public const string PaidLaterTop = "It is yours";

        public const string PaidLaterBottom = "once it is paid.";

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
            string rest = left < 0 ? MoreToGo(-left)
                : left > 0 ? "You keep " + InThousands(left) + "."
                : "Just enough.";
            return YouHave(have) + " " + rest;
        }

        /// <summary>"You have 350."</summary>
        internal static string YouHave(Gold gold) => "You have " + GoldFigure(gold) + ".";

        /// <summary>When the Daily Lot gives a ground, under its name in the shop: "AT 30 DAYS".</summary>
        internal static string GroundAt(DailyReward reward) => "AT " + Number(reward.DaysSolved) + " " + DailyDaysSolvedTop;

        /// <summary>The same on the ground's own page: "AT 30 DAYS SOLVED".</summary>
        internal static string GroundAtSolved(DailyReward reward) => GroundAt(reward) + " " + DailyDaysSolvedBottom;

        /// <summary>The days the player has beside those a ground takes: "You have 23.", and how many are left: "7 more to go."</summary>
        internal static string DaysYouHave(int days) => "You have " + InThousands(days) + ".";

        internal static string MoreToGo(int left) => InThousands(left) + " more to go.";

        /// <summary>The gold that comes with a ground: "+300 GOLD".</summary>
        internal static string GoldGiven(Gold gold) => "+" + GoldPriceTag(gold);

        /// <summary>The plate that leaves the lots as they are: "KEEP CONCRETE".</summary>
        internal static string KeepSkin(LotSkin inUse) => "KEEP " + NameOf(inUse);

        internal static string NameOf(LotSkin skin) => skin switch
        {
            LotSkin.Concrete => SkinConcrete,
            LotSkin.Slate => SkinSlate,
            LotSkin.Asphalt => SkinAsphalt,
            LotSkin.Sandstone => SkinSandstone,
            LotSkin.Brick => SkinBrick,
            LotSkin.Cobble => SkinCobble,
            LotSkin.Timber => SkinTimber,
            LotSkin.Marble => SkinMarble,
            LotSkin.Brass => SkinBrass,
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
