using System;
using System.Collections.Generic;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Session;
using CoveredLot.Core.Shop;
using CoveredLot.Core.Testing;
using PuzzleClient;
using PuzzleCore;
using PuzzleCore.Play;
using PuzzleCore.Records;
using PuzzleMeta;
using SharedClient;
using SharedClient.Analytics;

namespace CoveredLot.Core.Tests.Support
{
    /// <summary>An analyst that hands back the same facts at once, for every fail.</summary>
    internal sealed class FixedAnalyst : IFailAnalyst
    {
        private readonly OfferFacts _facts;

        public FixedAnalyst(OfferFacts facts) => _facts = facts;

        public void Analyse(FailedAttempt failed, Action<Option<OfferFacts>> done) => done(Option.Some(_facts));
    }

    /// <summary>An analyst that holds the fail until the test hands its facts back, or breaks it, as the game's worker does.</summary>
    internal sealed class LaterAnalyst : IFailAnalyst
    {
        private Action<Option<OfferFacts>>? _done;

        public bool Asked => _done is not null;

        public void Analyse(FailedAttempt failed, Action<Option<OfferFacts>> done) => _done = done;

        public void Finish(OfferFacts facts) => Done(Option.Some(facts));

        /// <summary>The analysis broke: no facts come back.</summary>
        public void Break() => Done(Option.None<OfferFacts>());

        private void Done(Option<OfferFacts> facts) => (_done ?? throw new Xunit.Sdk.XunitException("No fail was analysed."))(facts);
    }

    /// <summary>An attempt log that writes down what the navigator tells it, each session by its entry's title.</summary>
    internal sealed class RecordingAttemptLog : IAttemptLog
    {
        /// <summary>A log with a list of its own.</summary>
        public RecordingAttemptLog()
            : this(new List<string>())
        {
        }

        /// <summary>A log that writes into this list, which a book may share, so that the test reads the two in the order told.</summary>
        public RecordingAttemptLog(List<string> told) => Told = told;

        public List<string> Told { get; }

        /// <summary>The gold each win was told to have paid, in the order told.</summary>
        public List<Gold> Paid { get; } = new();

        public static string Id(GameSession session) => session.Entry.Title.ToString() ?? string.Empty;

        public void Started(GameSession session) => Told.Add("start " + Id(session));

        public void Won(WonAttempt won)
        {
            Told.Add("end " + Id(won.Session) + " won");
            Paid.Add(won.Paid);
        }

        public void Ended(GameSession session, EndedBy endedBy) => Told.Add("end " + Id(session) + " " + EventWords.Of(endedBy));

        public void FailShown(GameSession session, OfferFacts facts) => Told.Add("fail shown " + Id(session) + " up to " + facts.RewindLimit.Value);
    }

    /// <summary>A book that writes down what the navigator tells it, and counts the fail screens shown as the game session's.</summary>
    internal sealed class RecordingOfferBook : IOfferBook
    {
        /// <summary>A book with a list of its own, logging play.</summary>
        public RecordingOfferBook()
            : this(new List<string>())
        {
        }

        /// <summary>A book that writes into this list, which an attempt log may share, logging play.</summary>
        public RecordingOfferBook(List<string> told) => Told = told;

        public List<string> Told { get; }

        /// <summary>What the spare's price was in money at each screen shown and answered: "USD 50", or "gold_not_sold".</summary>
        public List<string> InMoney { get; } = new();

        /// <summary>What the player paid for, in order.</summary>
        public List<StoreProduct> Bought { get; } = new();

        /// <summary>The ads between two levels that covered the game, in order.</summary>
        public List<(LevelId Won, InterstitialCapState Caps, UtcInstant At)> AdsBetweenLevels { get; } = new();

        /// <summary>The fail screens it heard an answer of, in order.</summary>
        public List<FailChoices.Screen> Answered { get; } = new();

        /// <summary>Whether the book logs play, as for a player who sends play data; it does unless the test says not.</summary>
        public bool LogsPlay { get; set; } = true;

        public void FaultTold(SelfBlameAnswer answer, PerMille surveyRate) => Told.Add("fault " + EventWords.Of(answer) + " at " + surveyRate.Value);

        public OfferCount FailScreensThisSession { get; set; } = new OfferCount(0);

        /// <summary>The rewarded ads the game session has counted, as the test sets it.</summary>
        public AdCount AdsThisSession { get; set; } = new AdCount(0);

        /// <summary>The rewarded ads the UTC day has counted, as the test sets it.</summary>
        public AdCount AdsThisUtcDay { get; set; } = new AdCount(0);

        public RewardedAdCapState AdCap(FirstGame firstGame, AdCount thisAttempt) => new(firstGame, thisAttempt, AdsThisSession, AdsThisUtcDay);

        public void ScreenShown(FailChoices.Screen screen, OfferPrices prices, Gold balance)
        {
            FailScreensThisSession = new OfferCount(FailScreensThisSession.Value + 1);
            Note(prices);
            Told.Add("shown " + screen.Paid.Count + " at " + balance.Value);
        }

        public void ScreenAnswered(FailChoices.Screen screen, OfferPrices prices, Gold balance, OfferCount screensThisSession, OfferAnswer answer)
        {
            Note(prices);
            string taken = answer.Taken.TryGet(out PaidOption option) ? option.ToString() : "none";
            string moves = answer.Rewound.Value > 0 ? " " + answer.Rewound.Value : string.Empty;
            Told.Add("answered " + taken + moves + " at " + balance.Value);
            Answered.Add(screen);
        }

        public void GoldChanged(GoldSource source, Gold amount, Gold balance) => Told.Add("gold " + source + " " + amount.Value + " to " + balance.Value);

        public void Purchased(StoreProduct product) => Bought.Add(product);

        public void AdWatched(AdGrant grant, FirstGame firstGame, AdCount thisAttempt) => Told.Add("ad " + grant + " " + firstGame + " " + thisAttempt.Value);

        public void AdShownAfter(LevelId won, InterstitialCapState caps, UtcInstant at) => AdsBetweenLevels.Add((won, caps, at));

        private void Note(OfferPrices prices)
        {
            if (prices.Of(PaidOption.SpareForGold).TryGet(out GoldPrice? price))
            {
                InMoney.Add(EventWords.Of(price.Label));
            }
        }
    }
}
