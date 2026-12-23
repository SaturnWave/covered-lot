using CoveredLot.Core.Shop;
using PuzzleCore;

namespace CoveredLot.Client
{
    /// <summary>What the player has from the shop as a file on the phone (Q107): covered-lot-shop.json beside the save (<see cref="KeptBook{T}"/>).</summary>
    public sealed class FileShopBooks : IShopBooks
    {
        public const string FileName = "covered-lot-shop.json";

        private readonly KeptBook<ShopBook> _book;

        public FileShopBooks(string folder) => _book = new KeptBook<ShopBook>(folder, FileName, "shop", ShopBookJson.Read, ShopBookJson.Write);

        public Option<ShopBook> Read() => _book.Read();

        public void Write(ShopBook book) => _book.Write(book);
    }
}
