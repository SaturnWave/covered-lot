using CoveredLot.Core.Navigation;
using CoveredLot.Core.Session;
using PuzzleCore;

namespace CoveredLot.Core.Pictures
{
    /// <summary>
    /// What a level's win gave the player, on the ticket that lies across the win card (Q229;
    /// docs/design-q198/pick/insight.html, "won"): the gold, and beside it the charge of Insight the win earned, if it did.
    /// </summary>
    public sealed class EarnedPicture
    {
        private EarnedPicture(WonAttempt won)
        {
            Gold = Copy.GoldWon(won.Paid);
            Charge = won.EarnsACharge ? Option.Some(Copy.ChargesWon(1)) : Option.None<string>();
        }

        /// <summary>The gold the win paid: "+35".</summary>
        public string Gold { get; }

        /// <summary>What stands under it: "GOLD".</summary>
        public string GoldWord { get; } = Copy.DailyGold;

        /// <summary>The charge the win earned: "+1". None for a win that earned none.</summary>
        public Option<string> Charge { get; }

        /// <summary>What stands under it: "INSIGHT".</summary>
        public string ChargeWord { get; } = Copy.InsightCaption;

        /// <summary>What the win on screen gave. None while the level is not won, and for a win that pays nothing, which earns no charge either.</summary>
        public static Option<EarnedPicture> Of(Navigator navigator) => navigator.WinOnScreen.TryGet(out WonAttempt? won) && won.Paid.Value > 0
            ? Option.Some(new EarnedPicture(won))
            : Option.None<EarnedPicture>();
    }
}
