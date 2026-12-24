using System;
using System.Linq;
using CoveredLot.Core.Tags;
using PuzzleCore.Json;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// What the phone keeps of the kinds of tags the player knows (TagBookJson), format 1: every book there can be is written
    /// and read back to the same, and a text with anything else in it is no book, at the path of its fault.
    /// </summary>
    public sealed class TagBookJsonTests
    {
        private const string Head = "{\"explained\":[";
        private const string Foot = "],\"format\":\"covered-lot-tags\",\"formatVersion\":1}";

        [Theory]
        [InlineData("")]
        [InlineData("\"not\"", TagKind.NotAColour)]
        [InlineData("\"not\",\"touches\"", TagKind.TouchesAColour, TagKind.NotAColour)]
        [InlineData("\"not\",\"sameAsAhead\",\"differsFromAhead\",\"touches\"", TagKind.NotAColour, TagKind.SameAsAhead, TagKind.DiffersFromAhead, TagKind.TouchesAColour)]
        public void A_book_names_its_kinds_in_their_order_whichever_the_player_met_first(string names, params TagKind[] met)
        {
            TagBook book = met.Aggregate(TagBook.Empty, (known, kind) => known.With(kind));

            Assert.Equal(Head + names + Foot, TagBookJson.Write(book));
            Assert.Equal(met.Order(), Assert.IsType<FileLoadResult<TagBook>.Loaded>(TagBookJson.Read(Head + names + Foot)).Value.Explained);
        }

        [Fact]
        public void A_kind_read_twice_stands_in_the_book_once()
        {
            TagBook book = TagBook.Empty.With(TagKind.SameAsAhead).With(TagKind.SameAsAhead);

            Assert.Equal(TagKind.SameAsAhead, Assert.Single(book.Explained));
            Assert.True(book.Has(TagKind.SameAsAhead));
            Assert.False(book.Has(TagKind.DiffersFromAhead));
        }

        [Theory]
        [InlineData("?", "$")]
        [InlineData("[]", "$")]
        [InlineData("{\"explained\":[],\"format\":\"covered-lot-insight\",\"formatVersion\":1}", "$.format")]
        [InlineData("{\"explained\":[],\"format\":\"covered-lot-tags\",\"formatVersion\":2}", "$.formatVersion")]
        [InlineData("{\"format\":\"covered-lot-tags\",\"formatVersion\":1}", "$.explained")]
        [InlineData("{\"explained\":\"not\",\"format\":\"covered-lot-tags\",\"formatVersion\":1}", "$.explained")]
        [InlineData(Head + "3" + Foot, "$.explained")]
        [InlineData(Head + "\"Not\"" + Foot, "$.explained")]
        [InlineData(Head + "\"not\",\"not\"" + Foot, "$.explained")]
        [InlineData(Head + "\"touches\",\"not\"" + Foot, "$.explained")]
        [InlineData("{\"explained\":[],\"format\":\"covered-lot-tags\",\"formatVersion\":1,\"gold\":2100}", "$.gold")]
        public void A_text_with_a_fault_is_no_book_and_names_its_place(string text, string path)
        {
            FileLoadResult<TagBook>.Invalid invalid = Assert.IsType<FileLoadResult<TagBook>.Invalid>(TagBookJson.Read(text));

            Assert.Contains(path, invalid.Problems.Select(problem => problem.Path));
        }

        [Fact]
        public void The_book_has_a_name_for_every_kind()
        {
            Assert.Equal(Enum.GetValues<TagKind>(), TagKinds.All);
            Assert.All(TagKinds.All, kind => Assert.NotEqual(TagBookJson.Write(TagBook.Empty), TagBookJson.Write(TagBook.Empty.With(kind))));
        }
    }
}
