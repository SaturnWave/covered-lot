using CoveredLot.Core.Session;

namespace CoveredLot.Core.Daily
{
    /// <summary>A try at a day's lot in play: the first, which counts, or a later one, which is practice.</summary>
    public sealed class DailyPlay
    {
        internal DailyPlay(DailyLot lot, GameSession session, bool counts)
        {
            Lot = lot;
            Session = session;
            Counts = counts;
        }

        public DailyLot Lot { get; }

        public GameSession Session { get; }

        /// <summary>Whether it is the day's first try, whose end the server counts.</summary>
        public bool Counts { get; }
    }
}
