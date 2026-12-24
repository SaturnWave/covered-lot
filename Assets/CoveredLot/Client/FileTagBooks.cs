using CoveredLot.Core.Tags;
using PuzzleCore;

namespace CoveredLot.Client
{
    /// <summary>The kinds of tags the player knows as a file on the phone (Q234): covered-lot-tags.json beside the save (<see cref="KeptBook{T}"/>).</summary>
    public sealed class FileTagBooks : ITagBooks
    {
        public const string FileName = "covered-lot-tags.json";

        private readonly KeptBook<TagBook> _book;

        public FileTagBooks(string folder) => _book = new KeptBook<TagBook>(folder, FileName, "tags", TagBookJson.Read, TagBookJson.Write);

        public Option<TagBook> Read() => _book.Read();

        public void Write(TagBook book) => _book.Write(book);
    }
}
