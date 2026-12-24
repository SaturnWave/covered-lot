using CoveredLot.Core.Languages;
using CoveredLot.Core.Lives;
using PuzzleCore;

namespace CoveredLot.Core
{
    /// <summary>The words about the player's lives (Q102, Q104), as the design the user picked has them (Q229, docs/design-q198/STATES-Q228.md, 2.1).</summary>
    public static partial class Copy
    {
        /// <summary>The card while the player holds no life: over the minutes until the next is back, and beside them.</summary>
        public static string NextLifeIn => Say("NEXT LIFE IN");

        public static string MinutesUnit => Say("MIN");

        /// <summary>Under the strip of lives, in the parts a large window prints as lines: when lives come back, and what needs none.</summary>
        internal static ReadOnlyArray<string> OneComesBackLines => LinesOf(Filled(OneComesBack, Number(LifeCounter.RefillSeconds / 60)));

        /// <summary>{0} is a number of minutes, 30.</summary>
        private static string OneComesBack => Say("One comes back\nevery {0} minutes.");

        internal static ReadOnlyArray<string> NeedNoLifeLines => SayLines("Passed levels and the\nDaily Lot need no life.");

        /// <summary>The plate that plays the ad for a life.</summary>
        public static string WatchForALife => Say("WATCH AN AD: +1 LIFE");

        /// <summary>The card once a life is back: over the lives held, and beside them.</summary>
        public static string LivesYouHave => Say("YOU HAVE");

        internal static string LivesUnit(int lives) => LivesAfterACount.For(lives);

        /// <summary>The word alone, after a number of lives that stands large before it.</summary>
        private static CountedText LivesAfterACount => SayCounted("LIFE", "LIVES");

        public static string WhatTakesALife => Say("Only a failed new level takes one.");

        /// <summary>A number of lives, or of minutes to the next.</summary>
        internal static string LivesNumber(int value) => Number(value);
    }
}
