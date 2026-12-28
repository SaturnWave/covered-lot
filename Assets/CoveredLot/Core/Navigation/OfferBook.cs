using System;
using CoveredLot.Core.Session;
using CoveredLot.Core.Shop;
using PuzzleClient;
using PuzzleCore;
using PuzzleCore.Play;
using PuzzleCore.Records;
using PuzzleMeta;
using SharedClient;
using SharedClient.Analytics;

namespace CoveredLot.Core.Navigation
{
    /// <summary>
    /// The game session's counts the fail offer reads and moves on, the play log's offer events (P12 item 5, shared §5
    /// and §7), and the fail survey's answer, self_blame, which only a player whose play the book logs is asked (P12
    /// item 8): the Client keeps them, as it keeps the counts whatever the player chose and the log only for a player
    /// who sends. Like the attempt log's, a file it cannot keep fails no button: it is logged as an error and play goes
    /// on.
    /// </summary>
    public interface IOfferBook
    {
        /// <summary>The fail screens shown in this game session; FailOffer opens no fifth.</summary>
        OfferCount FailScreensThisSession { get; }

        /// <summary>The rewarded ads' caps now: the first game's state, the attempt's ads, and the session's and the UTC day's.</summary>
        RewardedAdCapState AdCap(FirstGame firstGame, AdCount thisAttempt);

        /// <summary>A fail screen shows: one more for the session, and offer_shown for each of its paid options, with its price and the gold the player has.</summary>
        void ScreenShown(FailChoices.Screen screen, OfferPrices prices, Gold balance);

        /// <summary>
        /// The fail screen is answered: offer_result for each of its paid options, the one taken accepted, every other
        /// declined, with the prices, the gold and the game session's screens as the screen showed them (a session can end
        /// while a screen waits in the background).
        /// </summary>
        void ScreenAnswered(FailChoices.Screen screen, OfferPrices prices, Gold balance, OfferCount screensThisSession, OfferAnswer answer);

        /// <summary>The player's gold changed by <paramref name="amount"/>, from <paramref name="source"/>, to <paramref name="balance"/>.</summary>
        void GoldChanged(GoldSource source, Gold amount, Gold balance);

        /// <summary>The player has paid for a product of the store's (P15 item 7), told once for each purchase and never for a restored one; the gold it brings is told apart.</summary>
        void Purchased(StoreProduct product);

        /// <summary>A rewarded ad has paid out its grant: one more ad for the session and the UTC day, and ad_rewarded with the caps, this ad counted.</summary>
        void AdWatched(AdGrant grant, FirstGame firstGame, AdCount thisAttempt);

        /// <summary>
        /// An ad has covered the game since <paramref name="at"/>, after this level of the campaign was won: interstitial_shown
        /// (P15 item 7), with the counts that the rules let it come with. The game may hear of it only once it shows again.
        /// </summary>
        void AdShownAfter(LevelId won, InterstitialCapState caps, UtcInstant at);

        /// <summary>Whether the book logs play, as it does for a player who sends play data: only then is the player asked whose fault a fail was (Q121).</summary>
        bool LogsPlay { get; }

        /// <summary>The player said whose fault the fail was (P12 item 8): self_blame, with the rate of fails asked.</summary>
        void FaultTold(SelfBlameAnswer answer, PerMille surveyRate);
    }

    /// <summary>How the player answered a fail screen: the paid option taken, if any, and the rewind's length when it was a rewind.</summary>
    public sealed class OfferAnswer
    {
        private OfferAnswer(Option<PaidOption> taken, MoveCount rewound)
        {
            Taken = taken;
            Rewound = rewound;
        }

        /// <summary>The free retry or leaving: every paid option declined.</summary>
        public static OfferAnswer Declined { get; } = new(Option.None<PaidOption>(), new MoveCount(0));

        public Option<PaidOption> Taken { get; }

