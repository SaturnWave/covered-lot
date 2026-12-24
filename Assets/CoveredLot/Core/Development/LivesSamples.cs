using System;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Lives;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Testing;
using PuzzleCore;
using PuzzleCore.Play;
using SharedClient;

namespace CoveredLot.Core.Development
{
    /// <summary>
    /// The lives of the player the picked design is drawn for (docs/design-q198/pick/home.html, "lives" to "lifeback", Q229),
    /// for the captures run and the screens' tests: Level 34 next, and the next life back in 25 minutes. A sample's desk keeps
    /// its book in memory, and its clock stands still.
    /// </summary>
    public static class LivesSamples
    {
        private const int MinutesToNext = 25;

        /// <summary>The save of the design's player with the shop's gold, past the first game, in which no ad is offered.</summary>
        public static TestSave Save { get; } = ShopSamples.SaveOf(ShopSample.Page).WithFirstGameOver();

        /// <summary>The player's lives in the sample, before what <see cref="Open"/> does.</summary>
        public static LivesDesk DeskOf(LivesSample sample) => DeskOf(sample, () => DailySamples.Noon);

        /// <summary>The same by this clock, which begins at <see cref="DailySamples.Noon"/>, for a test in which time passes.</summary>
        public static LivesDesk DeskOf(LivesSample sample, Func<UtcInstant> now) => new(new Books(BookOf(sample)), now);

        /// <summary>Presses the way from the owner's home to the sample.</summary>
        public static void Open(LivesSample sample, Navigator navigator)
        {
            if (sample == LivesSample.FourHeld)
            {
                return;
            }

            navigator.Play();
            if (sample == LivesSample.OneBack)
            {
                navigator.LifeAdWatched();
            }
        }

        private static LivesBook BookOf(LivesSample sample)
        {
            var next = new UtcInstant(DailySamples.Noon.UnixSeconds + (MinutesToNext * 60));
            Option<DayAdCount> ads = sample == LivesSample.NoAdLeft
                ? Option.Some(new DayAdCount(DailySamples.Noon.Day, new AdCount(LivesDesk.AdsPerUtcDay)))
                : Option.None<DayAdCount>();
            return new LivesBook(LifeCounter.Refilling(sample == LivesSample.FourHeld ? 4 : 0, next), Option.None<LevelNumber>(), ads);
        }

        private sealed class Books : ILivesBooks
        {
            private LivesBook _book;

            public Books(LivesBook book) => _book = book;

            public Option<LivesBook> Read() => Option.Some(_book);

            public void Write(LivesBook book) => _book = book;
        }
    }
}
