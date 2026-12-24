using CoveredLot.Core.Catalogue;

namespace CoveredLot.Core.Lives
{
    /// <summary>
    /// What the home screen's card says to a player who asked for a level while they held no life (Q102, Q104). It is worked
    /// out from the clock each time it is asked for, so two cards that say the same are equal. Closed set.
    /// </summary>
    public abstract class LivesCard
    {
        private LivesCard()
        {
        }

        /// <summary>The player holds none: the level waits.</summary>
        public sealed class NoneHeld : LivesCard
        {
            internal NoneHeld(int minutesToNext, bool offersAnAd)
            {
                MinutesToNext = minutesToNext;
                OffersAnAd = offersAnAd;
            }

            /// <summary>The minutes until the next life is back, each begun one counted whole: 1 to 30.</summary>
            public int MinutesToNext { get; }

            /// <summary>Whether an ad may bring a life now.</summary>
            public bool OffersAnAd { get; }

            public override bool Equals(object? obj) => obj is NoneHeld other && other.MinutesToNext == MinutesToNext && other.OffersAnAd == OffersAnAd;

            public override int GetHashCode() => (MinutesToNext * 2) + (OffersAnAd ? 1 : 0);
        }

        /// <summary>A life is back while the card was open: the level can be played.</summary>
        public sealed class SomeHeld : LivesCard
        {
            internal SomeHeld(int held, LevelNumber level)
            {
                Held = held;
                Level = level;
            }

            /// <summary>The lives held, one or more.</summary>
            public int Held { get; }

            /// <summary>The level the player asked for.</summary>
            public LevelNumber Level { get; }

            public override bool Equals(object? obj) => obj is SomeHeld other && other.Held == Held && other.Level.Value == Level.Value;

            public override int GetHashCode() => (Level.Value * (LifeCounter.Most + 1)) + Held;
        }
    }
}
