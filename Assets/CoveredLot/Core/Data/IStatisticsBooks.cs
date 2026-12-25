using PuzzleCore;

namespace CoveredLot.Core.Data
{
    /// <summary>Where the phone keeps what it noted of the play data it sent (<see cref="StatisticsBook"/>).</summary>
    public interface IStatisticsBooks
    {
        /// <summary>The book; None when there is none, or none that reads.</summary>
        Option<StatisticsBook> Read();

        void Write(StatisticsBook book);
    }
}
