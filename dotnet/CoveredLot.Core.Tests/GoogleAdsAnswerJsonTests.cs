using System.Linq;
using CoveredLot.Core.Ads;
using PuzzleCore.Json;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>What the phone's piece for Google's ads writes, as the game reads it (GoogleAdsAnswerJson).</summary>
    public sealed class GoogleAdsAnswerJsonTests
    {
        [Theory]
        [InlineData(true, false, true, false)]
        [InlineData(false, true, false, true)]
        public void Consent_is_read_member_by_member(bool isAnswered, bool formIsDue, bool hasOptions, bool mayLoad)
        {
            var consent = Assert.IsType<GoogleAdsAnswer.Consent>(Read(
                "{\"says\":\"consent\",\"answered\":" + Json(isAnswered) + ",\"form\":" + Json(formIsDue) + ",\"options\":" + Json(hasOptions) + ",\"may-load\":" + Json(mayLoad) + "}"));

            Assert.Equal((isAnswered, formIsDue, hasOptions, mayLoad), (consent.IsAnswered, consent.FormIsDue, consent.HasOptions, consent.MayLoad));
        }

        [Theory]
        [InlineData("between-levels", AdKind.BetweenLevels)]
        [InlineData("rewarded", AdKind.Rewarded)]
        public void What_was_loaded_or_not_names_its_kind(string name, AdKind kind)
        {
            Assert.Equal(kind, Assert.IsType<GoogleAdsAnswer.Loaded>(Read("{\"says\":\"loaded\",\"ad\":\"" + name + "\"}")).Kind);
            Assert.Equal(kind, Assert.IsType<GoogleAdsAnswer.NoneLoaded>(Read("{\"says\":\"none\",\"ad\":\"" + name + "\"}")).Kind);
            Assert.Equal(name, GoogleAdsAnswerJson.NameOf(kind));
        }

        [Fact]
        public void The_words_about_the_ad_on_screen_are_read()
        {
            Assert.IsType<GoogleAdsAnswer.Opened>(Read("{\"says\":\"opened\"}"));
            Assert.IsType<GoogleAdsAnswer.Earned>(Read("{\"says\":\"earned\"}"));
            Assert.IsType<GoogleAdsAnswer.Closed>(Read("{\"says\":\"closed\"}"));
        }

        [Theory]
        [InlineData("", "$")]
        [InlineData("[]", "$")]
        [InlineData("{}", "$.says")]
        [InlineData("{\"says\":\"hello\"}", "$.says")]
        [InlineData("{\"says\":\"loaded\"}", "$.ad")]
        [InlineData("{\"says\":\"loaded\",\"ad\":\"banner\"}", "$.ad")]
        [InlineData("{\"says\":\"closed\",\"ad\":\"rewarded\"}", "$.ad")]
        [InlineData("{\"says\":\"consent\",\"answered\":true,\"form\":0,\"options\":true,\"may-load\":true}", "$.form")]
        [InlineData("{\"says\":\"consent\",\"answered\":true,\"form\":true,\"options\":true}", "$.may-load")]
        public void Anything_else_is_refused_with_the_path_of_what_is_wrong(string text, string path)
        {
            FileProblem[] problems = Assert.IsType<FileLoadResult<GoogleAdsAnswer>.Invalid>(GoogleAdsAnswerJson.Read(text)).Problems.ToArray();

            Assert.Equal(new[] { path }, problems.Select(problem => problem.Path));
        }

        private static GoogleAdsAnswer Read(string text) => Assert.IsType<FileLoadResult<GoogleAdsAnswer>.Loaded>(GoogleAdsAnswerJson.Read(text)).Value;

        private static string Json(bool value) => value ? "true" : "false";
    }
}
