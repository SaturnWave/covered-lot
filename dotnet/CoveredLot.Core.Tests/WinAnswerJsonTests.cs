using System;
using System.Globalization;
using System.Linq;
using CoveredLot.Core.Online;
using CoveredLot.Core.Session;
using PuzzleCore;
using PuzzleCore.Json;
using Xunit;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// SubmitWin's answer as the phone reads it from Cloud Code's reply (Q171). Every refusal has its own name, these six,
    /// each name reads back as its refusal, and no other text names one, whatever its case. An accepted answer reads with
    /// its level and stars at the edges of their ranges; the reply's members other than its output are Cloud Code's and are
    /// left alone; and a reply out of the contract is invalid at the path of its fault: text that is not JSON, a reply with
    /// no output object, an unknown verdict, stars missing, of another type or out of 1..3, a level's best below the
    /// attempt's stars, a total below the level's best or beyond an int, a level that is no level id, an unknown refusal,
    /// and a member of the other verdict or of neither.
    /// </summary>
    public sealed class WinAnswerJsonTests
    {
        [Fact]
        public void Every_refusal_has_its_own_name_these_six()
        {
            Assert.Equal(
                new[] { "malformed", "unsupported-version", "unknown-level", "not-campaign", "invalid-replay", "not-won" },
                Enum.GetValues<Refusal>().Select(WinAnswerJson.NameOf));
        }

        [Fact]
        public void Each_name_reads_back_as_its_refusal()
        {
            foreach (Refusal reason in Enum.GetValues<Refusal>())
            {
                Assert.Equal(Option.Some(reason), WinAnswerJson.RefusalNamed(WinAnswerJson.NameOf(reason)));
            }
        }

        [Theory]
        [InlineData("")]
        [InlineData("INVALID-REPLAY")]
        [InlineData("Not-Won")]
        [InlineData("not_won")]
        [InlineData("NotWon")]
        [InlineData(" not-won")]
        public void No_other_text_names_a_refusal(string text)
        {
            Assert.Equal(Option.None<Refusal>(), WinAnswerJson.RefusalNamed(text));
        }

        [Fact]
        public void A_value_outside_the_refusals_has_no_name()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => WinAnswerJson.NameOf((Refusal)Enum.GetValues<Refusal>().Length));
        }

        [Theory]
        [InlineData(1, 1, 1)]
        [InlineData(1, 3, 3)]
        [InlineData(2, 3, 5)]
        [InlineData(3, 3, 3)]
        [InlineData(3, 3, int.MaxValue)]
        public void An_accepted_answer_reads_with_its_level_and_stars_at_the_edges_of_their_ranges(int stars, int levelBest, int totalStars)
        {
            string answer = "{\"verdict\":\"accepted\",\"level\":\"greybox-jam-1-a-0000\",\"stars\":" + Text(stars)
                + ",\"levelBest\":" + Text(levelBest) + ",\"totalStars\":" + Text(totalStars) + "}";

            WinAnswer.Accepted accepted = Assert.IsType<WinAnswer.Accepted>(Loaded("{\"output\":" + answer + "}"));

            Assert.Equal("greybox-jam-1-a-0000", accepted.Level.Value);
            Assert.Equal((StarRating)stars, accepted.Stars);
            Assert.Equal((StarRating)levelBest, accepted.LevelBest);
            Assert.Equal(totalStars, accepted.TotalStars);
        }

        [Fact]
        public void The_reply_s_members_other_than_its_output_are_Cloud_Code_s_and_are_left_alone()
        {
            string reply = "{\"logs\":[\"a line\"],\"output\":{\"verdict\":\"refused\",\"refusal\":\"not-won\"},\"status\":{\"code\":200}}";

            Assert.Equal(Refusal.NotWon, Assert.IsType<WinAnswer.Refused>(Loaded(reply)).Reason);
        }

        [Theory]
        [InlineData("?", "$")]
        [InlineData("[]", "$")]
        [InlineData("{}", "$.output")]
        [InlineData("{\"output\":[]}", "$.output")]
        [InlineData("{\"output\":{}}", "$.output.verdict")]
        [InlineData("{\"output\":{\"verdict\":\"Accepted\",\"level\":\"greybox-jam-1-a-0000\",\"stars\":2,\"levelBest\":3,\"totalStars\":5}}", "$.output.verdict")]
        [InlineData("{\"output\":{\"verdict\":\"accepted\",\"level\":\"greybox-jam-1-a-0000\",\"levelBest\":3,\"totalStars\":5}}", "$.output.stars")]
        [InlineData("{\"output\":{\"verdict\":\"accepted\",\"level\":\"greybox-jam-1-a-0000\",\"stars\":\"2\",\"levelBest\":3,\"totalStars\":5}}", "$.output.stars")]
        [InlineData("{\"output\":{\"verdict\":\"accepted\",\"level\":\"greybox-jam-1-a-0000\",\"stars\":0,\"levelBest\":3,\"totalStars\":5}}", "$.output.stars")]
        [InlineData("{\"output\":{\"verdict\":\"accepted\",\"level\":\"greybox-jam-1-a-0000\",\"stars\":4,\"levelBest\":3,\"totalStars\":5}}", "$.output.stars")]
        [InlineData("{\"output\":{\"verdict\":\"accepted\",\"level\":\"greybox-jam-1-a-0000\",\"stars\":2,\"levelBest\":1,\"totalStars\":5}}", "$.output.levelBest")]
        [InlineData("{\"output\":{\"verdict\":\"accepted\",\"level\":\"greybox-jam-1-a-0000\",\"stars\":2,\"levelBest\":3,\"totalStars\":2}}", "$.output.totalStars")]
        [InlineData("{\"output\":{\"verdict\":\"accepted\",\"level\":\"greybox-jam-1-a-0000\",\"stars\":2,\"levelBest\":3,\"totalStars\":2147483648}}", "$.output.totalStars")]
        [InlineData("{\"output\":{\"verdict\":\"accepted\",\"level\":\"Greybox-Jam-1-A-0000\",\"stars\":2,\"levelBest\":3,\"totalStars\":5}}", "$.output.level")]
        [InlineData("{\"output\":{\"verdict\":\"accepted\",\"level\":\"greybox-jam-1-a-0000\",\"stars\":2,\"levelBest\":3,\"totalStars\":5,\"refusal\":\"not-won\"}}", "$.output.refusal")]
        [InlineData("{\"output\":{\"verdict\":\"accepted\",\"level\":\"greybox-jam-1-a-0000\",\"stars\":2,\"levelBest\":3,\"totalStars\":5,\"bonus\":1}}", "$.output.bonus")]
        [InlineData("{\"output\":{\"verdict\":\"refused\"}}", "$.output.refusal")]
        [InlineData("{\"output\":{\"verdict\":\"refused\",\"refusal\":\"INVALID-REPLAY\"}}", "$.output.refusal")]
        [InlineData("{\"output\":{\"verdict\":\"refused\",\"refusal\":\"not-won\",\"level\":\"greybox-jam-1-a-0000\"}}", "$.output.level")]
        public void A_reply_out_of_the_contract_is_invalid_at_the_path_of_its_fault(string reply, string path)
        {
            FileLoadResult<WinAnswer>.Invalid invalid = Assert.IsType<FileLoadResult<WinAnswer>.Invalid>(WinAnswerJson.Read(reply));

            Assert.Equal(new[] { path }, invalid.Problems.Select(problem => problem.Path));
        }

        private static WinAnswer Loaded(string reply) =>
            WinAnswerJson.Read(reply) switch
            {
                FileLoadResult<WinAnswer>.Loaded loaded => loaded.Value,
                FileLoadResult<WinAnswer>.Invalid invalid => throw new XunitException(
                    reply + " does not read: " + string.Join("; ", invalid.Problems.Select(problem => problem.Path + " " + problem.Message))),
                var other => throw new XunitException(reply + " reads as " + other.GetType().Name + "."),
            };

        private static string Text(int value) => value.ToString(CultureInfo.InvariantCulture);
    }
}