        /// <summary>The moves a rewind taken went back; 0 when no rewind was taken.</summary>
        public MoveCount Rewound { get; }

        /// <summary>The spare taken, for gold or for an ad.</summary>
        public static OfferAnswer Spare(PaidOption option) => new(Option.Some(option), new MoveCount(0));

        /// <summary>A rewind of <paramref name="moves"/> taken, for gold or for an ad.</summary>
        public static OfferAnswer Rewind(PaidOption option, MoveCount moves) => new(Option.Some(option), moves);

        /// <summary>What the answer was for one paid option of the screen, in the schema's terms.</summary>
        public OfferChoice ChoiceFor(PaidOption option)
        {
            if (!Taken.TryGet(out PaidOption taken) || taken != option)
            {
                return new OfferChoice.Declined();
            }

            return GrantsRewind(option) ? new OfferChoice.RewindAccepted(Rewound) : new OfferChoice.Accepted();
        }

        /// <summary>Whether the option gives a rewind, for gold or for an ad.</summary>
        public static bool GrantsRewind(PaidOption option) => option switch
        {
            PaidOption.RewindForGold or PaidOption.AdForRewind => true,
            PaidOption.SpareForGold or PaidOption.AdForSpare => false,
            _ => throw new ArgumentOutOfRangeException(nameof(option), option, "Unknown paid option: the set is closed."),
        };
    }

    /// <summary>A book that counts nothing and keeps nothing: a navigator's made with none, and the tests'. Its session has shown no screen and watched no ad.</summary>
    public sealed class NoOfferBook : IOfferBook
    {
        private NoOfferBook()
        {
        }

        public static NoOfferBook Instance { get; } = new NoOfferBook();

        public OfferCount FailScreensThisSession => new OfferCount(0);

        public RewardedAdCapState AdCap(FirstGame firstGame, AdCount thisAttempt) =>
            new RewardedAdCapState(firstGame, thisAttempt, ThisSession: new AdCount(0), ThisUtcDay: new AdCount(0));

        public void ScreenShown(FailChoices.Screen screen, OfferPrices prices, Gold balance)
        {
        }

        public void ScreenAnswered(FailChoices.Screen screen, OfferPrices prices, Gold balance, OfferCount screensThisSession, OfferAnswer answer)
        {
        }

        public void GoldChanged(GoldSource source, Gold amount, Gold balance)
        {
        }

        public void Purchased(StoreProduct product)
        {
        }

        public void AdWatched(AdGrant grant, FirstGame firstGame, AdCount thisAttempt)
        {
        }

        public void AdShownAfter(LevelId won, InterstitialCapState caps, UtcInstant at)
        {
        }

        public bool LogsPlay => false;

        public void FaultTold(SelfBlameAnswer answer, PerMille surveyRate)
        {
        }
    }

    /// <summary>
    /// Who works out a fail screen's facts (P12 item 5): the engine's two solves, which take up to a hundred milliseconds
    /// on a slow phone when they run out of their budgets, so the game runs them away from the main thread while the
    /// fail's motion plays, and hands the facts back on the main thread.
    /// </summary>
    public interface IFailAnalyst
    {
        /// <summary>
        /// Works out the facts of the failed attempt, then calls <paramref name="done"/> with them on the game's main thread;
        /// with None when the analysis broke, so the fail still shows its card.
        /// </summary>
        void Analyse(FailedAttempt failed, Action<Option<OfferFacts>> done);
    }

    /// <summary>An analyst that works the facts out at once and hands them back before it returns: a navigator's made with none, and the tests'.</summary>
    public sealed class AnalystOnTheSpot : IFailAnalyst
    {
        private AnalystOnTheSpot()
        {
        }

        public static AnalystOnTheSpot Instance { get; } = new AnalystOnTheSpot();

        public void Analyse(FailedAttempt failed, Action<Option<OfferFacts>> done) => done(Option.Some(failed.Offer()));
    }
}
