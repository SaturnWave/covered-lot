namespace CoveredLot.Core
{
    /// <summary>
    /// The leave card's words (P12 item 6): its heading, the line that tells a tester what giving up does, and the button
    /// that gives the level up; its other buttons are Back and Home (Levels for the owner). The user's design shows no
    /// such card, so these are plain words for the greybox; the user decides the final ones in P15, item 0 (Q128).
    /// </summary>
    public static partial class Copy
    {
        /// <summary>The leave card's heading, which Home shows over a level the player can still give up.</summary>
        public const string LeaveHeading = "Leave the level?";

        /// <summary>
        /// The leave card's line for a tester, who plays the levels in order: giving up opens the next level (Q88), and
        /// leaving keeps this one next.
        /// </summary>
        public const string GiveUpLine = "Give up and go on to the next level. Home keeps this level for later.";

        /// <summary>The leave card's button that gives the level up: the attempt ends as a concede.</summary>
        public const string GiveUp = "Give up";
    }
}
