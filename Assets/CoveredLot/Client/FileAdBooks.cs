using CoveredLot.Core.Ads;
using PuzzleCore;

namespace CoveredLot.Client
{
    /// <summary>What the ads between levels are decided from, as a file on the phone (P15 item 5): covered-lot-ads.json beside the save (<see cref="KeptBook{T}"/>).</summary>
    public sealed class FileAdBooks : IAdBooks
    {
        public const string FileName = "covered-lot-ads.json";

        private readonly KeptBook<AdBook> _book;

        public FileAdBooks(string folder) => _book = new KeptBook<AdBook>(folder, FileName, "ads", AdBookJson.Read, AdBookJson.Write);

        public Option<AdBook> Read() => _book.Read();

        public void Write(AdBook book) => _book.Write(book);
    }
}
