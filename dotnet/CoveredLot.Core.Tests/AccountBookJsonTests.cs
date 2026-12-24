using System.Linq;
using CoveredLot.Core.Accounts;
using PuzzleCore;
using PuzzleCore.Json;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// What the phone keeps of the player's account online (AccountBookJson), format 1: its code, or that there is none; and a
    /// text with anything else in it is no book, at the path of its fault.
    /// </summary>
    public sealed class AccountBookJsonTests
    {
        private const string Head = "{\"format\":\"covered-lot-account\",\"formatVersion\":1";

        [Fact]
        public void A_phone_with_no_account_keeps_a_book_with_nothing_in_it()
        {
            string text = AccountBookJson.Write(AccountBook.Empty);

            Assert.Equal(Head + "}", text);
            Assert.False(Loaded(text).Code.HasValue);
        }

        [Fact]
        public void A_kept_code_reads_back_to_the_same_text()
        {
            const string Text = "{\"code\":\"WFGVJQQCMP\",\"format\":\"covered-lot-account\",\"formatVersion\":1}";

            AccountBook book = Loaded(Text);

            Assert.Equal(PlayerCode.Parse("WFGVJQQCMP"), book.Code);
            Assert.Equal(Text, AccountBookJson.Write(book));
        }

        [Theory]
        [InlineData("?", "$")]
        [InlineData("[]", "$")]
        [InlineData("{\"format\":\"covered-lot-lives\",\"formatVersion\":1}", "$.format")]
        [InlineData("{\"format\":\"covered-lot-account\",\"formatVersion\":2}", "$.formatVersion")]
        [InlineData(Head + ",\"code\":7}", "$.code")]
        [InlineData(Head + ",\"code\":\"WFGVJ-QQCMP\"}", "$.code")]
        [InlineData(Head + ",\"code\":\"7KQ4MXT9\"}", "$.code")]
        [InlineData(Head + ",\"code\":\"\"}", "$.code")]
        [InlineData(Head + ",\"id\":\"a\"}", "$.id")]
        public void A_text_with_a_fault_is_no_book_and_names_its_place(string text, string path)
        {
            FileLoadResult<AccountBook>.Invalid invalid = Assert.IsType<FileLoadResult<AccountBook>.Invalid>(AccountBookJson.Read(text));

            Assert.Contains(path, invalid.Problems.Select(problem => problem.Path));
        }

        private static AccountBook Loaded(string text) => Assert.IsType<FileLoadResult<AccountBook>.Loaded>(AccountBookJson.Read(text)).Value;
    }
}
