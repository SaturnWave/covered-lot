using CoveredLot.Core.Accounts;
using PuzzleCore;

namespace CoveredLot.Client
{
    /// <summary>What the phone keeps of the player's account online as a file (Q114): covered-lot-account.json beside the save (<see cref="KeptBook{T}"/>).</summary>
    public sealed class FileAccountBooks : IAccountBooks
    {
        public const string FileName = "covered-lot-account.json";

        private readonly KeptBook<AccountBook> _book;

        public FileAccountBooks(string folder) =>
            _book = new KeptBook<AccountBook>(folder, FileName, "account", AccountBookJson.Read, AccountBookJson.Write);

        public Option<AccountBook> Read() => _book.Read();

        public void Write(AccountBook book) => _book.Write(book);
    }
}
