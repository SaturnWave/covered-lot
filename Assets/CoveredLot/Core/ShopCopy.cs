using System;
using System.Globalization;
using CoveredLot.Core.Daily;
using CoveredLot.Core.Languages;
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
        public static string ShopHeading => Say("SHOP");

        /// <summary>The starter pack's name, on two lines of its tarp, and under it how often a player can buy it.</summary>
        internal static ReadOnlyArray<string> StarterPackLines => SayLines("STARTER\nPACK");

        public static string StarterPackOnce => Say("ONCE PER PLAYER");

        /// <summary>The plate that sells Remove Ads, what it brings, and the tile in its place once it is bought.</summary>
        public static string RemoveAds => Say("REMOVE ADS");

        public static string RemoveAdsBrings => Say("No more ads between levels.");

        public static string AdsRemoved => Say("ADS REMOVED");

        public static string RestorePurchases => Say("RESTORE PURCHASES");

        /// <summary>Under the skins, and under one that is looked at.</summary>
        public static string SkinsRule => Say("Skins change how the lot looks, never how it plays.");

        /// <summary>Under the skin the player's lots have, on the plate under another of the player's own, and on the plate of one that gold buys.</summary>
        public static string SkinInUse => Say("IN USE");

        public static string UseSkin => Say("USE");

        public static string GetSkin => Say("GET IT");

        /// <summary>The names of the skins.</summary>
        public static string SkinConcrete => Say("CONCRETE");

        public static string SkinSlate => Say("SLATE");

        public static string SkinAsphalt => Say("ASPHALT");

        public static string SkinSandstone => Say("SANDSTONE");

        public static string SkinBrick => Say("BRICK");

        public static string SkinCobble => Say("COBBLE");

        public static string SkinTimber => Say("TIMBER");

        public static string SkinMarble => Say("MARBLE");

        public static string SkinBrass => Say("BRASS");

        /// <summary>The stamp on the stub of a ground of the player's, over the days it took (Q103, docs/design-q198/STATES-Q228.md, 2.4).</summary>
        public static string GroundEarned => Say("EARNED");

        /// <summary>The plate that puts a ground in use, on its page and on the card that gives it.</summary>
        public static string UseGround => Say("USE IT");

        /// <summary>On that card: the ground stays the player's whatever becomes of their days.</summary>
        public static string GroundIsTheirs => Say("It is yours for good.");

        /// <summary>On the tarp over the goods while the player cannot buy for money: three lines, or two where the first two stand side by side.</summary>
        internal static ReadOnlyArray<string> MoneyOffInThree => SayLines("MONEY\nPURCHASES\nARE OFF");

        internal static ReadOnlyArray<string> MoneyOffInTwo => SayLines("MONEY PURCHASES\nARE OFF");

        public static string MoneyOffWhy => Say("A parent can turn them on in SETTINGS.");

        /// <summary>In the goods' empty place when the store did not answer: two lines, or three on a large window.</summary>
        internal static ReadOnlyArray<string> StoreSilentInTwo => SayLines("The store did\nnot answer.");

        internal static ReadOnlyArray<string> StoreSilentInThree => SayLines("The store\ndid not\nanswer.");

        /// <summary>What came of restoring the purchases: they are back, or none was missing.</summary>
        internal static ReadOnlyArray<string> RestoredLines => SayLines("Your purchases\nare back.");

        internal static ReadOnlyArray<string> NothingMissingLines => SayLines("You have all\nyour purchases.");

        /// <summary>After the player has chosen at the store to pay later: what the slip is headed, and its two lines.</summary>
        public static string NotPaidYet => Say("NOT PAID YET");

        internal static ReadOnlyArray<string> PaidLaterLines => SayLines("It is yours\nonce it is paid.");

        /// <summary>The slip a development build shows where a phone's store opens its own window, and its plate.</summary>
        public const string TestStoreHeading = "TEST STORE";

        public const string TestStoreTakesNothing = "No money is taken.";

        public const string BuyWord = "BUY";

        /// <summary>What that slip asks: "Buy the starter pack" "for $1.99?"</summary>
        internal static ReadOnlyArray<string> TestStoreAsks(StoreProduct product, StorePrice price) => ReadOnlyArray.Of(
            "Buy " + InASentence(product),
            "for " + price.Text + "?");

        /// <summary>An amount of gold, its thousands apart: "1,250".</summary>
        internal static string GoldFigure(Gold gold) => InThousands(gold.Value);

        /// <summary>A price in gold: "2,100 GOLD".</summary>
        internal static string GoldPriceTag(Gold price) => Filled(SoMuchGold, GoldFigure(price));

        /// <summary>An amount of gold with its word, in capitals: a price, or what a prize pays.</summary>
        private static string SoMuchGold => Say("{0} GOLD");

        /// <summary>What a gold price is in money (K24): "WORTH $6.97".</summary>
        internal static string Worth(string money) => Filled(WorthInMoney, money);

        /// <summary>{0} is an amount of real money, as the store writes it.</summary>
        private static string WorthInMoney => Say("WORTH {0}");

        /// <summary>What the starter pack holds: "1,200 GOLD AND THE SLATE SKIN".</summary>
        internal static string StarterPackHolds(Gold gold) => Filled(GoldAndTheSlateSkin, GoldFigure(gold));

        /// <summary>It names the skin <see cref="SkinSlate"/>.</summary>
        private static string GoldAndTheSlateSkin => Say("{0} GOLD AND THE SLATE SKIN");

        /// <summary>The gold the player has beside a skin's price: "You have 1,250. 850 more to go.", "You have 2,450. You keep 350."</summary>
        internal static string GoldBeside(Gold have, Gold price)
        {
            int left = have.Value - price.Value;
            string rest = left < 0 ? Filled(GoldToGo, InThousands(-left))
                : left > 0 ? Filled(GoldKept, InThousands(left))
                : JustEnoughGold;
            return InOneLine(ReadOnlyArray.Of(YouHave(have), rest));
        }

        /// <summary>The gold still missing to a skin's price.</summary>
        private static string GoldToGo => Say("{0} more to go.");

        /// <summary>The gold left after a skin is paid.</summary>
        private static string GoldKept => Say("You keep {0}.");

        /// <summary>The player has exactly a skin's price.</summary>
        private static string JustEnoughGold => Say("Just enough.");

        /// <summary>"You have 350."</summary>
        internal static string YouHave(Gold gold) => Filled(GoldYouHave, GoldFigure(gold));

        /// <summary>{0} is the player's gold.</summary>
        private static string GoldYouHave => Say("You have {0}.");

        /// <summary>When the Daily Lot gives a ground, under its name in the shop: "AT 30 DAYS".</summary>
        internal static string GroundAt(DailyReward reward) => Filled(GroundAtDays, Number(reward.DaysSolved));

        /// <summary>How many days solved, 7 or more, give the skin.</summary>
        private static string GroundAtDays => Say("AT {0} DAYS");

        /// <summary>The same on the ground's own page: "AT 30 DAYS SOLVED".</summary>
        internal static string GroundAtSolved(DailyReward reward) => Filled(GroundAtDaysSolved, Number(reward.DaysSolved));

        private static string GroundAtDaysSolved => Say("AT {0} DAYS SOLVED");

        /// <summary>The days the player has beside those a ground takes: "You have 23.", and how many are left: "7 more to go."</summary>
        internal static string DaysYouHave(int days) => Filled(DaysSolvedSoFar, InThousands(days));

        /// <summary>{0} is a number of days solved.</summary>
        private static string DaysSolvedSoFar => Say("You have {0}.");

        internal static string DaysToGo(int left) => DaysMissing.For(left, InThousands(left));

        /// <summary>The days still missing to a skin that solved days give.</summary>
        private static CountedText DaysMissing => SayCounted("{0} more to go.", "{0} more to go.");

        /// <summary>The gold that comes with a ground: "+300 GOLD".</summary>
        internal static string GoldGiven(Gold gold) => "+" + GoldPriceTag(gold);

        /// <summary>The plate that leaves the lots as they are: "KEEP CONCRETE".</summary>
        internal static string KeepSkin(LotSkin inUse) => Filled(KeepTheSkin, NameOf(inUse));

        /// <summary>{0} is the name of the skin the player's lots have.</summary>
        private static string KeepTheSkin => Say("KEEP {0}");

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
        private static string InThousands(int value) =>
            value.ToString("#,##0", CultureInfo.InvariantCulture).Replace(",", LanguageRules.BetweenThousands(Language), StringComparison.Ordinal);
    }
}
