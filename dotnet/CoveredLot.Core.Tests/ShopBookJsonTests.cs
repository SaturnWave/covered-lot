using System.Linq;
using CoveredLot.Core.Shop;
using PuzzleClient;
using PuzzleCore;
using PuzzleCore.Json;
using SharedClient;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// What the phone keeps of the shop (ShopBookJson), format 1: a book of each kind is written and read back to the same
    /// text, the text's members are the ones the class names, and a text with anything else in it is no book, at the path of
    /// its fault. A book never has a skin in use that is not the player's, nor a prize that is none of their grounds, nor
    /// misses at the store what is not theirs. A book from before there were grounds or notes on the store reads as one without
    /// any.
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
        [InlineData("\"skins\":[],\"skinInUse\":\"concrete\",\"starterPack\":\"seen\",\"adsRemoved\":false,\"grounds\":[\"cobble\"],\"prize\":\"cobble\"}")]
        [InlineData("\"skins\":[\"brick\"],\"skinInUse\":\"timber\",\"starterPack\":\"seen\",\"adsRemoved\":false,\"grounds\":[\"cobble\",\"timber\"]}")]
        [InlineData("\"skins\":[],\"skinInUse\":\"marble\",\"starterPack\":\"seen\",\"adsRemoved\":false,\"grounds\":[\"cobble\",\"timber\",\"marble\",\"brass\"],\"prize\":\"brass\"}")]
        [InlineData("\"skins\":[],\"skinInUse\":\"concrete\",\"starterPack\":\"seen\",\"adsRemoved\":false,\"spentCents\":199,\"lastPurchase\":1798022400}")]
        [InlineData("\"skins\":[],\"skinInUse\":\"slate\",\"starterPack\":\"bought\",\"adsRemoved\":false,\"adsRemovedBySpend\":true,\"spentCents\":698,\"lastPurchase\":1798022400}")]
        [InlineData("\"skins\":[],\"skinInUse\":\"concrete\",\"starterPack\":\"seen\",\"adsRemoved\":true,\"spentCents\":499}")]
        [InlineData("\"skins\":[],\"skinInUse\":\"cobble\",\"starterPack\":\"seen\",\"adsRemoved\":true,\"spentCents\":499,\"lastPurchase\":1798022400,\"grounds\":[\"cobble\",\"timber\"],\"prize\":\"timber\"}")]
        [InlineData("\"skins\":[],\"skinInUse\":\"slate\",\"starterPack\":\"bought\",\"adsRemoved\":false,\"spentCents\":199,\"lastPurchase\":1798022400,\"handedOut\":[\"a1b2\"]}")]
        [InlineData("\"skins\":[],\"skinInUse\":\"slate\",\"starterPack\":\"bought\",\"adsRemoved\":false,\"spentCents\":199,\"lastPurchase\":1798022400,\"handedOut\":[\"a1b2\",\"c3 d4\"],\"starterPackMissingSince\":1798022500}")]
        [InlineData("\"skins\":[],\"skinInUse\":\"concrete\",\"starterPack\":\"seen\",\"adsRemoved\":true,\"spentCents\":499,\"removeAdsMissingSince\":0}")]
        [InlineData("\"skins\":[],\"skinInUse\":\"concrete\",\"starterPack\":\"seen\",\"adsRemoved\":false,\"spentCents\":597,\"lastPurchase\":1798022400,\"handedOut\":[\"3\",\"2\",\"1\"]}")]
        [InlineData("\"skins\":[],\"skinInUse\":\"concrete\",\"starterPack\":\"seen\",\"adsRemoved\":false,\"spentElsewhereCents\":199}")]
        [InlineData("\"skins\":[],\"skinInUse\":\"concrete\",\"starterPack\":\"seen\",\"adsRemoved\":false,\"adsRemovedElsewhere\":true,\"spentElsewhereCents\":499}")]
        [InlineData("\"skins\":[],\"skinInUse\":\"concrete\",\"starterPack\":\"seen\",\"adsRemoved\":false,\"adsRemovedBySpend\":true,\"spentElsewhereCents\":597}")]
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
            Assert.Empty(book.Earned);
            Assert.False(book.Prize.HasValue);
        }

        [Fact]
        public void A_read_book_holds_the_Daily_Lot_s_grounds_and_the_prize_its_text_says()
        {
            const string Text = Head + "\"skins\":[],\"skinInUse\":\"cobble\",\"starterPack\":\"seen\",\"adsRemoved\":false,\"grounds\":[\"cobble\",\"timber\"],\"prize\":\"timber\"}";

            ShopBook book = Assert.IsType<FileLoadResult<ShopBook>.Loaded>(ShopBookJson.Read(Text)).Value;

            Assert.Equal(new[] { LotSkin.Cobble, LotSkin.Timber }, book.Earned);
            Assert.Equal((Option.Some(LotSkin.Timber), LotSkin.Cobble), (book.Prize, book.InUse));
            Assert.Equal(new[] { true, true, false, false }, new[] { LotSkin.Cobble, LotSkin.Timber, LotSkin.Marble, LotSkin.Brass }.Select(book.Has));
        }

        [Fact]
        public void A_read_book_holds_what_the_player_has_spent()
        {
            const string Text = Head + "\"skins\":[],\"skinInUse\":\"concrete\",\"starterPack\":\"seen\",\"adsRemoved\":false,\"adsRemovedBySpend\":true,\"spentCents\":698,\"lastPurchase\":1798022400}";

            Spending spending = Assert.IsType<FileLoadResult<ShopBook>.Loaded>(ShopBookJson.Read(Text)).Value.Spending;

            Assert.Equal((698L, AdEntitlement.AdsRemovedBySpend), (spending.Sum.MinorUnits, spending.Ads));
            Assert.Equal(Option.Some(new UtcInstant(1_798_022_400)), spending.LastPurchase);
        }

        [Fact]
        public void A_read_book_holds_what_the_phone_noted_of_the_store()
        {
            const string Text = Head + "\"skins\":[],\"skinInUse\":\"concrete\",\"starterPack\":\"bought\",\"adsRemoved\":true,\"handedOut\":[\"b\",\"a\"],\"removeAdsMissingSince\":1798022400}";

            StoreNotes notes = Assert.IsType<FileLoadResult<ShopBook>.Loaded>(ShopBookJson.Read(Text)).Value.Notes;

            Assert.Equal(new[] { "b", "a" }, notes.HandedOut.Select(purchase => purchase.Text));
            Assert.Equal((Option.None<UtcInstant>(), Option.Some(new UtcInstant(1_798_022_400))), (notes.StarterPackMissingSince, notes.RemoveAdsMissingSince));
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
        [InlineData(Head + "\"skins\":[],\"skinInUse\":\"concrete\",\"starterPack\":\"seen\",\"adsRemoved\":false,\"adsRemovedBySpend\":false,\"spentCents\":499}", "$.adsRemovedBySpend")]
        [InlineData(Head + "\"skins\":[],\"skinInUse\":\"concrete\",\"starterPack\":\"seen\",\"adsRemoved\":true,\"adsRemovedBySpend\":true,\"spentCents\":499}", "$.adsRemovedBySpend")]
        [InlineData(Head + "\"skins\":[],\"skinInUse\":\"concrete\",\"starterPack\":\"seen\",\"adsRemoved\":false,\"adsRemovedBySpend\":true}", "$.adsRemovedBySpend")]
        [InlineData(Head + "\"skins\":[],\"skinInUse\":\"concrete\",\"starterPack\":\"seen\",\"adsRemoved\":false,\"spentCents\":0}", "$.spentCents")]
        [InlineData(Head + "\"skins\":[],\"skinInUse\":\"concrete\",\"starterPack\":\"seen\",\"adsRemoved\":false,\"spentCents\":\"199\"}", "$.spentCents")]
        [InlineData(Head + "\"skins\":[],\"skinInUse\":\"concrete\",\"starterPack\":\"seen\",\"adsRemoved\":false,\"lastPurchase\":-1}", "$.lastPurchase")]
        [InlineData(Head + "\"skins\":[],\"skinInUse\":\"concrete\",\"starterPack\":\"seen\",\"adsRemoved\":false,\"spentElsewhereCents\":0}", "$.spentElsewhereCents")]
        [InlineData(Head + "\"skins\":[],\"skinInUse\":\"concrete\",\"starterPack\":\"seen\",\"adsRemoved\":false,\"adsRemovedElsewhere\":false}", "$.adsRemovedElsewhere")]
        [InlineData(Head + "\"skins\":[],\"skinInUse\":\"concrete\",\"starterPack\":\"seen\",\"adsRemoved\":true,\"gold\":2100}", "$.gold")]
        [InlineData(Head + "\"skins\":[\"cobble\"],\"skinInUse\":\"concrete\",\"starterPack\":\"seen\",\"adsRemoved\":true}", "$.skins")]
        [InlineData(Head + "\"skins\":[],\"skinInUse\":\"cobble\",\"starterPack\":\"seen\",\"adsRemoved\":true}", "$.skinInUse")]
        [InlineData(Head + "\"skins\":[],\"skinInUse\":\"concrete\",\"starterPack\":\"seen\",\"adsRemoved\":true,\"grounds\":\"cobble\"}", "$.grounds")]
        [InlineData(Head + "\"skins\":[],\"skinInUse\":\"concrete\",\"starterPack\":\"seen\",\"adsRemoved\":true,\"grounds\":[\"brick\"]}", "$.grounds")]
        [InlineData(Head + "\"skins\":[],\"skinInUse\":\"concrete\",\"starterPack\":\"seen\",\"adsRemoved\":true,\"grounds\":[\"cobble\",\"cobble\"]}", "$.grounds")]
        [InlineData(Head + "\"skins\":[],\"skinInUse\":\"concrete\",\"starterPack\":\"seen\",\"adsRemoved\":true,\"prize\":\"cobble\"}", "$.prize")]
        [InlineData(Head + "\"skins\":[],\"skinInUse\":\"concrete\",\"starterPack\":\"seen\",\"adsRemoved\":true,\"grounds\":[\"cobble\"],\"prize\":\"timber\"}", "$.prize")]
        [InlineData(Head + "\"skins\":[],\"skinInUse\":\"concrete\",\"starterPack\":\"seen\",\"adsRemoved\":true,\"grounds\":[\"cobble\"],\"prize\":\"gravel\"}", "$.prize")]
        [InlineData(Head + "\"skins\":[],\"skinInUse\":\"concrete\",\"starterPack\":\"seen\",\"adsRemoved\":false,\"handedOut\":[]}", "$.handedOut")]
        [InlineData(Head + "\"skins\":[],\"skinInUse\":\"concrete\",\"starterPack\":\"seen\",\"adsRemoved\":false,\"handedOut\":\"a1b2\"}", "$.handedOut")]
        [InlineData(Head + "\"skins\":[],\"skinInUse\":\"concrete\",\"starterPack\":\"seen\",\"adsRemoved\":false,\"handedOut\":[\"\"]}", "$.handedOut")]
        [InlineData(Head + "\"skins\":[],\"skinInUse\":\"concrete\",\"starterPack\":\"seen\",\"adsRemoved\":false,\"handedOut\":[7]}", "$.handedOut")]
        [InlineData(Head + "\"skins\":[],\"skinInUse\":\"concrete\",\"starterPack\":\"seen\",\"adsRemoved\":false,\"handedOut\":[\"a1b2\",\"a1b2\"]}", "$.handedOut")]
        [InlineData(Head + "\"skins\":[],\"skinInUse\":\"concrete\",\"starterPack\":\"seen\",\"adsRemoved\":false,\"handedOut\":[\"p01\",\"p02\",\"p03\",\"p04\",\"p05\",\"p06\",\"p07\",\"p08\",\"p09\",\"p10\",\"p11\",\"p12\",\"p13\",\"p14\",\"p15\",\"p16\",\"p17\",\"p18\",\"p19\",\"p20\",\"p21\"]}", "$.handedOut")]
        [InlineData(Head + "\"skins\":[],\"skinInUse\":\"concrete\",\"starterPack\":\"seen\",\"adsRemoved\":false,\"starterPackMissingSince\":1798022400}", "$.starterPackMissingSince")]
        [InlineData(Head + "\"skins\":[],\"skinInUse\":\"slate\",\"starterPack\":\"bought\",\"adsRemoved\":false,\"spentCents\":199,\"lastPurchase\":1798022400,\"starterPackMissingSince\":-1}", "$.starterPackMissingSince")]
        [InlineData(Head + "\"skins\":[],\"skinInUse\":\"slate\",\"starterPack\":\"bought\",\"adsRemoved\":false,\"spentCents\":199,\"lastPurchase\":1798022400,\"removeAdsMissingSince\":1798022400}", "$.removeAdsMissingSince")]
        [InlineData(Head + "\"skins\":[],\"skinInUse\":\"concrete\",\"starterPack\":\"seen\",\"adsRemoved\":true,\"spentCents\":499,\"removeAdsMissingSince\":\"1798022400\"}", "$.removeAdsMissingSince")]
        public void A_text_with_a_fault_is_no_book_and_names_its_place(string text, string path)
        {
            FileLoadResult<ShopBook>.Invalid invalid = Assert.IsType<FileLoadResult<ShopBook>.Invalid>(ShopBookJson.Read(text));

            Assert.Contains(path, invalid.Problems.Select(problem => problem.Path));
        }

        /// <summary>The text's characters in order, which two texts of the same members in another order share.</summary>
        private static string Sorted(string text) => string.Concat(text.Order());
    }
}
