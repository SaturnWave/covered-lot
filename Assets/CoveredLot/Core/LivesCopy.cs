using CoveredLot.Core.Lives;

namespace CoveredLot.Core
{
    /// <summary>The words about the player's lives (Q102, Q104), as the design the user picked has them (Q229, docs/design-q198/STATES-Q228.md, 2.1).</summary>
    public static partial class Copy
    {
        /// <summary>The card while the player holds no life: over the minutes until the next is back, and beside them.</summary>
        public const string NextLifeIn = "NEXT LIFE IN";

        public const string MinutesUnit = "MIN";

        /// <summary>Under the strip of lives, in the parts a large window prints as lines: when lives come back, and what needs none.</summary>
        public const string OneComesBack = "One comes back";

        public const string NeedNoLifeStart = "Passed levels and the";

        public const string NeedNoLifeEnd = "Daily Lot need no life.";

        /// <summary>The plate that plays the ad for a life.</summary>
        public const string WatchForALife = "WATCH AN AD: +1 LIFE";

        /// <summary>The card once a life is back: over the lives held, and beside them.</summary>
        public const string LivesYouHave = "YOU HAVE";

        public const string LifeUnit = "LIFE";

        public const string LivesUnit = "LIVES";

        public const string WhatTakesALife = "Only a failed new level takes one.";

        /// <summary>The second half of <see cref="OneComesBack"/>: "every 30 minutes."</summary>
        internal static string EverySoManyMinutes => "every " + Number(LifeCounter.RefillSeconds / 60) + " minutes.";

        /// <summary>A number of lives, or of minutes to the next.</summary>
        internal static string LivesNumber(int value) => Number(value);
    }
}
