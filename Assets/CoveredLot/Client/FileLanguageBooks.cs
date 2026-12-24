using CoveredLot.Core.Languages;
using PuzzleCore;

namespace CoveredLot.Client
{
    /// <summary>The language the player chose as a file on the phone (Q117): covered-lot-language.json beside the save (<see cref="KeptBook{T}"/>).</summary>
    public sealed class FileLanguageBooks : ILanguageBooks
    {
        public const string FileName = "covered-lot-language.json";

        private readonly KeptBook<LanguageBook> _book;

        public FileLanguageBooks(string folder) => _book = new KeptBook<LanguageBook>(folder, FileName, "language", LanguageBookJson.Read, LanguageBookJson.Write);

        public Option<LanguageBook> Read() => _book.Read();

        public void Write(LanguageBook book) => _book.Write(book);
    }
}
