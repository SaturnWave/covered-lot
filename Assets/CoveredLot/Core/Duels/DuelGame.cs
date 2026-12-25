using CoveredLot.Core.Session;
using PuzzleCore;

namespace CoveredLot.Core.Duels
{
    /// <summary>The player's own try in a duel, in play.</summary>
    public sealed class DuelGame
    {
        internal DuelGame(DuelLot lot, GameSession session)
        {
            Lot = lot;
            Session = session;
            MovesKept = session.MovesMade;
        }

        public DuelLot Lot { get; }

        public GameSession Session { get; }

        /// <summary>The moves made when the desk last kept the try, or began it.</summary>
        internal MoveCount MovesKept { get; set; }
    }
}
