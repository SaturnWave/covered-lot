using System.Linq;
using CoveredLot.Core.Shop;
using PuzzleCore.Json;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// What the phone keeps of the shop (ShopBookJson), format 1: a book of each kind is written and read back to the same
    /// text, the text's members are the ones the class names, and a text with anything else in it is no book, at the path of
    /// its fault. A book never has a skin in use that is not the player's.
    /// </summary>
    public sealed class ShopBookJsonTests
    {
        private const string Head = "{\"format\":\"covered-lot-shop\",\"formatVersion\":1,";

        [Fact]
        public void A_new_player_s_book_holds_every_player_s_skin_and_nothing_bought()
        {
            string text = ShopBookJson.Write(ShopBook.Empty);

            Assert.Equal(Sorted(Head + "\"skins\":[],\"skinInUse\":\"concrete\",\"starterPack\":\"not-seen\",\"adsRemoved\":false}"), Sorted(text));
        }

        [Theory]
        [InlineData("\"skins\":[],\"skinInUse\":\"concrete\",\"starterPack\":\"seen\",\"adsRemoved\":true}")]
        [InlineData("\"skins\":[],\"skinInUse\":\"slate\",\"starterPack\":\"bought\",\"adsRemoved\":false}")]
        [InlineData("\"skins\":[\"brick\",\"asphalt\"],\"skinInUse\":\"asphalt\",\"starterPack\":\"not-seen\",\"adsRemoved\":false}")]
        [InlineData("\"skins\":[\"sandstone\",\"brick\",\"asphalt\"],\"skinInUse\":\"concrete\",\"starterPack\":\"bought\",\"adsRemoved\":true}")]
        public void A_kept_book_reads_back_to_the_same_text(string members)
        {
            ShopBook book = Assert.IsType<FileLoadResult<ShopBook>.Loaded>(ShopBookJson.Read(Head + members)).Value;

            string text = ShopBookJson.Write(book);

            Assert.Equal(Sorted(Head + members), Sorted(text));
            Assert.Equal(text, ShopBookJson.Write(Assert.IsType<FileLoadResult<ShopBook>.Loaded>(ShopBookJson.Read(text)).Value));
        }

        [Fact]
        public void A_read_book_holds_what_its_text_says()
        {
            const string Text = Head + "\"skins\":[\"brick\"],\"skinInUse\":\"slate\",\"starterPack\":\"bought\",\"adsRemoved\":true}";

            ShopBook book = Assert.IsType<FileLoadResult<ShopBook>.Loaded>(ShopBookJson.Read(Text)).Value;

            Assert.Equal((LotSkin.Slate, StarterPackMark.Bought, true), (book.InUse, book.StarterPack, book.AdsRemoved));
            Assert.Equal(new[] { LotSkin.Brick }, book.Bought);
            Assert.Equal(new[] { true, true, false, false, true }, new[] { LotSkin.Concrete, LotSkin.Slate, LotSkin.Asphalt, LotSkin.Sandstone, LotSkin.Brick }.Select(book.Has));
        }

        [Theory]
        [InlineData("?", "$")]
        [InlineData("[]", "$")]
        [InlineData("{\"format\":\"covered-lot-league\",\"formatVersion\":1,\"skins\":[],\"skinInUse\":\"concrete\",\"starterPack\":\"seen\",\"adsRemoved\":true}", "$.format")]
        [InlineData("{\"format\":\"covered-lot-shop\",\"formatVersion\":2,\"skins\":[],\"skinInUse\":\"concrete\",\"starterPack\":\"seen\",\"adsRemoved\":true}", "$.formatVersion")]
        [InlineData(Head + "\"skinInUse\":\"concrete\",\"starterPack\":\"seen\",\"adsRemoved\":true}", "$.skins")]
        [InlineData(Head + "\"skins\":[\"gravel\"],\"skinInUse\":\"concrete\",\"starterPack\":\"seen\",\"adsRemoved\":true}", "$.skins")]
        [InlineData(Head + "\"skins\":[1],\"skinInUse\":\"concrete\",\"starterPack\":\"seen\",\"adsRemoved\":true}", "$.skins")]
        [InlineData(Head + "\"skins\":[\"slate\"],\"skinInUse\":\"concrete\",\"starterPack\":\"seen\",\"adsRemoved\":true}", "$.skins")]
        [InlineData(Head + "\"skins\":[\"concrete\"],\"skinInUse\":\"concrete\",\"starterPack\":\"seen\",\"adsRemoved\":true}", "$.skins")]
        [InlineData(Head + "\"skins\":[\"brick\",\"brick\"],\"skinInUse\":\"concrete\",\"starterPack\":\"seen\",\"adsRemoved\":true}", "$.skins")]
        [InlineData(Head + "\"skins\":[],\"skinInUse\":\"brick\",\"starterPack\":\"seen\",\"adsRemoved\":true}", "$.skinInUse")]
        [InlineData(Head + "\"skins\":[],\"skinInUse\":\"slate\",\"starterPack\":\"seen\",\"adsRemoved\":true}", "$.skinInUse")]
        [InlineData(Head + "\"skins\":[],\"skinInUse\":\"Concrete\",\"starterPack\":\"seen\",\"adsRemoved\":true}", "$.skinInUse")]
        [InlineData(Head + "\"skins\":[],\"skinInUse\":\"concrete\",\"starterPack\":\"open\",\"adsRemoved\":true}", "$.starterPack")]
        [InlineData(Head + "\"skins\":[],\"skinInUse\":\"concrete\",\"starterPack\":\"seen\",\"adsRemoved\":\"yes\"}", "$.adsRemoved")]
        [InlineData(Head + "\"skins\":[],\"skinInUse\":\"concrete\",\"starterPack\":\"seen\"}", "$.adsRemoved")]
        [InlineData(Head + "\"skins\":[],\"skinInUse\":\"concrete\",\"starterPack\":\"seen\",\"adsRemoved\":true,\"gold\":2100}", "$.gold")]
        public void A_text_with_a_fault_is_no_book_and_names_its_place(string text, string path)
        {
            FileLoadResult<ShopBook>.Invalid invalid = Assert.IsType<FileLoadResult<ShopBook>.Invalid>(ShopBookJson.Read(text));

            Assert.Contains(path, invalid.Problems.Select(problem => problem.Path));
        }

        /// <summary>The text's characters in order, which two texts of the same members in another order share.</summary>
        private static string Sorted(string text) => string.Concat(text.Order());
    }
}
