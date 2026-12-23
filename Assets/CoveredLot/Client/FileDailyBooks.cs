using CoveredLot.Core.Daily;
using PuzzleCore;

namespace CoveredLot.Client
{
    /// <summary>The player's Daily Lot book as a file on the phone (Q182): covered-lot-daily.json beside the save (<see cref="KeptBook{T}"/>).</summary>
    public sealed class FileDailyBooks : IDailyBooks
    {
        public const string FileName = "covered-lot-daily.json";

        private readonly KeptBook<DailyBook> _book;

        public FileDailyBooks(string folder) => _book = new KeptBook<DailyBook>(folder, FileName, "Daily Lot", DailyBookJson.Read, DailyBookJson.Write);

        public Option<DailyBook> Read() => _book.Read();

        public void Write(DailyBook book) => _book.Write(book);
    }
}
