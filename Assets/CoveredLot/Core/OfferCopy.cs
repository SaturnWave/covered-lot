using PuzzleCore;
using PuzzleMeta;

namespace CoveredLot.Core
{
    /// <summary>
    /// The fail screen's words (P12 item 5): its options, their prices in test gold, the rewind's line, the player's gold and
    /// the simulated rewarded ad. The user's design shows no fail screen with offers, so these are plain words for the
    /// greybox; the user decides the final ones in P15, item 0 (Q128).
    /// </summary>
    public static partial class Copy
    {
        /// <summary>What the simulated ad's card shows above its countdown.</summary>
        public const string AdHeading = "Ad";

        /// <summary>The simulated ad's line: the greybox plays no ad (no ads SDK), only this card for a few seconds.</summary>
        public const string AdLine = "A rewarded ad would play here.";

        /// <summary>The slip a development build shows in place of an ad between two levels, and its plate.</summary>
        public const string TestAdHeading = "TEST AD";

        public const string TestAdStart = "An ad would";

        public const string TestAdEnd = "play here.";

        public const string TestAdWhy = "A test build has no real ads.";

        public const string CloseWord = "CLOSE";

        /// <summary>The spare bay, the fail screen's first option.</summary>
        internal const string SpareOffer = "+1 bay";

        /// <summary>The rewind, the fail screen's second option.</summary>
        internal const string RewindOffer = "Rewind";

        /// <summary>The rewarded ad's option, when it grants the spare.</summary>
        internal const string AdForSpareOffer = "Watch an ad: +1 bay";

        /// <summary>The rewarded ad's option, when it grants a rewind.</summary>
        internal const string AdForRewindOffer = "Watch an ad: rewind";

        /// <summary>The onboarding's spare bay, which costs nothing (P10).</summary>
        internal const string FreeSpareOffer = "+1 bay, free";

        /// <summary>What a gold option shows when the player's gold is short of its price.</summary>
        internal const string NotEnoughGold = "Not enough gold";

        /// <summary>The seconds the simulated ad's card counts down: "5".</summary>
        public static string AdCountdown(int seconds) => Number(seconds);

        /// <summary>A gold option's price: "150 gold".</summary>
        internal static string GoldPrice(Gold price) => Number(price.Value) + " gold";

        /// <summary>The player's test gold under the fail screen's options: "Your gold: 230".</summary>
        internal static string GoldLine(Gold balance) => "Your gold: " + Number(balance.Value);

        /// <summary>
        /// The rewind's line (Q129): "Up to 3 moves", the longest rewind the attempt allows at the fail, so the line stays
        /// true when a cover lifted fewer than five moves ago; "Up to 1 move" for one.
        /// </summary>
        internal static string RewindLine(MoveCount limit) =>
            limit.Value == 1 ? "Up to 1 move" : "Up to " + Number(limit.Value) + " moves";

        /// <summary>A rewind length's button in the picker: "2", for two moves back.</summary>
        internal static string RewindLength(MoveCount moves) => Number(moves.Value);
    }
}
