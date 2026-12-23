using PuzzleCore;
using PuzzleCore.Records;

namespace CoveredLot.Core.Insights
{
    /// <summary>The cover that a level's one Insight lifted (Q28): the level shows it open in its every later attempt (Q42).</summary>
    public sealed class LiftedCover
    {
        internal LiftedCover(LevelId level, PieceId vehicle, bool afterAWin)
        {
            Level = level;
            Vehicle = vehicle;
            AfterAWin = afterAWin;
        }

        public LevelId Level { get; }

        /// <summary>The vehicle under the cover.</summary>
        public PieceId Vehicle { get; }

        /// <summary>Whether the player had won the level before, so that Insight had no part in its first win.</summary>
        public bool AfterAWin { get; }
    }
}
