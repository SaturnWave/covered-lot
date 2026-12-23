using PuzzleCore;

namespace CoveredLot.Core.Lives
{
    /// <summary>The player's lives as the screens say them: how many are held, and how long until the next comes back.</summary>
    public sealed class LivesInShort
    {
        internal LivesInShort(int held, Option<int> secondsToNext)
        {
            Held = held;
            SecondsToNext = secondsToNext;
        }

        /// <summary>The lives held, of <see cref="LifeCounter.Most"/>.</summary>
        public int Held { get; }

        /// <summary>The seconds until the next life is back, 1 to <see cref="LifeCounter.RefillSeconds"/>; None with every life held.</summary>
        public Option<int> SecondsToNext { get; }
    }
}
