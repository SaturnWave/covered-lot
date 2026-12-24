using System.Linq;
using CoveredLot.Core.Languages;
using PuzzleCore.Json;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// What the phone keeps of the language the player chose (LanguageBookJson), format 1: a book of each language is written and
    /// read back to the same, and a text with anything else in it is no book, at the path of its fault.
    /// </summary>
    public sealed class LanguageBookJsonTests
    {
        [Fact]
        public void A_book_keeps_each_language_by_its_tag()
        {
            Assert.Equal("{\"format\":\"covered-lot-language\",\"formatVersion\":1,\"language\":\"pt-BR\"}", LanguageBookJson.Write(new LanguageBook(Language.BrazilianPortuguese)));
            Assert.All(LanguageRules.All, language =>
            {
                FileLoadResult<LanguageBook> read = LanguageBookJson.Read(LanguageBookJson.Write(new LanguageBook(language)));
                Assert.Equal(language, Assert.IsType<FileLoadResult<LanguageBook>.Loaded>(read).Value.Chosen);
            });
        }

        [Theory]
        [InlineData("?", "$")]
        [InlineData("{\"format\":\"covered-lot-tags\",\"formatVersion\":1,\"language\":\"fr\"}", "$.format")]
        [InlineData("{\"format\":\"covered-lot-language\",\"formatVersion\":2,\"language\":\"fr\"}", "$.formatVersion")]
        [InlineData("{\"format\":\"covered-lot-language\",\"formatVersion\":1}", "$.language")]
        [InlineData("{\"format\":\"covered-lot-language\",\"formatVersion\":1,\"language\":\"FR\"}", "$.language")]
        [InlineData("{\"format\":\"covered-lot-language\",\"formatVersion\":1,\"language\":\"tr\"}", "$.language")]
        [InlineData("{\"format\":\"covered-lot-language\",\"formatVersion\":1,\"language\":\"fr\",\"phone\":\"fr\"}", "$.phone")]
        public void A_text_with_a_fault_is_no_book_and_names_its_place(string text, string path)
        {
            FileLoadResult<LanguageBook>.Invalid invalid = Assert.IsType<FileLoadResult<LanguageBook>.Invalid>(LanguageBookJson.Read(text));

            Assert.Contains(path, invalid.Problems.Select(problem => problem.Path));
        }
    }
}
