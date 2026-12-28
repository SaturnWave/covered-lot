using CoveredLot.Core.Languages;
using PuzzleCore;

namespace CoveredLot.Core
{
    /// <summary>
    /// The fail card's words with its rescues, as drawn and approved (Q234; docs/design-q198/pick/notes-fail.md), and the
    /// pretend ads'. Each rescue says under what conditions it stands there: it can still win.
    /// </summary>
    public static partial class Copy
    {
        /// <summary>The slip that stands for an ad until the game has an ad network's (TestAds), and its plate.</summary>
        public const string TestAdHeading = "TEST AD";

        public const string TestAdStart = "An ad would";

        public const string TestAdEnd = "play here.";

        public const string TestAdWhy = "A test build has no real ads.";

        /// <summary>What it says of an ad that the player chose for its reward, and what once the ad has played that long.</summary>
        public const string TestAdBeforeTheReward = "Its reward comes after 5 seconds.";

        public const string TestAdReward = "The reward is yours.";

        public const string CloseWord = "CLOSE";

        /// <summary>The fail card's first choice, the level again, and what every choice costs that costs nothing.</summary>
        internal static string RetryWord => Say("RETRY");

        internal static string FreeWord => Say("FREE");

        /// <summary>One more bay, on the floor of the bay itself: "+1" over "BAY".</summary>
        internal const string OneMore = "+1";

        internal static string BayWord => Say("BAY");

        /// <summary>What an ad brings when it brings the spare bay.</summary>
        internal static string OneMoreBay => Say("+1 BAY");

        /// <summary>The rewind, on the piece that backs out of its bay; an ad that brings one says so too.</summary>
        internal static string RewindWord => Say("REWIND");

        /// <summary>Over the rewind's lengths.</summary>
        internal static string MovesBack => Say("MOVES BACK");

        /// <summary>The ad's board, in two lines.</summary>
        internal static ReadOnlyArray<string> WatchAnAdLines => SayLines("WATCH\nAN AD");

        /// <summary>Why the rescues stand on the card.</summary>
        internal static string BayOrRewindWins => Say("One more bay or a rewind can still win.");

        internal static string BayWins => Say("One more bay can still win.");

        /// <summary>
        /// Why the rewind stands on the card alone: "A rewind of up to 3 moves can still win.", the longest the attempt allows at
        /// the fail (Q129).
        /// </summary>
        internal static string RewindWins(MoveCount limit) => ARewindWins.For(limit.Value, Number(limit.Value));

        /// <summary>Going back so many moves leaves a way to win.</summary>
        private static CountedText ARewindWins => SayCounted("A rewind of 1 move can still win.", "A rewind of up to {0} moves can still win.");

        /// <summary>A rewind length's plate: "2", for two moves back.</summary>
        internal static string RewindLength(MoveCount moves) => Number(moves.Value);
    }
}
