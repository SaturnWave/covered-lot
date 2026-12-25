using System;
using System.Linq;
using CoveredLot.Core.Session;
using CoveredLot.Core.Tags;
using PuzzleCore.Play;

namespace CoveredLot.Core.Progress
{
    /// <summary>What the game has shown and given a player once, and does not again on another phone. Immutable.</summary>
    public sealed class FirstSteps
    {
        internal FirstSteps(FirstGame firstGame, int freeSpares, TagBook tags, bool isTaughtInsight)
        {
            if (freeSpares < 0 || freeSpares > Onboarding.FreeSpares)
            {
                throw new ArgumentOutOfRangeException(nameof(freeSpares), freeSpares, "A player has 0 to 2 free spares.");
            }

            FirstGame = firstGame;
            FreeSpares = freeSpares;
            Tags = tags;
            IsTaughtInsight = isTaughtInsight;
        }

        /// <summary>Whether the player's first game is over (Q97).</summary>
        public FirstGame FirstGame { get; }

        /// <summary>The free spares the onboarding has given the player: 0 to 2.</summary>
        public int FreeSpares { get; }

        /// <summary>The kinds of tags whose card the player has read.</summary>
        public TagBook Tags { get; }

        public bool IsTaughtInsight { get; }

        /// <summary>What was shown or given on either phone.</summary>
        internal FirstSteps JoinedWith(FirstSteps other) => new(
            FirstGame == FirstGame.Completed ? FirstGame : other.FirstGame,
            Math.Max(FreeSpares, other.FreeSpares),
            TagBook.Of(Tags.Explained.Concat(other.Tags.Explained)),
            IsTaughtInsight || other.IsTaughtInsight);
    }
}
