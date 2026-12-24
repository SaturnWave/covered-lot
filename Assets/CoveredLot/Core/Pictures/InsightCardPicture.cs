using CoveredLot.Core.Insights;
using PuzzleCore;

namespace CoveredLot.Core.Pictures
{
    /// <summary>
    /// The card that teaches Insight, once, over the covered level it is due on (Q105, Q124, Q229;
    /// docs/design-q198/pick/insight.html): what Insight does, what the player holds of it, and its two plates.
    /// </summary>
    public sealed class InsightCardPicture
    {
        private InsightCardPicture(int charges) => Lines = ReadOnlyArray.Of(Copy.InsightHeld(charges), Copy.HowInsightIsEarned);

        /// <summary>The card for the charges that the teaching gives.</summary>
        public static InsightCardPicture WhenTaught { get; } = new(InsightStock.WhenTaught.Charges);

        /// <summary>The red line at the top: "INSIGHT".</summary>
        public string Heading { get; } = Copy.InsightCaption;

        /// <summary>The large sentence: "Look under one cover."</summary>
        public string Sentence { get; } = Copy.LookUnderOneCover;

        /// <summary>The two smaller sentences, the first the heavier one: "Once a level. You have 3."</summary>
        public ReadOnlyArray<string> Lines { get; }

        /// <summary>TRY IT, the main one, and NOT NOW.</summary>
        public ReadOnlyArray<SlipPlate> Plates { get; } = ReadOnlyArray.Of(
            new SlipPlate(SlipAct.LiftACover, SlipPlateLook.Main, Copy.TryIt),
            new SlipPlate(SlipAct.Back, SlipPlateLook.Plain, Copy.NotNow));
    }
}
