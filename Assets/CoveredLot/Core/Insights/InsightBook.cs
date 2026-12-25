using System;
using System.Collections.Generic;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Progress;
using PuzzleCore;
using PuzzleCore.Randomness;
using PuzzleCore.Records;

namespace CoveredLot.Core.Insights
{
    /// <summary>
    /// What the phone keeps of the player's Insight: whether a fail has made its teaching due, the charges, once they are taught
    /// it, and the cover it lifted on each level, at most one a level. The covers go by the levels' ids, as the attempts are counted, so those of another pack
    /// never show on this one's levels. Of a player whose phones are linked it also keeps what the others told of the wins.
    /// Immutable; the desk turns it over (<see cref="InsightDesk"/>), and <see cref="InsightBookJson"/> writes it.
    /// </summary>
    public sealed class InsightBook
    {
        /// <summary>The digit of a level that Insight helped with, in what the phones told.</summary>
        internal const int WonWithHelp = 1;

        /// <summary>The digit of a level won before Insight had any part in it.</summary>
        internal const int WonUnaided = 2;

        internal InsightBook(bool isTeachingDue, Option<InsightStock> stock, ReadOnlyArray<LiftedCover> covers, SlotDigits told)
        {
            IsTeachingDue = isTeachingDue;
            Stock = stock;
            Covers = covers;
            Told = told;
        }

        /// <summary>The book of a player who has not been taught Insight.</summary>
        public static InsightBook Empty { get; } = new(isTeachingDue: false, Option.None<InsightStock>(), ReadOnlyArray.Empty<LiftedCover>(), SlotDigits.None);

        /// <summary>Whether the player has failed on a covered level and has not been taught Insight since, which they are on the next one (Q105).</summary>
        public bool IsTeachingDue { get; }

        /// <summary>The player's charges; None before they are taught Insight.</summary>
        public Option<InsightStock> Stock { get; }

        /// <summary>The covers lifted, in the ordinal order of their levels' ids.</summary>
        public ReadOnlyArray<LiftedCover> Covers { get; }

        /// <summary>
        /// Of each of the campaign's slots, how its level was won, as the player's phones had come to when this one last took the
        /// others' progress in (docs/play-games.md): <see cref="WonWithHelp"/>, <see cref="WonUnaided"/>, or 0 for a level not
        /// won by then.
        /// </summary>
        internal SlotDigits Told { get; }

        /// <summary>
        /// Whether Insight lifted a cover on the level, on any board it has had, before the player had won it without. What their
        /// phones have come to goes first, as the covers tell of this one alone.
        /// </summary>
        internal bool HelpedOn(LevelId level) => ToldOf(level) switch
        {
            WonWithHelp => true,
            WonUnaided => false,
            _ => CoverOn(level).TryGet(out LiftedCover? cover) && !cover.AfterAWin,
        };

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

        /// <summary>The book of a player who failed on a covered level before they were taught Insight.</summary>
        internal InsightBook WithTeachingDue() => new(isTeachingDue: true, Stock, Covers, Told);

        /// <summary>The book with this stock, which only a player has who has been taught Insight.</summary>
        internal InsightBook WithStock(InsightStock stock) => new(isTeachingDue: false, Option.Some(stock), Covers, Told);

        /// <summary>The book with how the player's phones together have won these levels; this one where it tells the same.</summary>
        internal InsightBook WithTold(LevelsReached levels)
        {
            var told = new int[levels.WonBefore];
            for (int number = 0; number < told.Length; number++)
            {
                var slot = new LevelIndex(number);
                told[number] = !levels.StarsOf(slot).HasValue ? 0 : levels.WasWonUnaided(slot) ? WonUnaided : WonWithHelp;
            }

            SlotDigits digits = SlotDigits.Of(told);
            return string.Equals(digits.Text, Told.Text, StringComparison.Ordinal) ? this : new InsightBook(IsTeachingDue, Stock, Covers, digits);
        }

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
            return new InsightBook(IsTeachingDue, Stock, ReadOnlyArray.CopyOf(covers), Told);
        }

        private int ToldOf(LevelId level) => level.SlotIn(ShippedPacks.IdOf(ShippedPack.Campaign)).TryGet(out LevelIndex slot) ? Told.At(slot.Value) : 0;
    }
}
