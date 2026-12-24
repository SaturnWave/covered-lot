namespace CoveredLot.Core
{
    /// <summary>The words about the player's Insight (Q105, Q124), as the design the user picked has them (Q229, docs/design-q198/STATES-Q228.md, 2.2).</summary>
    public static partial class Copy
    {
        /// <summary>The card that teaches Insight: what it does, and how more of it is earned, which a press on its dull plate says too.</summary>
        public const string LookUnderOneCover = "Look under one cover.";

        public const string HowInsightIsEarned = "Win covered levels to earn more.";

        /// <summary>The card's plates.</summary>
        public const string TryIt = "TRY IT";

        public const string NotNow = "NOT NOW";

        /// <summary>What a press on Insight's plate says once it has lifted its cover on the level.</summary>
        public const string OneCoverALevel = "One cover a level.";

        /// <summary>The number on the badge of Insight's plate.</summary>
        internal static string InsightCount(int charges) => Number(charges);

        /// <summary>How often the player has Insight, and how many charges they hold: "Once a level. You have 3."</summary>
        internal static string InsightHeld(int charges) => "Once a level. You have " + Number(charges) + ".";

        /// <summary>The charges a win earned: "+1".</summary>
        internal static string ChargesWon(int charges) => "+" + Number(charges);
    }
}
