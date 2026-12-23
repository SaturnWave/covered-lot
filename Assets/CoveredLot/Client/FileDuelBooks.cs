using CoveredLot.Core.Duels;
using PuzzleCore;

namespace CoveredLot.Client
{
    /// <summary>The player's duel book as a file on the phone (Q191): covered-lot-duels.json beside the save (<see cref="KeptBook{T}"/>).</summary>
    public sealed class FileDuelBooks : IDuelBooks
    {
        public const string FileName = "covered-lot-duels.json";

        private readonly KeptBook<DuelBook> _book;

        public FileDuelBooks(string folder) => _book = new KeptBook<DuelBook>(folder, FileName, "duels", DuelBookJson.Read, DuelBookJson.Write);

        public Option<DuelBook> Read() => _book.Read();

        public void Write(DuelBook book) => _book.Write(book);
    }
}
