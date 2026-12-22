using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Online;
using CoveredLot.Core.Tests.Support;
using CoveredLotCloud;
using Newtonsoft.Json;
using PuzzleCore;
using PuzzleCore.Json;
using Xunit;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// GetLeague's answer as the phone reads it from Cloud Code's reply (docs/league-server.md). Every kind, band and sign
    /// has its own name, which reads back, and no other text names one. Each answer the module writes reads back to the
    /// same answer: a table not started, a group's standings with the player's own row, each row with the sign and the tag
    /// beside its name or with neither, the month's table only when it is there, and the results. A reply out of the
    /// contract is invalid at the path of its fault: a member missing, unknown, of another type or out of its range, a
    /// state no table has, a period that is no key of its kind, rows out of order, at a place their points do not give or
    /// without exactly one of the player's own, a "you" that is not true, a name that is not two numbers below 65,536, a
    /// sign or a tag no name gives, points above what the period scores, and a result's kind or band no name gives or a
    /// size below its place.
    /// </summary>
    public sealed class LeagueAnswerJsonTests
    {
        private const string NotStarted = "{\"state\":\"not-started\"}";

        private const string Row = "{\"name\":[1,2],\"points\":3,\"place\":1,\"you\":true}";

        private const string Week = "{\"state\":\"standings\",\"period\":\"2026-12-14\",\"days-left\":5,\"rows\":[" + Row + "]}";

        private const string Result = "{\"kind\":\"weekly\",\"period\":\"2026-12-07\",\"place\":3,\"size\":30,\"points\":12,\"band\":\"third\"}";

        [Fact]
        public void Every_kind_has_its_own_name_these_two_which_reads_back()
        {
            Assert.Equal(new[] { "weekly", "monthly" }, Enum.GetValues<LeagueKind>().Select(LeagueAnswerJson.NameOf));
            Assert.All(Enum.GetValues<LeagueKind>(), kind => Assert.Equal(Option.Some(kind), LeagueAnswerJson.KindNamed(LeagueAnswerJson.NameOf(kind))));
            Assert.Equal(Option.None<LeagueKind>(), LeagueAnswerJson.KindNamed("Weekly"));
        }

        [Fact]
        public void Every_band_has_its_own_name_these_six_which_reads_back()
        {
            Assert.Equal(
                new[] { "first", "second", "third", "fourth-to-tenth", "eleventh-to-twentieth", "twenty-first-on" },
                Enum.GetValues<LeagueBand>().Select(LeagueAnswerJson.NameOf));
            Assert.All(Enum.GetValues<LeagueBand>(), band => Assert.Equal(Option.Some(band), LeagueAnswerJson.BandNamed(LeagueAnswerJson.NameOf(band))));
            Assert.Equal(Option.None<LeagueBand>(), LeagueAnswerJson.BandNamed("fourth"));
        }

        [Fact]
        public void Every_sign_has_its_own_name_these_eight_which_reads_back_and_none_is_no_sign_s()
        {
            PlayerSign[] signs = Enum.GetValues<PlayerSign>();

            Assert.Equal(new[] { "thumb", "wave", "flag", "cup", "moon", "hat", "snail", "heart" }, signs.Select(LeagueAnswerJson.NameOf));
            Assert.All(signs, sign => Assert.Equal(Option.Some(sign), LeagueAnswerJson.SignNamed(LeagueAnswerJson.NameOf(sign))));
            Assert.All(new[] { "none", "Snail", "" }, word => Assert.Equal(Option.None<PlayerSign>(), LeagueAnswerJson.SignNamed(word)));
            Assert.Equal("heart", LeagueAnswerJson.ChoiceOf(Option.Some(PlayerSign.Heart)));
            Assert.Equal("none", LeagueAnswerJson.ChoiceOf(Option.None<PlayerSign>()));
        }

        [Theory]
        [InlineData(LeagueKind.Weekly, "2026-12-14", true)]
        [InlineData(LeagueKind.Weekly, "2026-12", false)]
        [InlineData(LeagueKind.Weekly, "2026-02-30", false)]
        [InlineData(LeagueKind.Monthly, "2026-12", true)]
        [InlineData(LeagueKind.Monthly, "2026-13", false)]
        [InlineData(LeagueKind.Monthly, "2026-12-14", false)]
        [InlineData(LeagueKind.Monthly, "2026-1", false)]
        public void A_period_s_key_is_a_day_s_key_for_a_week_and_a_real_month_s_for_a_month(LeagueKind kind, string text, bool isKey) =>
            Assert.Equal(isKey, LeagueAnswerJson.IsPeriodKey(kind, text));

        [Fact]
        public void A_week_not_started_with_no_month_and_no_results_reads_back()
        {
            LeagueAnswer answer = Loaded(Reply(GetLeagueAnswer.Of(LeagueTableAnswer.NotStarted(), Option.None<LeagueTableAnswer>(), Array.Empty<LeagueResult>())));

            Assert.IsType<LeagueTable.NotStarted>(answer.Week);
            Assert.False(answer.Month.HasValue);
            Assert.Empty(answer.Results);
        }

        [Fact]
        public void Standings_and_results_read_back_as_the_module_wrote_them()
        {
            var week = LeagueTableAnswer.Standings("2026-12-14", 5, new[]
            {
                LeagueRowAnswer.Of(new LeagueEntry(Badges.Of(7, 9, PlayerSign.Moon), Option.Some(LeagueBand.First), new LeaguePoints(9)), new LeaguePlace(1), isYou: false),
                LeagueRowAnswer.Of(new LeagueEntry(Badges.Of(0, 65535), Option.Some(LeagueBand.FourthToTenth), new LeaguePoints(9)), new LeaguePlace(1), isYou: true),
                LeagueRowAnswer.Of(new LeagueEntry(Badges.Of(12, 345), Option.None<LeagueBand>(), new LeaguePoints(0)), new LeaguePlace(3), isYou: false),
            });
            var month = LeagueTableAnswer.Standings("2026-12", 16, new[]
            {
                LeagueRowAnswer.Of(new LeagueEntry(Badges.Of(0, 65535), Option.None<LeagueBand>(), new LeaguePoints(60)), new LeaguePlace(1), isYou: true),
            });
            var results = new[]
            {
                new LeagueResult(LeagueKind.Weekly, "2026-12-07", new LeaguePlace(3), 30, new LeaguePoints(12), LeagueBand.Third),
                new LeagueResult(LeagueKind.Monthly, "2026-11", new LeaguePlace(21), 103, new LeaguePoints(60), LeagueBand.TwentyFirstOn),
            };

            LeagueAnswer answer = Loaded(Reply(GetLeagueAnswer.Of(week, Option.Some(month), results)));

            LeagueTable.Standings weekRead = Assert.IsType<LeagueTable.Standings>(answer.Week);
            Assert.Equal(("2026-12-14", 5), (weekRead.Period, weekRead.DaysLeft));
            Assert.Equal(
                new[]
                {
                    (Badges.Of(7, 9, PlayerSign.Moon), Option.Some(LeagueBand.First), 9, 1, false),
                    (Badges.Of(0, 65535), Option.Some(LeagueBand.FourthToTenth), 9, 1, true),
                    (Badges.Of(12, 345), Option.None<LeagueBand>(), 0, 3, false),
                },
                weekRead.Rows.Select(row => (row.Badge, row.Tag, row.Points.Value, row.Place.Value, row.IsYou)));
            LeagueTable.Standings monthRead = Assert.IsType<LeagueTable.Standings>(Some(answer.Month));
            Assert.Equal(("2026-12", 16, 60), (monthRead.Period, monthRead.DaysLeft, Assert.Single(monthRead.Rows).Points.Value));
            Assert.Equal(results.Select(Shape), answer.Results.Select(Shape));
        }

        [Theory]
        [InlineData("{\"output\":{\"results\":[]}}", "$.output.week")]
        [InlineData("{\"output\":{\"week\":" + NotStarted + "}}", "$.output.results")]
        [InlineData("{\"output\":{\"week\":" + NotStarted + ",\"results\":{}}}", "$.output.results")]
        [InlineData("{\"output\":{\"week\":" + NotStarted + ",\"results\":[],\"more\":1}}", "$.output.more")]
        [InlineData("{\"output\":{\"week\":{\"state\":\"open\"},\"results\":[]}}", "$.output.week.state")]
        [InlineData("{\"output\":{\"week\":{\"state\":\"not-started\",\"days-left\":5},\"results\":[]}}", "$.output.week.days-left")]
        [InlineData("{\"output\":{\"week\":" + NotStarted + ",\"month\":{\"state\":\"later\"},\"results\":[]}}", "$.output.month.state")]
        [InlineData("{\"output\":{\"week\":" + NotStarted + ",\"month\":[],\"results\":[]}}", "$.output.month")]
        [InlineData("{\"output\":{\"week\":{\"state\":\"standings\",\"period\":\"2026-12\",\"days-left\":5,\"rows\":[" + Row + "]},\"results\":[]}}", "$.output.week.period")]
        [InlineData("{\"output\":{\"week\":{\"state\":\"standings\",\"period\":\"2026-12-14\",\"days-left\":0,\"rows\":[" + Row + "]},\"results\":[]}}", "$.output.week.days-left")]
        [InlineData("{\"output\":{\"week\":{\"state\":\"standings\",\"period\":\"2026-12-14\",\"days-left\":8,\"rows\":[" + Row + "]},\"results\":[]}}", "$.output.week.days-left")]
        [InlineData("{\"output\":{\"week\":" + Week + ",\"month\":{\"state\":\"standings\",\"period\":\"2026-12-14\",\"days-left\":5,\"rows\":[" + Row + "]},\"results\":[]}}", "$.output.month.period")]
        [InlineData("{\"output\":{\"week\":" + Week + ",\"month\":{\"state\":\"standings\",\"period\":\"2026-12\",\"days-left\":32,\"rows\":[" + Row + "]},\"results\":[]}}", "$.output.month.days-left")]
        [InlineData("{\"output\":{\"week\":{\"state\":\"standings\",\"period\":\"2026-12-14\",\"days-left\":5,\"rows\":[]},\"results\":[]}}", "$.output.week.rows")]
        [InlineData("{\"output\":{\"week\":{\"state\":\"standings\",\"period\":\"2026-12-14\",\"days-left\":5,\"rows\":[{\"name\":[1,2],\"points\":3,\"place\":1}]},\"results\":[]}}", "$.output.week.rows")]
        [InlineData("{\"output\":{\"week\":{\"state\":\"standings\",\"period\":\"2026-12-14\",\"days-left\":5,\"rows\":[" + Row + "," + Row + "]},\"results\":[]}}", "$.output.week.rows")]
        [InlineData("{\"output\":{\"week\":{\"state\":\"standings\",\"period\":\"2026-12-14\",\"days-left\":5,\"rows\":[{\"name\":[1,2],\"points\":2,\"place\":2},{\"name\":[3,4],\"points\":3,\"place\":1,\"you\":true}]},\"results\":[]}}", "$.output.week.rows")]
        [InlineData("{\"output\":{\"week\":{\"state\":\"standings\",\"period\":\"2026-12-14\",\"days-left\":5,\"rows\":[" + Row + ",{\"name\":[3,4],\"points\":3,\"place\":2}]},\"results\":[]}}", "$.output.week.rows")]
        [InlineData("{\"output\":{\"week\":{\"state\":\"standings\",\"period\":\"2026-12-14\",\"days-left\":5,\"rows\":[{\"name\":[1,2],\"points\":3,\"place\":1,\"you\":false}]},\"results\":[]}}", "$.output.week.rows[0].you")]
        [InlineData("{\"output\":{\"week\":{\"state\":\"standings\",\"period\":\"2026-12-14\",\"days-left\":5,\"rows\":[{\"name\":[1,2,3],\"points\":3,\"place\":1,\"you\":true}]},\"results\":[]}}", "$.output.week.rows[0].name")]
        [InlineData("{\"output\":{\"week\":{\"state\":\"standings\",\"period\":\"2026-12-14\",\"days-left\":5,\"rows\":[{\"name\":[1,65536],\"points\":3,\"place\":1,\"you\":true}]},\"results\":[]}}", "$.output.week.rows[0].name[1]")]
        [InlineData("{\"output\":{\"week\":{\"state\":\"standings\",\"period\":\"2026-12-14\",\"days-left\":5,\"rows\":[{\"name\":[1,2],\"sign\":\"dog\",\"points\":3,\"place\":1,\"you\":true}]},\"results\":[]}}", "$.output.week.rows[0].sign")]
        [InlineData("{\"output\":{\"week\":{\"state\":\"standings\",\"period\":\"2026-12-14\",\"days-left\":5,\"rows\":[{\"name\":[1,2],\"sign\":\"none\",\"points\":3,\"place\":1,\"you\":true}]},\"results\":[]}}", "$.output.week.rows[0].sign")]
        [InlineData("{\"output\":{\"week\":{\"state\":\"standings\",\"period\":\"2026-12-14\",\"days-left\":5,\"rows\":[{\"name\":[1,2],\"tag\":\"fourth\",\"points\":3,\"place\":1,\"you\":true}]},\"results\":[]}}", "$.output.week.rows[0].tag")]
        [InlineData("{\"output\":{\"week\":{\"state\":\"standings\",\"period\":\"2026-12-14\",\"days-left\":5,\"rows\":[{\"name\":[1,2],\"tag\":4,\"points\":3,\"place\":1,\"you\":true}]},\"results\":[]}}", "$.output.week.rows[0].tag")]
        [InlineData("{\"output\":{\"week\":{\"state\":\"standings\",\"period\":\"2026-12-14\",\"days-left\":5,\"rows\":[{\"name\":[1,2],\"points\":16,\"place\":1,\"you\":true}]},\"results\":[]}}", "$.output.week.rows[0].points")]
        [InlineData("{\"output\":{\"week\":{\"state\":\"standings\",\"period\":\"2026-12-14\",\"days-left\":5,\"rows\":[{\"name\":[1,2],\"points\":3,\"place\":1,\"you\":true,\"key\":\"p\"}]},\"results\":[]}}", "$.output.week.rows[0].key")]
        [InlineData("{\"output\":{\"week\":" + NotStarted + ",\"results\":[{\"kind\":\"daily\",\"period\":\"2026-12-07\",\"place\":3,\"size\":30,\"points\":12,\"band\":\"third\"}]}}", "$.output.results[0].kind")]
        [InlineData("{\"output\":{\"week\":" + NotStarted + ",\"results\":[{\"kind\":\"weekly\",\"period\":\"2026-12\",\"place\":3,\"size\":30,\"points\":12,\"band\":\"third\"}]}}", "$.output.results[0].period")]
        [InlineData("{\"output\":{\"week\":" + NotStarted + ",\"results\":[{\"kind\":\"weekly\",\"period\":\"2026-12-07\",\"place\":3,\"size\":2,\"points\":12,\"band\":\"third\"}]}}", "$.output.results[0].size")]
        [InlineData("{\"output\":{\"week\":" + NotStarted + ",\"results\":[{\"kind\":\"monthly\",\"period\":\"2026-11\",\"place\":3,\"size\":30,\"points\":61,\"band\":\"third\"}]}}", "$.output.results[0].points")]
        [InlineData("{\"output\":{\"week\":" + NotStarted + ",\"results\":[{\"kind\":\"weekly\",\"period\":\"2026-12-07\",\"place\":3,\"size\":30,\"points\":12,\"band\":\"fourth\"}]}}", "$.output.results[0].band")]
        [InlineData("{\"output\":{\"week\":" + NotStarted + ",\"results\":[" + Result + ",{\"kind\":\"weekly\",\"period\":\"2026-12-07\",\"place\":3,\"size\":30,\"points\":12,\"band\":\"third\",\"seen\":true}]}}", "$.output.results[1].seen")]
        public void A_GetLeague_reply_out_of_the_contract_is_invalid_at_the_path_of_its_fault(string reply, string path)
        {
            FileLoadResult<LeagueAnswer>.Invalid invalid = Assert.IsType<FileLoadResult<LeagueAnswer>.Invalid>(LeagueAnswerJson.ReadLeague(reply));

            Assert.Equal(new[] { path }, invalid.Problems.Select(problem => problem.Path));
        }

        private static LeagueAnswer Loaded(string reply) =>
            LeagueAnswerJson.ReadLeague(reply) switch
            {
                FileLoadResult<LeagueAnswer>.Loaded loaded => loaded.Value,
                FileLoadResult<LeagueAnswer>.Invalid invalid => throw new XunitException(reply + " does not read: " + Problems(invalid.Problems)),
                var other => throw new XunitException(reply + " reads as " + other.GetType().Name + "."),
            };

        private static (LeagueKind, string, int, int, int, LeagueBand) Shape(LeagueResult result) =>
            (result.Kind, result.Period, result.Place.Value, result.Size, result.Points.Value, result.Band);

        private static T Some<T>(Option<T> option) => option.TryGet(out T? value) ? value : throw new XunitException("There is no value.");

        private static string Problems(IEnumerable<FileProblem> problems) => string.Join("; ", problems.Select(problem => problem.Path + " " + problem.Message));

        /// <summary>The module's answer in Cloud Code's reply, as the phone receives it.</summary>
        private static string Reply(object answer) => "{\"output\":" + JsonConvert.SerializeObject(answer) + "}";
    }
}
