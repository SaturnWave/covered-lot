using CoveredLot.Core.Session;
using PuzzleCore;

namespace CoveredLot.Core.Daily
{
    /// <summary>A try at a day's lot in play: the first, which counts, or a later one.</summary>
    public sealed class DailyPlay
    {
        internal DailyPlay(DailyLot lot, GameSession session, bool counts)
        {
            Lot = lot;
            Session = session;
            Counts = counts;
            MovesKept = session.MovesMade;
        }

        public DailyLot Lot { get; }

        public GameSession Session { get; }

        /// <summary>Whether it is the day's first try, whose end the server counts.</summary>
        public bool Counts { get; }

        /// <summary>The moves made when the desk last kept the try, or began it.</summary>
        internal MoveCount MovesKept { get; set; }
    }
}
