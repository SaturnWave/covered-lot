using SharedClient;

namespace CoveredLot.Core.Catalogue
{
    /// <summary>What the level list and the top bar call a catalogue entry (design section 9): the Example, Level n, a day's Daily Lot, or a duel. Closed.</summary>
    public abstract class EntryTitle
    {
        private EntryTitle()
        {
        }

        /// <summary>The Example, the brief's rules board, which comes first.</summary>
        public sealed class Example : EntryTitle
        {
            internal Example()
            {
            }
        }

        /// <summary>A listed level, Level n.</summary>
        public sealed class Numbered : EntryTitle
        {
            internal Numbered(LevelNumber number) => Number = number;

            public LevelNumber Number { get; }
        }

        /// <summary>The Daily Lot of a UTC day.</summary>
        public sealed class Daily : EntryTitle
        {
            internal Daily(UtcDay day) => Day = day;

            public UtcDay Day { get; }
        }

        /// <summary>The lot of a duel, which has no name of its own.</summary>
        public sealed class Duel : EntryTitle
        {
            internal Duel()
            {
            }
        }
    }
}
