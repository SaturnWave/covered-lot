using System.Linq;
using CoveredLot.Core.Accounts;
using PuzzleCore;
using PuzzleCore.Json;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>What the phone's piece for Google Play Games says to the game (PlayGamesAnswerJson): the code of a player who is signed in there, or that nobody is.</summary>
    public sealed class PlayGamesAnswerJsonTests
    {
        /// <summary>The slash as Android writes it.</summary>
        [Theory]
        [InlineData(@"{""says"":""code"",""code"":""4\/0Ab_CD-12""}")]
        [InlineData(@"{""code"":""4/0Ab_CD-12"",""says"":""code""}")]
        public void A_player_who_is_signed_in_there_comes_with_a_code(string line)
        {
            Assert.Equal(Option.Some("4/0Ab_CD-12"), CodeIn(line));
        }

        [Theory]
        [InlineData(@"{""says"":""none""}")]
        [InlineData(@"{""says"":""code"",""code"":""""}")]
        [InlineData(@"{""says"":""code"",""code"":""two words""}")]
        public void Without_a_code_that_is_one_the_player_is_not_signed_in(string line)
        {
            Assert.Equal(Option.None<string>(), CodeIn(line));
        }

        [Theory]
        [InlineData("", "$")]
        [InlineData("none", "$")]
        [InlineData("[]", "$")]
        [InlineData("{}", "$.says")]
        [InlineData(@"{""says"":""code""}", "$.code")]
        [InlineData(@"{""says"":""code"",""code"":4}", "$.code")]
        [InlineData(@"{""says"":""signed-in"",""code"":""a-secret""}", "$.says $.code")]
        [InlineData(@"{""says"":""none"",""code"":""a-secret""}", "$.code")]
        public void Anything_else_is_a_fault_that_names_its_place_and_not_the_code(string line, string places)
        {
            FileLoadResult<PlayGamesAnswer>.Invalid invalid = Assert.IsType<FileLoadResult<PlayGamesAnswer>.Invalid>(PlayGamesAnswerJson.Read(line));

            Assert.Equal(places.Split(' ').Order(), invalid.Problems.Select(problem => problem.Path).Order());
            Assert.DoesNotContain(invalid.Problems, problem => problem.Message.Contains("a-secret", System.StringComparison.Ordinal));
        }

        /// <summary>The text of the code in the answer.</summary>
        private static Option<string> CodeIn(string line)
        {
            PlayGamesAnswer answer = Assert.IsType<FileLoadResult<PlayGamesAnswer>.Loaded>(PlayGamesAnswerJson.Read(line)).Value;
            return answer.Code.TryGet(out PlayGamesCode? code) ? Option.Some(code.Text) : Option.None<string>();
        }
    }
}
