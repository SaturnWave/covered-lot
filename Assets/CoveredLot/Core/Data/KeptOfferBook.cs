using System;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Session;
using CoveredLot.Core.Shop;
using PuzzleClient;
using PuzzleCore;
using PuzzleCore.Play;
using PuzzleCore.Records;
using PuzzleMeta;
using SharedClient;
using SharedClient.Analytics;

namespace CoveredLot.Core.Data
{
    /// <summary>
    /// The navigator's offer book over the play data a keeper holds (P12 item 5): it reads the game session's counts
    /// from the data and gives the keeper the data after each happening of the fail offer, or of the fail survey's
    /// answer (P12 item 8), which the keeper keeps in its files. It logs play, and so has the survey asked, once the
    /// data has a log, as for a player who chose to send. Before each happening it lets the keeper settle anything
    /// logged before it, so the log keeps the order of play. The Client's keeper reads the clock; this book keeps the
    /// money's types in Core, where the play data lives.
    /// </summary>
    public sealed class KeptOfferBook : IOfferBook
    {
        private readonly Func<PlayData> _data;
        private readonly Action<PlayData> _changed;
        private readonly Func<UtcInstant> _now;
        private readonly Action _settleFirst;

        /// <param name="data">The keeper's play data now.</param>
        /// <param name="changed">What the keeper does with the data after a happening: keeps it, and its files.</param>
        /// <param name="now">The phone's clock.</param>
        /// <param name="settleFirst">What the keeper does before each happening, so that what was logged before it goes first.</param>
        public KeptOfferBook(Func<PlayData> data, Action<PlayData> changed, Func<UtcInstant> now, Action settleFirst)
        {
            _data = data;
            _changed = changed;
            _now = now;
            _settleFirst = settleFirst;
        }

        public OfferCount FailScreensThisSession => _data().Counters.FailScreensThisSession;

        public RewardedAdCapState AdCap(FirstGame firstGame, AdCount thisAttempt) => _data().Counters.AdCap(_now(), firstGame, thisAttempt);

        public void ScreenShown(FailChoices.Screen screen, OfferPrices prices, Gold balance) =>
            Happened(data => data.FailScreenShown(screen, prices, balance, _now()));

        public void ScreenAnswered(FailChoices.Screen screen, OfferPrices prices, Gold balance, OfferCount screensThisSession, OfferAnswer answer) =>
            Happened(data => data.FailScreenAnswered(screen, prices, balance, screensThisSession, answer, _now()));

        public void GoldChanged(GoldSource source, Gold amount, Gold balance) => Happened(data => data.GoldChanged(source, amount, balance, _now()));

        public void Purchased(StoreProduct product) => Happened(data => data.Purchased(product, _now()));

        public void AdWatched(AdGrant grant, FirstGame firstGame, AdCount thisAttempt) =>
            Happened(data => data.AdWatched(grant, firstGame, thisAttempt, _now()));

        public void AdShownAfter(LevelId won, InterstitialCapState caps, UtcInstant at) => Happened(data => data.AdShownAfter(won, caps, at));

        public bool LogsPlay => _data().Log.HasValue;

        public void FaultTold(SelfBlameAnswer answer, PerMille surveyRate) => Happened(data => data.FaultTold(answer, surveyRate, _now()));

        private void Happened(Func<PlayData, PlayData> happening)
        {
            _settleFirst();
            _changed(happening(_data()));
        }
    }
}
