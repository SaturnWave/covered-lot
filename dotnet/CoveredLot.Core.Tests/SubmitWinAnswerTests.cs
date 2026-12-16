using System;
using System.Linq;
using CoveredLot.Core.Session;
using CoveredLotCloud;
using Newtonsoft.Json;
using PuzzleCore;
using PuzzleCore.Randomness;
using PuzzleCore.Records;
using Xunit;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// SubmitWin's answer as the phone reads it (Q171): an accepted answer holds the verdict, the level, the attempt's
    /// stars, the level's best and the total, and no refusal; a refused one holds the verdict and the refusal alone; and
    /// every refusal has its own name, these six.
    /// </summary>
    public sealed class SubmitWinAnswerTests
    {
        [Fact]
        public void An_accepted_answer_holds_the_level_the_stars_the_level_s_best_and_the_total()
        {
            LevelRef level = Reference("greybox-jam-1-a", "greybox-jam-1-a-0000");
            var win = new WinVerdict.Accepted(level, default, StarRating.Two);
            BestStars best = BestStars.None.With(Id("greybox-jam-1-a-0001"), StarRating.One).With(level.Level, StarRating.Three);

            string answer = JsonConvert.SerializeObject(SubmitWinAnswer.Accepted(win, best));

            Assert.Equal("{\"verdict\":\"accepted\",\"level\":\"greybox-jam-1-a-0000\",\"stars\":2,\"levelBest\":3,\"totalStars\":4}", answer);
        }

        [Fact]
        public void A_refused_answer_holds_the_refusal_alone()
        {
            Assert.Equal("{\"verdict\":\"refused\",\"refusal\":\"invalid-replay\"}", JsonConvert.SerializeObject(SubmitWinAnswer.Refused(Refusal.InvalidReplay)));
        }

        [Fact]
        public void Every_refusal_has_its_own_name()
        {
            Assert.Equal(
                new[] { "malformed", "unsupported-version", "unknown-level", "not-campaign", "invalid-replay", "not-won" },
                Enum.GetValues<Refusal>().Select(SubmitWinAnswer.WireName));
        }

        private static LevelRef Reference(string pack, string level) => new(
            PackId.Parse(pack).TryGet(out PackId id) ? id : throw new XunitException(pack + " is no pack id."),
            Id(level),
            LevelFingerprint.Parse(new string('a', LevelFingerprint.Length)).TryGet(out LevelFingerprint fingerprint)
                ? fingerprint
                : throw new XunitException("No fingerprint."));

        private static LevelId Id(string text) => LevelId.Parse(text).TryGet(out LevelId id) ? id : throw new XunitException(text + " is no level id.");
    }
}
