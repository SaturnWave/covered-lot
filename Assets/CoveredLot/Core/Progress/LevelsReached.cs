using System;
using System.Collections.Generic;
using System.Linq;
using PuzzleCore;
using PuzzleCore.Randomness;
using WonStars = PuzzleCore.Packs.LevelStars;

namespace CoveredLot.Core.Progress
{
    /// <summary>
    /// How far a player has come in the campaign, by the slots of its pack, which stay a level's through every update (Q155):
    /// the slot they play on from, the most stars each level's wins have earned, and the levels won without Insight. Immutable.
    /// </summary>
    public sealed class LevelsReached
    {
        /// <summary>The most slots a copy tells of: many times the campaign's, and few enough for a server to keep.</summary>
        public const int MostSlots = 20_000;

        internal const int MostStars = (int)WonStars.Three;

        internal LevelsReached(LevelIndex next, SlotDigits stars, SlotDigits unaided)
        {
            if (next.Value > MostSlots || stars.Count > next.Value)
            {
                throw new ArgumentOutOfRangeException(nameof(next), next.Value, "The place is past every level won, and no further than a copy tells.");
            }

            if (!unaided.AreWithin(stars))
            {
                throw new ArgumentException("A level won without Insight is a level won.", nameof(unaided));
            }

            Next = next;
            Stars = stars;
            Unaided = unaided;
        }

        /// <summary>
        /// How far a player with these wins has come, each in a slot of its own. They play on from the place, or from past their
        /// last win where that is further.
        /// </summary>
        internal static LevelsReached Of(LevelIndex place, IReadOnlyCollection<(LevelIndex Slot, WonStars Stars, bool IsUnaided)> won)
        {
            int slots = won.Select(level => level.Slot.Value + 1).DefaultIfEmpty(0).Max();
            var stars = new int[slots];
            var unaided = new int[slots];
            foreach ((LevelIndex slot, WonStars earned, bool isUnaided) in won)
            {
                stars[slot.Value] = (int)earned;
                unaided[slot.Value] = isUnaided ? 1 : 0;
            }

            return new LevelsReached(new LevelIndex(Math.Max(place.Value, slots)), SlotDigits.Of(stars), SlotDigits.Of(unaided));
        }

        /// <summary>The slot the player plays on from: past every level they have won, and past the pack's last once they have finished it.</summary>
        public LevelIndex Next { get; }

        /// <summary>The slots that have a level won lie before this one.</summary>
        public int WonBefore => Stars.Count;

        internal SlotDigits Stars { get; }

        /// <summary>1 for each slot whose level was won before Insight had any part in it.</summary>
        internal SlotDigits Unaided { get; }

        /// <summary>The most stars a win of the slot's level has earned; None while it is not won.</summary>
        public Option<WonStars> StarsOf(LevelIndex slot) =>
            Stars.At(slot.Value) is var stars && stars > 0 ? Option.Some((WonStars)stars) : Option.None<WonStars>();

        /// <summary>Whether the slot's level was won before Insight had any part in it.</summary>
        public bool WasWonUnaided(LevelIndex slot) => Unaided.At(slot.Value) > 0;

        /// <summary>The further place, the more stars of each level, and what was won without Insight on either phone.</summary>
        internal LevelsReached JoinedWith(LevelsReached other) =>
            new(new LevelIndex(Math.Max(Next.Value, other.Next.Value)), Stars.JoinedWith(other.Stars), Unaided.JoinedWith(other.Unaided));
    }
}
