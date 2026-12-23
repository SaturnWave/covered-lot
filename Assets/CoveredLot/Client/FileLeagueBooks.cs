using CoveredLot.Core.Leagues;
using PuzzleCore;

namespace CoveredLot.Client
{
    /// <summary>The player's league book as a file on the phone (Q190): covered-lot-league.json beside the save (<see cref="KeptBook{T}"/>).</summary>
    public sealed class FileLeagueBooks : ILeagueBooks
    {
        public const string FileName = "covered-lot-league.json";

        private readonly KeptBook<LeagueBook> _book;

        public FileLeagueBooks(string folder) => _book = new KeptBook<LeagueBook>(folder, FileName, "league", LeagueBookJson.Read, LeagueBookJson.Write);

        public Option<LeagueBook> Read() => _book.Read();

        public void Write(LeagueBook book) => _book.Write(book);
    }
}
