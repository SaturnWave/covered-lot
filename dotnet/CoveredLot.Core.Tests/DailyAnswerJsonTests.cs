using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Online;
using CoveredLot.Core.Session;
using CoveredLot.Core.Tests.Support;
using CoveredLotCloud;
using Newtonsoft.Json;
using PuzzleCore;
using PuzzleCore.Json;
using PuzzleCore.Randomness;
using PuzzleCore.Records;
using Xunit;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The Daily Lot's answers as the phone reads them from Cloud Code's reply (Q182). Every refusal and every end has its own
    /// name, which reads back, and no other text names one. Each answer the module writes reads back to the same answer: the
    /// board with its day's level and fingerprint, the result, and the day's figures with the wins at each peak. A reply out
    /// of the contract is invalid at the path of its fault: an unknown state or verdict, a member missing, of another type,
    /// out of its range or of another case, a day that is no day's key, a text that is no level's, a win below the par, a
    /// refusal or end no name gives, and figures whose counts do not add up.
    /// </summary>
    public sealed class DailyAnswerJsonTests
    {
        private const string TextToken = "TEXT";

        [Fact]
        public void Every_refusal_has_its_own_name_these_nine_in_DailyRefusal_s_order()
        {
            Assert.Equal(
                new[] { "malformed", "unsupported-version", "not-daily", "too-late", "unknown-board", "not-opened", "already-counted", "invalid-replay", "not-finished" },
                Enum.GetValues<DailyRefusal>().Select(DailyAnswerJson.NameOf));
        }

        [Fact]
        public void Every_end_has_its_own_name_these_three()
        {
            Assert.Equal(new[] { "won", "failed", "conceded" }, Enum.GetValues<DailyEnd>().Select(DailyAnswerJson.NameOf));
        }

        [Fact]
        public void Each_name_reads_back_as_its_refusal_or_end()
        {
            Assert.All(Enum.GetValues<DailyRefusal>(), reason => Assert.Equal(Option.Some(reason), DailyAnswerJson.RefusalNamed(DailyAnswerJson.NameOf(reason))));
            Assert.All(Enum.GetValues<DailyEnd>(), end => Assert.Equal(Option.Some(end), DailyAnswerJson.EndNamed(DailyAnswerJson.NameOf(end))));
        }

        [Theory]
        [InlineData("")]
        [InlineData("Too-Late")]
        [InlineData("too_late")]
        [InlineData("TooLate")]
        [InlineData(" too-late")]
        [InlineData("won")]
        public void No_other_text_names_a_refusal(string text)
        {
            Assert.Equal(Option.None<DailyRefusal>(), DailyAnswerJson.RefusalNamed(text));
        }

        [Theory]
        [InlineData("")]
        [InlineData("Won")]
        [InlineData("lost")]
        [InlineData("too-late")]
        public void No_other_text_names_an_end(string text)
        {
            Assert.Equal(Option.None<DailyEnd>(), DailyAnswerJson.EndNamed(text));
        }

        [Fact]
        public void A_value_outside_the_refusals_or_the_ends_has_no_name()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => DailyAnswerJson.NameOf((DailyRefusal)Enum.GetValues<DailyRefusal>().Length));
            Assert.Throws<ArgumentOutOfRangeException>(() => DailyAnswerJson.NameOf((DailyEnd)Enum.GetValues<DailyEnd>().Length));
        }

        [Fact]
        public void An_open_answer_reads_back_to_the_board_named_as_the_day_s_level_with_the_board_s_fingerprint()
        {
            DailyBoard board = DailyBoards.Board(0);

            DailyAnswer.Open open = Assert.IsType<DailyAnswer.Open>(LoadedDaily(Reply(GetDailyAnswer.Open(Day("2026-12-17"), board))));

            AssertServed(board, "2026-12-17", open.Board);
        }

        [Fact]
        public void A_counted_answer_reads_back_to_the_board_the_result_and_the_figures()
        {
            DailyBoard board = DailyBoards.Board(1);
            int par = board.Par.Bays.Value;
            DailyFigures figures = DailyFigures.Of(new[]
            {
                FiguresPart.Zero.WithOneMoreOpened().WithOneMoreOpened().With(Result(DailyEnd.Won, par + 2, par)),
                FiguresPart.Zero.WithOneMoreOpened().With(Result(DailyEnd.Won, par, par)).With(Result(DailyEnd.Conceded, 1, par)),
            });

            DailyAnswer.Counted counted = Assert.IsType<DailyAnswer.Counted>(
                LoadedDaily(Reply(GetDailyAnswer.Counted(Day("2026-12-16"), board, Result(DailyEnd.Won, par + 2, par), figures))));

            AssertServed(board, "2026-12-16", counted.Board);
            AssertResult((DailyEnd.Won, par + 2, par), counted.Result);
            AssertTally((3, 2, 0, 1), new[] { (par, 1), (par + 2, 1) }, counted.Figures);
        }

        [Fact]
        public void A_no_board_answer_reads_back()
        {
            Assert.IsType<DailyAnswer.NoBoard>(LoadedDaily(Reply(GetDailyAnswer.NoBoard())));
        }

        [Fact]
        public void A_counted_record_answer_reads_back_to_the_result_and_the_figures()
        {
            DailyFigures figures = DailyFigures.Of(new[] { FiguresPart.Zero.WithOneMoreOpened().WithOneMoreOpened().With(Result(DailyEnd.Failed, 9, 4)) });

            DailyRecordAnswer.Counted counted = Assert.IsType<DailyRecordAnswer.Counted>(
                LoadedRecordAnswer(Reply(SubmitDailyAnswer.Counted(Result(DailyEnd.Failed, 9, 4), figures))));

            AssertResult((DailyEnd.Failed, 9, 4), counted.Result);
            AssertTally((2, 0, 1, 0), Array.Empty<(int, int)>(), counted.Figures);
        }

        [Fact]
        public void A_refused_record_answer_reads_back_to_the_same_refusal()
        {
            Assert.All(Enum.GetValues<DailyRefusal>(), reason => Assert.Equal(reason,
                Assert.IsType<DailyRecordAnswer.Refused>(LoadedRecordAnswer(Reply(SubmitDailyAnswer.Refused(reason)))).Reason));
        }

        [Fact]
        public void The_reply_s_members_other_than_its_output_are_Cloud_Code_s_and_are_left_alone()
        {
            string reply = "{\"logs\":[\"a line\"],\"output\":{\"verdict\":\"refused\",\"refusal\":\"too-late\"},\"status\":{\"code\":200}}";

            Assert.Equal(DailyRefusal.TooLate, Assert.IsType<DailyRecordAnswer.Refused>(LoadedRecordAnswer(reply)).Reason);
        }

        [Theory]
        [InlineData("?", "$")]
        [InlineData("{}", "$.output")]
        [InlineData("{\"output\":[]}", "$.output")]
        [InlineData("{\"output\":{}}", "$.output.state")]
        [InlineData("{\"output\":{\"state\":\"Open\",\"day\":\"2026-12-17\",\"text\":TEXT,\"par\":4}}", "$.output.state")]
        [InlineData("{\"output\":{\"state\":\"open\",\"text\":TEXT,\"par\":4}}", "$.output.day")]
        [InlineData("{\"output\":{\"state\":\"open\",\"day\":\"2026-12-1\",\"text\":TEXT,\"par\":4}}", "$.output.day")]
        [InlineData("{\"output\":{\"state\":\"open\",\"day\":\"2026-12-17\",\"par\":4}}", "$.output.text")]
        [InlineData("{\"output\":{\"state\":\"open\",\"day\":\"2026-12-17\",\"text\":\"no level\",\"par\":4}}", "$.output.text")]
        [InlineData("{\"output\":{\"state\":\"open\",\"day\":\"2026-12-17\",\"text\":TEXT}}", "$.output.par")]
        [InlineData("{\"output\":{\"state\":\"open\",\"day\":\"2026-12-17\",\"text\":TEXT,\"par\":-1}}", "$.output.par")]
        [InlineData("{\"output\":{\"state\":\"open\",\"day\":\"2026-12-17\",\"text\":TEXT,\"par\":\"4\"}}", "$.output.par")]
        [InlineData("{\"output\":{\"state\":\"open\",\"day\":\"2026-12-17\",\"text\":TEXT,\"par\":4,\"end\":\"won\"}}", "$.output.end")]
        [InlineData("{\"output\":{\"state\":\"no-board\",\"day\":\"2026-12-17\"}}", "$.output.day")]
        [InlineData("{\"output\":{\"state\":\"counted\",\"day\":\"2026-12-17\",\"text\":TEXT,\"par\":4,\"peak\":5,\"figures\":{\"opened\":1,\"won\":0,\"failed\":1,\"conceded\":0,\"peaks\":{}}}}", "$.output.end")]
        [InlineData("{\"output\":{\"state\":\"counted\",\"day\":\"2026-12-17\",\"text\":TEXT,\"par\":4,\"end\":\"lost\",\"peak\":5,\"figures\":{\"opened\":1,\"won\":0,\"failed\":1,\"conceded\":0,\"peaks\":{}}}}", "$.output.end")]
        [InlineData("{\"output\":{\"state\":\"counted\",\"day\":\"2026-12-17\",\"text\":TEXT,\"par\":4,\"end\":\"won\",\"peak\":3,\"figures\":{\"opened\":1,\"won\":1,\"failed\":0,\"conceded\":0,\"peaks\":{\"3\":1}}}}", "$.output.peak")]
        [InlineData("{\"output\":{\"state\":\"counted\",\"day\":\"2026-12-17\",\"text\":TEXT,\"par\":4,\"end\":\"failed\",\"peak\":5}}", "$.output.figures")]
        [InlineData("{\"output\":{\"state\":\"counted\",\"day\":\"2026-12-17\",\"text\":TEXT,\"par\":4,\"end\":\"failed\",\"peak\":5,\"figures\":{\"opened\":1,\"won\":0,\"failed\":1,\"peaks\":{}}}}", "$.output.figures.conceded")]
        [InlineData("{\"output\":{\"state\":\"counted\",\"day\":\"2026-12-17\",\"text\":TEXT,\"par\":4,\"end\":\"failed\",\"peak\":5,\"figures\":{\"opened\":1,\"won\":0,\"failed\":1,\"conceded\":0,\"peaks\":{},\"more\":1}}}", "$.output.figures.more")]
        [InlineData("{\"output\":{\"state\":\"counted\",\"day\":\"2026-12-17\",\"text\":TEXT,\"par\":4,\"end\":\"failed\",\"peak\":5,\"figures\":{\"opened\":0,\"won\":0,\"failed\":1,\"conceded\":0,\"peaks\":{}}}}", "$.output.figures.opened")]
        [InlineData("{\"output\":{\"state\":\"counted\",\"day\":\"2026-12-17\",\"text\":TEXT,\"par\":4,\"end\":\"won\",\"peak\":4,\"figures\":{\"opened\":2,\"won\":1,\"failed\":0,\"conceded\":0,\"peaks\":{\"4\":2}}}}", "$.output.figures.peaks")]
        [InlineData("{\"output\":{\"state\":\"counted\",\"day\":\"2026-12-17\",\"text\":TEXT,\"par\":4,\"end\":\"won\",\"peak\":4,\"figures\":{\"opened\":1,\"won\":1,\"failed\":0,\"conceded\":0,\"peaks\":{\"4\":0}}}}", "$.output.figures.peaks.4")]
        [InlineData("{\"output\":{\"state\":\"counted\",\"day\":\"2026-12-17\",\"text\":TEXT,\"par\":4,\"end\":\"won\",\"peak\":4,\"figures\":{\"opened\":1,\"won\":1,\"failed\":0,\"conceded\":0,\"peaks\":{\"04\":1}}}}", "$.output.figures.peaks.04")]
        public void A_GetDaily_reply_out_of_the_contract_is_invalid_at_the_path_of_its_fault(string reply, string path)
        {
            FileLoadResult<DailyAnswer>.Invalid invalid = Assert.IsType<FileLoadResult<DailyAnswer>.Invalid>(DailyAnswerJson.ReadDaily(WithText(reply)));

            Assert.Equal(new[] { path }, invalid.Problems.Select(problem => problem.Path));
        }

        [Theory]
        [InlineData("{\"output\":{\"verdict\":\"accepted\"}}", "$.output.verdict")]
        [InlineData("{\"output\":{\"verdict\":\"refused\"}}", "$.output.refusal")]
        [InlineData("{\"output\":{\"verdict\":\"refused\",\"refusal\":\"Too-Late\"}}", "$.output.refusal")]
        [InlineData("{\"output\":{\"verdict\":\"refused\",\"refusal\":\"too-late\",\"peak\":5}}", "$.output.peak")]
        [InlineData("{\"output\":{\"verdict\":\"counted\",\"end\":\"failed\",\"peak\":5,\"figures\":{\"opened\":1,\"won\":0,\"failed\":1,\"conceded\":0,\"peaks\":{}}}}", "$.output.par")]
        [InlineData("{\"output\":{\"verdict\":\"counted\",\"end\":\"failed\",\"peak\":5,\"par\":4,\"figures\":{\"opened\":1,\"won\":0,\"failed\":1,\"conceded\":0,\"peaks\":{}},\"refusal\":\"too-late\"}}", "$.output.refusal")]
        [InlineData("{\"output\":{\"verdict\":\"counted\",\"end\":\"failed\",\"peak\":5,\"par\":4,\"figures\":{\"opened\":1,\"won\":1,\"failed\":1,\"conceded\":0,\"peaks\":{\"5\":1}}}}", "$.output.figures.opened")]
        public void A_SubmitDaily_reply_out_of_the_contract_is_invalid_at_the_path_of_its_fault(string reply, string path)
        {
            FileLoadResult<DailyRecordAnswer>.Invalid invalid = Assert.IsType<FileLoadResult<DailyRecordAnswer>.Invalid>(DailyAnswerJson.ReadRecordAnswer(reply));

            Assert.Equal(new[] { path }, invalid.Problems.Select(problem => problem.Path));
        }

        private static void AssertServed(DailyBoard board, string day, ServedBoard served)
        {
            PackId pack = DailyLevel.PackOf(day).TryGet(out PackId parsed) ? parsed : throw new XunitException(day + " names no pack.");
            LevelId level = DailyLevel.LevelOf(pack).TryGet(out LevelId slotZero) ? slotZero : throw new XunitException(day + " names no level.");

            Assert.Equal(day, served.Day);
            Assert.Equal(board.Text, served.Text);
            Assert.Equal(board.Par.Bays.Value, served.Par.Bays.Value);
            Assert.Equal(new LevelRef(pack, level, board.Fingerprint), served.Level);
        }

        private static void AssertResult((DailyEnd End, int Peak, int Par) expected, DailyResult result) =>
            Assert.Equal(expected, (result.End, result.Peak.Bays.Value, result.Par.Bays.Value));

        private static void AssertTally((int Opened, int Won, int Failed, int Conceded) counts, (int Bays, int Wins)[] winsByPeak, DailyTally tally)
        {
            Assert.Equal(counts, (tally.Opened, tally.Won, tally.Failed, tally.Conceded));
            Assert.Equal(winsByPeak, tally.WinsByPeak.Select(peak => (peak.Key.Value, peak.Value)));
        }

        private static DailyAnswer LoadedDaily(string reply) =>
            DailyAnswerJson.ReadDaily(reply) switch
            {
                FileLoadResult<DailyAnswer>.Loaded loaded => loaded.Value,
                FileLoadResult<DailyAnswer>.Invalid invalid => throw new XunitException("The reply does not read: " + Problems(invalid.Problems)),
                var other => throw new XunitException("The reply reads as " + other.GetType().Name + "."),
            };

        private static DailyRecordAnswer LoadedRecordAnswer(string reply) =>
            DailyAnswerJson.ReadRecordAnswer(reply) switch
            {
                FileLoadResult<DailyRecordAnswer>.Loaded loaded => loaded.Value,
                FileLoadResult<DailyRecordAnswer>.Invalid invalid => throw new XunitException(reply + " does not read: " + Problems(invalid.Problems)),
                var other => throw new XunitException(reply + " reads as " + other.GetType().Name + "."),
            };

        private static string Problems(IEnumerable<FileProblem> problems) => string.Join("; ", problems.Select(problem => problem.Path + " " + problem.Message));

        /// <summary>The module's answer in Cloud Code's reply, as the phone receives it.</summary>
        private static string Reply(object answer) => "{\"output\":" + JsonConvert.SerializeObject(answer) + "}";

        /// <summary>The reply with a shipped level's text where it holds <see cref="TextToken"/>, so that no level's text is written here.</summary>
        private static string WithText(string reply) => reply.Replace(TextToken, JsonConvert.ToString(DailyBoards.Board(0).Text), StringComparison.Ordinal);

        private static DailyResult Result(DailyEnd end, int peak, int par) => new(end, new Peak(new CapacityCount(peak)), new PeakPar(new CapacityCount(par)));

        private static DailyDay Day(string key) => DailyDay.Parse(key).TryGet(out DailyDay day) ? day : throw new XunitException(key + " is no day.");
    }
}
