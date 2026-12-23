using CoveredLot.Core.Catalogue;
using PuzzleCore;
using PuzzleCore.Play;
using SharedClient;

namespace CoveredLot.Core.Lives
{
    /// <summary>
    /// What the phone keeps of the player's lives: the lives themselves, the unwon level the player began last, and the ads
    /// that gave them a life on the newest day they watched one. Immutable; the desk turns it over (<see cref="LivesDesk"/>),
    /// and <see cref="LivesBookJson"/> writes it.
    /// </summary>
    public sealed class LivesBook
    {
        internal LivesBook(LifeCounter lives, Option<LevelNumber> begun, Option<DayAdCount> ads)
        {
            Lives = lives;
            Begun = begun;
            Ads = ads;
        }

        /// <summary>The book of a player who has not begun a level since their lives count.</summary>
        public static LivesBook Empty { get; } = new(LifeCounter.Full, Option.None<LevelNumber>(), Option.None<DayAdCount>());

        public LifeCounter Lives { get; }

        /// <summary>The level the player began last without having won it: going back to it is a retry, which waits for no life.</summary>
        public Option<LevelNumber> Begun { get; }

        /// <summary>The ads watched for a life on the newest UTC day there was one.</summary>
        public Option<DayAdCount> Ads { get; }

        /// <summary>The ads watched for a life on this UTC day.</summary>
        internal AdCount AdsOn(UtcDay day) => Ads.TryGet(out DayAdCount ads) ? ads.On(day) : new AdCount(0);

        internal LivesBook WithLives(LifeCounter lives) => new(lives, Begun, Ads);

        internal LivesBook WithBegun(LevelNumber level) => new(Lives, Option.Some(level), Ads);

        /// <summary>The book with one more ad on this UTC day.</summary>
        internal LivesBook WithAdOn(UtcDay day) => new(Lives, Begun, Option.Some(new DayAdCount(day, new AdCount(AdsOn(day).Value + 1))));
    }
}
