using System.Linq;
using CoveredLot.Core.Progress;
using CoveredLot.Core.Tests.Support;
using PuzzleCore;
using PuzzleCore.Json;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// What the phone keeps of its link with the copy of the player's progress (LinkBookJson), format 1: every book there can be
    /// is written and read back to the same text, and a text with anything else in it is no book, at the path of its fault. A
    /// phone without a name is never linked, and one that is linked no more keeps its name.
    /// </summary>
    public sealed class LinkBookJsonTests
    {
        private const string Foot = "\"format\":\"covered-lot-link\",\"formatVersion\":1";
        private const string Phone = ",\"phone\":\"0123456789abcdef0123456789abcdef\"}";

        [Theory]
        [InlineData("{" + Foot + "}", LinkState.NotLinked, false)]
        [InlineData("{" + Foot + Phone, LinkState.NotLinked, true)]
        [InlineData("{" + Foot + ",\"link\":\"not-met\"" + Phone, LinkState.NotMet, true)]
        [InlineData("{" + Foot + ",\"link\":\"met\"" + Phone, LinkState.Met, true)]
        public void A_kept_book_reads_back_to_the_same_text(string text, LinkState state, bool hasName)
        {
            LinkBook book = Assert.IsType<FileLoadResult<LinkBook>.Loaded>(LinkBookJson.Read(text)).Value;

            Assert.Equal((state, hasName), (book.State, book.Phone.HasValue));
            Assert.Equal(text, LinkBookJson.Write(book));
        }

        [Fact]
        public void The_book_of_a_phone_that_was_never_linked_says_nothing()
        {
            Assert.Equal("{" + Foot + "}", LinkBookJson.Write(LinkBook.Empty));
            Assert.Equal((LinkState.NotLinked, Option.None<PhoneId>()), (LinkBook.Empty.State, LinkBook.Empty.Phone));
        }

        [Theory]
        [InlineData("?", "$")]
        [InlineData("[]", "$")]
        [InlineData("{\"format\":\"covered-lot-tags\",\"formatVersion\":1}", "$.format")]
        [InlineData("{\"format\":\"covered-lot-link\",\"formatVersion\":2}", "$.formatVersion")]
        [InlineData("{" + Foot + ",\"link\":\"met\"}", "$.link")]
        [InlineData("{" + Foot + ",\"link\":\"not-linked\"" + Phone, "$.link")]
        [InlineData("{" + Foot + ",\"link\":true" + Phone, "$.link")]
        [InlineData("{" + Foot + ",\"phone\":\"0123456789abcdef\"}", "$.phone")]
        [InlineData("{" + Foot + ",\"phone\":\"0123456789ABCDEF0123456789ABCDEF\"}", "$.phone")]
        [InlineData("{" + Foot + ",\"phone\":7}", "$.phone")]
        [InlineData("{" + Foot + ",\"gold\":2100}", "$.gold")]
        public void A_text_with_a_fault_is_no_book_and_names_its_place(string text, string path)
        {
            FileLoadResult<LinkBook>.Invalid invalid = Assert.IsType<FileLoadResult<LinkBook>.Invalid>(LinkBookJson.Read(text));

            Assert.Contains(path, invalid.Problems.Select(problem => problem.Path));
        }

        [Fact]
        public void A_name_is_kept_as_it_is_written()
        {
            string text = "{" + Foot + ",\"phone\":\"" + SampleCopies.Phone('7') + "\"}";

            LinkBook book = Assert.IsType<FileLoadResult<LinkBook>.Loaded>(LinkBookJson.Read(text)).Value;

            Assert.Equal(Option.Some(CampaignPhone.IdOf('7')), book.Phone);
        }
    }
}
