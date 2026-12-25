using System.Linq;
using CoveredLot.Core.Surveys;
using PuzzleCore.Json;
using SharedClient;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// What the phone keeps of the question whose fault a fail was (SurveyBookJson), format 1: a book is written and read back to
    /// the same, and a text with anything else in it is no book, at the path of its fault.
    /// </summary>
    public sealed class SurveyBookJsonTests
    {
        private const string Head = "{\"format\":\"covered-lot-survey\",\"formatVersion\":1";

        [Theory]
        [InlineData(0)]
        [InlineData(1_798_027_200)]
        public void A_book_reads_back_as_it_was_written(long lastAsked)
        {
            string text = SurveyBookJson.Write(new SurveyBook(new UtcInstant(lastAsked)));

            Assert.Equal(Head + ",\"lastAsked\":" + lastAsked.ToString(System.Globalization.CultureInfo.InvariantCulture) + "}", text);
            Assert.Equal(new UtcInstant(lastAsked), Assert.IsType<FileLoadResult<SurveyBook>.Loaded>(SurveyBookJson.Read(text)).Value.LastAsked);
        }

        [Theory]
        [InlineData("?", "$")]
        [InlineData("[]", "$")]
        [InlineData("{\"format\":\"covered-lot-tags\",\"formatVersion\":1,\"lastAsked\":1798027200}", "$.format")]
        [InlineData("{\"format\":\"covered-lot-survey\",\"formatVersion\":2,\"lastAsked\":1798027200}", "$.formatVersion")]
        [InlineData(Head + "}", "$.lastAsked")]
        [InlineData(Head + ",\"lastAsked\":-1}", "$.lastAsked")]
        [InlineData(Head + ",\"lastAsked\":\"1798027200\"}", "$.lastAsked")]
        [InlineData(Head + ",\"lastAsked\":1798027200,\"answer\":\"unfair\"}", "$.answer")]
        public void A_text_with_a_fault_is_no_book_and_names_its_place(string text, string path)
        {
            FileLoadResult<SurveyBook>.Invalid invalid = Assert.IsType<FileLoadResult<SurveyBook>.Invalid>(SurveyBookJson.Read(text));

            Assert.Contains(path, invalid.Problems.Select(problem => problem.Path));
        }
    }
}
