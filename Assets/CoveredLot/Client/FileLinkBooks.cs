using CoveredLot.Core.Progress;
using PuzzleCore;

namespace CoveredLot.Client
{
    /// <summary>
    /// What the phone keeps of its link with the copy of the player's progress as a file (Q114): covered-lot-link.json beside the
    /// save (<see cref="KeptBook{T}"/>). No backup takes it: another phone goes by a name of its own.
    /// </summary>
    public sealed class FileLinkBooks : ILinkBooks
    {
        public const string FileName = "covered-lot-link.json";

        private readonly KeptBook<LinkBook> _book;

        public FileLinkBooks(string folder) => _book = new KeptBook<LinkBook>(folder, FileName, "link", LinkBookJson.Read, LinkBookJson.Write);

        public Option<LinkBook> Read() => _book.Read();

        public void Write(LinkBook book) => _book.Write(book);
    }
}
