using System.Linq;
using CoveredLot.Core.Online;
using CoveredLot.Core.Progress;
using CoveredLot.Core.Tests.Support;
using Newtonsoft.Json;
using PuzzleCore;
using PuzzleCore.Json;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The phone's reader of GetProgress's and KeepProgress's answer: a copy, a name and a sign, each only where the server has
    /// one, and every fault at its path. A copy that does not read is one fault, which names the places in the copy and nothing of
    /// what stands there.
    /// </summary>
    public sealed class ProgressAnswerJsonTests
    {
        private static readonly string Copy = SampleCopies.Text(next: 2, stars: "32", unaided: "11");

        [Fact]
        public void An_answer_holds_the_copy_the_name_and_the_sign_where_the_server_has_them()
        {
            ProgressAnswer whole = Read("{\"copy\":" + JsonConvert.ToString(Copy) + ",\"name\":[3,21],\"sign\":\"snail\"}");
            ProgressAnswer plain = Read("{\"name\":[3,21]}");
            ProgressAnswer nothing = Read("{}");

            Assert.Equal(Copy, ProgressCopyJson.Write(whole.Copy.Or(SampleCopies.Read(SampleCopies.Text()))));
            Assert.Equal(
                new[] { Option.Some(Badges.Of(3, 21, PlayerSign.Snail)), Option.Some(Badges.Of(3, 21)), Option.None<PlayerBadge>() },
                new[] { whole.Badge, plain.Badge, nothing.Badge });
            Assert.Equal((false, false), (plain.Copy.HasValue, nothing.Copy.HasValue));
        }

        [Theory]
        [InlineData("{\"copy\":7}", "$.output.copy")]
        [InlineData("{\"copy\":\"\"}", "$.output.copy")]
        [InlineData("{\"name\":[3]}", "$.output.name")]
        [InlineData("{\"name\":[3,70000]}", "$.output.name[1]")]
        [InlineData("{\"name\":[3,21],\"sign\":\"dog\"}", "$.output.sign")]
        [InlineData("{\"sign\":\"snail\"}", "$.output.sign")]
        [InlineData("{\"player\":\"abc\"}", "$.output.player")]
        [InlineData("[]", "$.output")]
        public void An_answer_with_a_fault_is_none_and_names_its_place(string answer, string path) => Assert.Equal(path, Assert.Single(FaultsOf(answer)).Path);

        [Fact]
        public void A_copy_that_does_not_read_is_told_by_the_places_of_its_faults_alone()
        {
            string faulty = Copy.Replace("\"stars\":\"32\"", "\"stars\":\"98\"", System.StringComparison.Ordinal);

            FileProblem fault = Assert.Single(FaultsOf("{\"copy\":" + JsonConvert.ToString(faulty) + "}"));

            Assert.Equal(("$.output.copy", "does not read at $.stars"), (fault.Path, fault.Message));
        }

        private static ProgressAnswer Read(string answer) => PhoneLine.Read(ProgressAnswerJson.Read(ReplyWith(answer)));

        private static FileProblem[] FaultsOf(string answer) =>
            Assert.IsType<FileLoadResult<ProgressAnswer>.Invalid>(ProgressAnswerJson.Read(ReplyWith(answer))).Problems.ToArray();

        private static string ReplyWith(string answer) => "{\"output\":" + answer + "}";
    }
}
