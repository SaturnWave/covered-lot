namespace CoveredLot.Core
{
    /// <summary>The words about the player's Insight (Q105, Q124), as the design the user picked has them (Q229, docs/design-q198/STATES-Q228.md, 2.2).</summary>
    public static partial class Copy
    {
        /// <summary>The card that teaches Insight: what it does, and how more of it is earned, which a press on its dull plate says too.</summary>
        public static string LookUnderOneCover => Say("Look under one cover.");

        public static string HowInsightIsEarned => Say("Win covered levels to earn more.");

        /// <summary>The card's plates.</summary>
        public static string TryIt => Say("TRY IT");

        public static string NotNow => Say("NOT NOW");

        /// <summary>What a press on Insight's plate says once it has lifted its cover on the level.</summary>
        public static string OneCoverALevel => Say("One cover a level.");

        /// <summary>The number on the badge of Insight's plate.</summary>
        internal static string InsightCount(int charges) => Number(charges);

        /// <summary>How often the player has Insight, and how many charges they hold: "Once a level. You have 3."</summary>
        internal static string InsightHeld(int charges) => Filled(OnceALevel, Number(charges));

        /// <summary>{0} is how many times more the player can look under a cover.</summary>
        private static string OnceALevel => Say("Once a level. You have {0}.");

        /// <summary>The charges a win earned: "+1".</summary>
        internal static string ChargesWon(int charges) => "+" + Number(charges);
    }
}
