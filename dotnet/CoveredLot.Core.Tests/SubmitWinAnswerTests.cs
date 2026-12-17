using System;
using CoveredLot.Core.Online;
using CoveredLot.Core.Session;
using CoveredLotCloud;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using PuzzleCore;
using PuzzleCore.Json;
using PuzzleCore.Randomness;
using PuzzleCore.Records;
using Xunit;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// SubmitWin's answer as the module writes it (Q171): an accepted answer holds the verdict, the level, the attempt's
    /// stars, the level's best and the total, and no refusal; a refused one holds the verdict and the refusal alone; and
    /// each, as the output of Cloud Code's reply, reads back on the phone with the same values.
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
        public void An_accepted_answer_reads_back_on_the_phone_with_the_same_values()
        {
            LevelRef level = Reference("greybox-jam-1-a", "greybox-jam-1-a-0000");
            var win = new WinVerdict.Accepted(level, default, StarRating.Two);
            BestStars best = BestStars.None.With(Id("greybox-jam-1-a-0001"), StarRating.One).With(level.Level, StarRating.Three);

            WinAnswer.Accepted read = Assert.IsType<WinAnswer.Accepted>(ReadBack(SubmitWinAnswer.Accepted(win, best)));

            Assert.Equal(level.Level, read.Level);
            Assert.Equal(StarRating.Two, read.Stars);
            Assert.Equal(StarRating.Three, read.LevelBest);
            Assert.Equal(4, read.TotalStars);
        }

        [Fact]
        public void Each_refused_answer_reads_back_on_the_phone_with_its_refusal()
        {
            foreach (Refusal reason in Enum.GetValues<Refusal>())
            {
                Assert.Equal(reason, Assert.IsType<WinAnswer.Refused>(ReadBack(SubmitWinAnswer.Refused(reason))).Reason);
            }
        }

        /// <summary>The answer as the phone reads it from Cloud Code's reply, whose output is the answer the module returned.</summary>
        private static WinAnswer ReadBack(SubmitWinAnswer answer)
        {
            string reply = new JObject { [WinAnswerJson.OutputMember] = JToken.FromObject(answer) }.ToString(Formatting.None);
            return WinAnswerJson.Read(reply) is FileLoadResult<WinAnswer>.Loaded loaded
                ? loaded.Value
                : throw new XunitException(reply + " does not read back on the phone.");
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
