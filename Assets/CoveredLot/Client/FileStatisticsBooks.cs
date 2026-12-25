using CoveredLot.Core.Data;
using PuzzleCore;

namespace CoveredLot.Client
{
    /// <summary>What the phone notes of the play data it sends to the statistics, as a file on it (Q112): covered-lot-statistics.json beside the save (<see cref="KeptBook{T}"/>).</summary>
    public sealed class FileStatisticsBooks : IStatisticsBooks
    {
        public const string FileName = "covered-lot-statistics.json";

        private readonly KeptBook<StatisticsBook> _book;

        public FileStatisticsBooks(string folder) =>
            _book = new KeptBook<StatisticsBook>(folder, FileName, "statistics", StatisticsBookJson.Read, StatisticsBookJson.Write);

        public Option<StatisticsBook> Read() => _book.Read();

        public void Write(StatisticsBook book) => _book.Write(book);
    }
}
