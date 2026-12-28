using CoveredLot.Core.Ads;
using PuzzleCore;

namespace CoveredLot.Core.Development
{
    /// <summary>The ads of a player for the captures run and the screens' tests: their book is kept in memory, and what the network asks is the caller's.</summary>
    public static class AdSamples
    {
        public static AdDesk DeskAsking(IAdConsent consent) => new(new Books(), new TestAds(), consent, () => DailySamples.Noon);

        private sealed class Books : IAdBooks
        {
            private Option<AdBook> _book = Option.None<AdBook>();

            public Option<AdBook> Read() => _book;

            public void Write(AdBook book) => _book = Option.Some(book);
        }
    }
}
