using PuzzleCore;

namespace CoveredLot.Core.Insights
{
    /// <summary>Where the phone keeps the book of the player's Insight (<see cref="InsightBook"/>).</summary>
    public interface IInsightBooks
    {
        /// <summary>The book kept; None while there is none, or when it does not read.</summary>
        Option<InsightBook> Read();

        void Write(InsightBook book);
    }
}
