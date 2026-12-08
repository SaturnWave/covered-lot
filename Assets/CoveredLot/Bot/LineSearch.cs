using System.Collections.Generic;
using PuzzleCore.Jam;
using PuzzleCore.Randomness;

namespace CoveredLot.Bot
{
    /// <summary>
    /// What the planners' searches for a line of moves share (FailPlanner, WinPlanner): their budget of positions, and the
    /// order the attempt's Bot stream gives a position's legal moves, so a run number gives the same line each time.
    /// </summary>
    internal static class LineSearch
    {
        /// <summary>The positions a search looks at before it gives up: a listed level's lot has few pieces, so its tree is small.</summary>
        public const int MostPositions = 20_000;

        /// <summary>Fisher and Yates' shuffle of the moves, drawn from the stream.</summary>
        public static void Shuffle(List<Exit> moves, Pcg32 stream)
        {
            for (int last = moves.Count - 1; last > 0; last--)
            {
                int pick = stream.NextIndex(last + 1);
                (moves[last], moves[pick]) = (moves[pick], moves[last]);
            }
        }
    }
}
