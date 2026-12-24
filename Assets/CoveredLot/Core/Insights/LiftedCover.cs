using PuzzleCore;
using PuzzleCore.Records;

namespace CoveredLot.Core.Insights
{
    /// <summary>
    /// The cover that a level's one Insight lifted (Q28): the level shows it open in its every later attempt (Q42), as long as
    /// it has the board the cover was lifted on.
    /// </summary>
    public sealed class LiftedCover
    {
        internal LiftedCover(LevelId level, LevelFingerprint board, PieceId vehicle, bool afterAWin)
        {
            Level = level;
            Board = board;
            Vehicle = vehicle;
            AfterAWin = afterAWin;
        }

        public LevelId Level { get; }

        /// <summary>The board the cover was lifted on: an update may put another at the level (Q120), whose covers are all down.</summary>
        public LevelFingerprint Board { get; }

        /// <summary>The vehicle under the cover.</summary>
        public PieceId Vehicle { get; }

        /// <summary>Whether Insight had no part in the player's first win of the level: they had won it before without its help.</summary>
        public bool AfterAWin { get; }
    }
}
