using CoveredLot.Core.Insights;
using PuzzleCore;

namespace CoveredLot.Client
{
    /// <summary>The player's Insight as a file on the phone (Q105): covered-lot-insight.json beside the save (<see cref="KeptBook{T}"/>).</summary>
    public sealed class FileInsightBooks : IInsightBooks
    {
        public const string FileName = "covered-lot-insight.json";

        private readonly KeptBook<InsightBook> _book;

        public FileInsightBooks(string folder) => _book = new KeptBook<InsightBook>(folder, FileName, "Insight", InsightBookJson.Read, InsightBookJson.Write);

        public Option<InsightBook> Read() => _book.Read();

        public void Write(InsightBook book) => _book.Write(book);
    }
}
