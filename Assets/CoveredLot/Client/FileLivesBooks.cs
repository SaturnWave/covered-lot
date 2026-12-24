using CoveredLot.Core.Lives;
using PuzzleCore;

namespace CoveredLot.Client
{
    /// <summary>The player's lives as a file on the phone (Q102): covered-lot-lives.json beside the save (<see cref="KeptBook{T}"/>).</summary>
    public sealed class FileLivesBooks : ILivesBooks
    {
        public const string FileName = "covered-lot-lives.json";

        private readonly KeptBook<LivesBook> _book;

        public FileLivesBooks(string folder) => _book = new KeptBook<LivesBook>(folder, FileName, "lives", LivesBookJson.Read, LivesBookJson.Write);

        public Option<LivesBook> Read() => _book.Read();

        public void Write(LivesBook book) => _book.Write(book);
    }
}
