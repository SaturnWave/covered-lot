using System;
using System.Collections.Generic;
using PuzzleCore;
using PuzzleCore.Records;

namespace CoveredLot.Core.Insights
{
    /// <summary>
    /// What the phone keeps of the player's Insight: the charges, once they are taught it, and the cover it lifted on each
    /// level, at most one a level. The covers go by the levels' ids, as the attempts are counted, so those of another pack
    /// never show on this one's levels. Immutable; the desk turns it over (<see cref="InsightDesk"/>), and
    /// <see cref="InsightBookJson"/> writes it.
    /// </summary>
    public sealed class InsightBook
    {
        internal InsightBook(Option<InsightStock> stock, ReadOnlyArray<LiftedCover> covers)
        {
            Stock = stock;
            Covers = covers;
        }

        /// <summary>The book of a player who has not been taught Insight.</summary>
        public static InsightBook Empty { get; } = new(Option.None<InsightStock>(), ReadOnlyArray.Empty<LiftedCover>());

        /// <summary>The player's charges; None before they are taught Insight.</summary>
        public Option<InsightStock> Stock { get; }

        /// <summary>The covers lifted, in the ordinal order of their levels' ids.</summary>
        public ReadOnlyArray<LiftedCover> Covers { get; }

        /// <summary>The cover lifted on the level, on the board it has or on an earlier one; None while its Insight is unused.</summary>
        internal Option<LiftedCover> CoverOn(LevelId level)
        {
            foreach (LiftedCover cover in Covers)
            {
                if (cover.Level == level)
                {
                    return Option.Some(cover);
                }
            }

            return Option.None<LiftedCover>();
        }

        internal InsightBook WithStock(InsightStock stock) => new(Option.Some(stock), Covers);

        /// <summary>The book with this cover too, in place of one lifted on an earlier board of its level.</summary>
        internal InsightBook WithCover(LiftedCover lifted)
        {
            var covers = new List<LiftedCover>(Covers.Count + 1);
            foreach (LiftedCover cover in Covers)
            {
                if (cover.Level != lifted.Level)
                {
                    covers.Add(cover);
                }
            }

            int place = covers.FindIndex(cover => string.CompareOrdinal(cover.Level.Value, lifted.Level.Value) > 0);
            covers.Insert(place < 0 ? covers.Count : place, lifted);
            return new InsightBook(Stock, ReadOnlyArray.CopyOf(covers));
        }
    }
}
