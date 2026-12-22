using System;
using System.Linq;
using CoveredLot.Core.Online;
using CoveredLot.Core.Tests.Support;
using CoveredLotCloud;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using PuzzleCore;
using Xunit;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The league's stored values and their parts (docs/league-server.md): the items' names, within Cloud Save's rule for a
    /// custom id; the groups that arrivals fill; a join count's parts and the arrival number a write gives; a group entry,
    /// a part, the cleanup's mark and a player's league record, each read back from what it writes and refused in any other
    /// shape; a record's joins, sign, results shown, entry, tag and closes; and a name's two numbers and a result's place. A
    /// sign and a tag are stored only for a player who has one, so that what was written before they were reads as it is.
    /// </summary>
    public sealed class LeagueStoredTests
    {
        private static readonly LeaguePeriod Week = LeaguePeriod.Of(LeagueKind.Weekly, Day("2026-12-16"));
        private static readonly LeaguePeriod Month = LeaguePeriod.Of(LeagueKind.Monthly, Day("2026-12-16"));

        [Fact]
        public void The_items_are_named_after_their_period_and_group_within_Cloud_Save_s_rule_for_a_custom_id()
        {
            string[] names =
            {
                LeagueItems.OfPeriod(Week), LeagueItems.OfPeriod(Month),
                LeagueItems.OfGroup(new LeagueGroup(Week, 3)), LeagueItems.OfGroup(new LeagueGroup(Month, 12345)), LeagueItems.OfGroup(new LeagueGroup(Week, int.MaxValue)),
            };

            Assert.Equal(
                new[] { "test-league-week-2026-12-14", "test-league-month-2026-12", "test-league-week-2026-12-14-g0003", "test-league-month-2026-12-g12345", "test-league-week-2026-12-14-g2147483647" },
                names);
            Assert.All(names, name => Assert.Matches("^[A-Za-z0-9_-]{1,50}$", name));
        }

        [Theory]
        [InlineData(LeagueKind.Weekly, 0, 0)]
        [InlineData(LeagueKind.Weekly, 29, 0)]
        [InlineData(LeagueKind.Weekly, 30, 1)]
        [InlineData(LeagueKind.Weekly, 61, 2)]
        [InlineData(LeagueKind.Monthly, 99, 0)]
        [InlineData(LeagueKind.Monthly, 100, 1)]
        public void Arrivals_fill_a_week_s_groups_30_at_a_time_and_a_month_s_100(LeagueKind kind, int arrival, int group)
        {
            LeaguePeriod period = kind == LeagueKind.Weekly ? Week : Month;

            Assert.Equal(new LeagueGroup(period, group), LeagueGroup.Of(period, arrival));
        }

        [Fact]
        public void An_arrival_and_a_group_count_from_0()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => LeagueGroup.Of(Week, -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new LeagueGroup(Week, -1));
        }

        [Fact]
        public void A_join_count_is_kept_under_part_0_to_part_7_and_a_write_s_arrival_is_the_parts_sum_with_it_less_one()
        {
            var counted = new JoinParts(PartNumber.All.Select(part => new Stored<JoinPart>(new JoinPart(part.Value), "lock")).ToList());
            var none = new JoinParts(PartNumber.All.Select(part => new Stored<JoinPart>(JoinPart.Zero, null)).ToList());

            Assert.Equal(new[] { "part-0", "part-1", "part-2", "part-3", "part-4", "part-5", "part-6", "part-7" }, JoinParts.Keys);
            Assert.Equal(28, counted.ArrivalWith(PartNumber.Of(3), counted[PartNumber.Of(3)].Value.WithOneMore()));
            Assert.Equal(0, none.ArrivalWith(PartNumber.Of(5), JoinPart.Zero.WithOneMore()));
            Assert.Throws<ArgumentException>(() => new JoinParts(PartNumber.All.Skip(1).Select(part => new Stored<JoinPart>(JoinPart.Zero, null)).ToList()));
        }

        [Fact]
        public void A_join_count_s_total_adds_its_parts_up_and_a_count_with_a_part_written_at_zero_is_written()
        {
            var counted = new JoinParts(PartNumber.All.Select(part => new Stored<JoinPart>(new JoinPart(part.Value), "lock")).ToList());
            var none = new JoinParts(PartNumber.All.Select(part => new Stored<JoinPart>(JoinPart.Zero, null)).ToList());
            var prepared = new JoinParts(PartNumber.All.Select(part => new Stored<JoinPart>(JoinPart.Zero, part.Value == 6 ? "lock" : null)).ToList());

            Assert.Equal(28, counted.Total);
            Assert.True(counted.IsWritten);
            Assert.Equal(0, none.Total);
            Assert.False(none.IsWritten);
            Assert.Equal(0, prepared.Total);
            Assert.True(prepared.IsWritten);
        }

        [Fact]
        public void The_cleanup_s_mark_reads_back_and_no_other_shape_reads()
        {
            Assert.Equal("next-group", CloseMark.Key);
            Assert.Equal("{\"v\":1,\"group\":12}", new CloseMark(12).ToJson().ToString(Formatting.None));
            Assert.Equal(new CloseMark(12), CloseMark.FromJson(new CloseMark(12).ToJson()));
            Assert.Equal(new CloseMark(1), CloseMark.First.Past());
            Assert.All(
                new[] { "{\"v\":1}", "{\"v\":2,\"group\":1}", "{\"v\":1,\"group\":-1}", "{\"v\":1,\"group\":\"1\"}", "{\"v\":1,\"group\":1,\"more\":1}", "[]" },
                text => Assert.Throws<FormatException>(() => CloseMark.FromJson(JToken.Parse(text))));
        }

        [Fact]
        public void A_part_of_a_join_count_reads_back_and_no_other_shape_reads()
        {
            Assert.Equal("{\"v\":1,\"joined\":17}", new JoinPart(17).ToJson().ToString(Formatting.None));
            Assert.Equal(new JoinPart(17), JoinPart.FromJson(new JoinPart(17).ToJson()));
            Assert.All(
                new[] { "{\"v\":1}", "{\"v\":2,\"joined\":1}", "{\"v\":1,\"joined\":-1}", "{\"v\":1,\"joined\":\"1\"}", "{\"v\":1,\"joined\":1,\"more\":1}", "[]", "1" },
                text => Assert.Throws<FormatException>(() => JoinPart.FromJson(JToken.Parse(text))));
        }

        [Fact]
        public void A_group_entry_reads_back_and_no_other_shape_reads()
        {
            var plain = new LeagueEntry(Badges.Of(12, 345), Option.None<LeagueBand>(), new LeaguePoints(60));
            var full = new LeagueEntry(Badges.Of(12, 345, PlayerSign.Snail), Option.Some(LeagueBand.Third), new LeaguePoints(60));

            Assert.Equal("{\"v\":1,\"name\":[12,345],\"points\":60}", plain.ToJson().ToString(Formatting.None));
            Assert.Equal("{\"v\":1,\"name\":[12,345],\"sign\":\"snail\",\"tag\":\"third\",\"points\":60}", full.ToJson().ToString(Formatting.None));
            Assert.All(new[] { plain, full }, entry => Assert.Equal(entry, LeagueEntry.FromJson(entry.ToJson())));
            Assert.All(
                new[]
                {
                    "{\"v\":1,\"name\":[12,345],\"sign\":\"none\",\"points\":1}", "{\"v\":1,\"name\":[12,345],\"sign\":4,\"points\":1}",
                    "{\"v\":1,\"name\":[12,345],\"tag\":\"fourth\",\"points\":1}", "{\"v\":1,\"name\":[12,345],\"points\":1,\"more\":1}",
                    "{\"v\":1,\"sign\":\"snail\",\"tag\":\"third\",\"points\":1}",
                    "{\"v\":1,\"name\":[12,345]}", "{\"v\":1,\"name\":[12,345],\"points\":61}", "{\"v\":1,\"name\":[12],\"points\":1}",
                    "{\"v\":1,\"name\":[12,65536],\"points\":1}", "{\"v\":1,\"name\":\"12 345\",\"points\":1}", "{\"v\":2,\"name\":[12,345],\"points\":1}",
                },
                text => Assert.Throws<FormatException>(() => LeagueEntry.FromJson(JToken.Parse(text))));
        }

        [Fact]
        public void Joining_names_a_player_once_and_puts_them_in_one_group_of_a_period()
        {
            LeagueRecord joined = LeagueRecord.None
                .Joining(new LeagueGroup(Week, 3), new LeagueName(12, 345))
                .Joining(new LeagueGroup(Month, 0), new LeagueName(1, 1));

            Assert.Equal(Option.Some(Badges.Of(12, 345)), joined.Badge);
            Assert.Equal(Option.Some(new LeagueGroup(Week, 3)), joined.GroupIn(Week));
            Assert.Equal(Option.Some(new LeagueGroup(Month, 0)), joined.GroupIn(Month));
            Assert.Equal(Option.None<LeagueGroup>(), LeagueRecord.None.GroupIn(Week));
            Assert.Throws<InvalidOperationException>(() => joined.Joining(new LeagueGroup(Week, 4), new LeagueName(1, 1)));
            Assert.Equal(new LeagueEntry(Badges.Of(12, 345), Option.None<LeagueBand>(), new LeaguePoints(9)), joined.EntryIn(Week, new LeaguePoints(9)));
        }

        [Fact]
        public void A_sign_stands_beside_the_name_until_another_or_none_takes_its_place_and_the_same_one_changes_nothing()
        {
            LeagueRecord named = LeagueRecord.None.Named(new LeagueName(12, 345));

            LeagueRecord signed = named.WithSign(Option.Some(PlayerSign.Cup));
            LeagueRecord joined = signed.Joining(new LeagueGroup(Week, 3), new LeagueName(1, 1));

            Assert.Equal(Option.Some(Badges.Of(12, 345, PlayerSign.Cup)), joined.Badge);
            Assert.Same(joined, joined.WithSign(Option.Some(PlayerSign.Cup)));
            Assert.Equal(Option.Some(Badges.Of(12, 345, PlayerSign.Hat)), joined.WithSign(Option.Some(PlayerSign.Hat)).Badge);
            Assert.Equal(Option.Some(Badges.Of(12, 345)), joined.WithSign(Option.None<PlayerSign>()).Badge);
            Assert.Equal(joined.Groups, joined.WithSign(Option.None<PlayerSign>()).Groups);
            Assert.Same(named, named.WithSign(Option.None<PlayerSign>()));
            Assert.Same(named, named.Named(new LeagueName(1, 1)));
            Assert.Throws<InvalidOperationException>(() => LeagueRecord.None.WithSign(Option.Some(PlayerSign.Cup)));
        }

        [Fact]
        public void An_entry_s_tag_is_the_band_of_the_player_s_place_in_the_period_of_its_kind_just_before_and_of_no_other()
        {
            LeagueRecord record = LeagueRecord.FromJson(JToken.Parse(
                "{\"v\":1,\"name\":[12,345],\"sign\":\"wave\",\"groups\":[],\"results\":["
                + "{\"kind\":\"weekly\",\"period\":\"2026-12-07\",\"place\":2,\"size\":30,\"points\":14,\"band\":\"second\",\"seen\":true},"
                + "{\"kind\":\"monthly\",\"period\":\"2026-11\",\"place\":21,\"size\":100,\"points\":60,\"band\":\"twenty-first-on\",\"seen\":false}]}"));

            Assert.Equal(
                new LeagueEntry(Badges.Of(12, 345, PlayerSign.Wave), Option.Some(LeagueBand.Second), new LeaguePoints(3)), record.EntryIn(Week, new LeaguePoints(3)));
            Assert.Equal(Option.Some(LeagueBand.TwentyFirstOn), record.EntryIn(Month, new LeaguePoints(3)).Tag);
            Assert.Equal(Option.None<LeagueBand>(), record.EntryIn(Week.Following(), new LeaguePoints(3)).Tag);
            Assert.Equal(Option.None<LeagueBand>(), record.EntryIn(Week.Previous(), new LeaguePoints(3)).Tag);
            Assert.Equal(Option.None<LeagueBand>(), record.EntryIn(Month.Following(), new LeaguePoints(3)).Tag);
        }

        [Fact]
        public void A_record_of_a_player_never_joined_has_no_entry_and_is_never_written()
        {
            Assert.Throws<InvalidOperationException>(() => LeagueRecord.None.EntryIn(Week, default));
            Assert.Throws<InvalidOperationException>(() => LeagueRecord.None.ToJson());
        }

        [Fact]
        public void A_league_record_reads_back_from_what_it_writes()
        {
            LeagueRecord record = LeagueRecord.None.Joining(new LeagueGroup(Week, 3), new LeagueName(12, 345)).Joining(new LeagueGroup(Month, 0), new LeagueName(1, 1));

            string text = record.ToJson().ToString(Formatting.None);
            string signed = record.WithSign(Option.Some(PlayerSign.Thumb)).ToJson().ToString(Formatting.None);

            Assert.Equal(
                "{\"v\":1,\"name\":[12,345],\"groups\":[{\"kind\":\"weekly\",\"period\":\"2026-12-14\",\"group\":3},{\"kind\":\"monthly\",\"period\":\"2026-12\",\"group\":0}],\"results\":[]}",
                text);
            Assert.Equal(text.Replace("[12,345]", "[12,345],\"sign\":\"thumb\"", StringComparison.Ordinal), signed);
            Assert.All(new[] { text, signed }, stored => Assert.Equal(stored, LeagueRecord.FromJson(JToken.Parse(stored)).ToJson().ToString(Formatting.None)));
        }

        [Fact]
        public void A_record_s_results_read_back_and_those_not_shown_come_in_their_order_until_every_one_is_seen()
        {
            string text = "{\"v\":1,\"name\":[7,7],\"groups\":[],\"results\":["
                + "{\"kind\":\"weekly\",\"period\":\"2026-11-30\",\"place\":2,\"size\":30,\"points\":14,\"band\":\"second\",\"seen\":true},"
                + "{\"kind\":\"weekly\",\"period\":\"2026-12-07\",\"place\":1,\"size\":31,\"points\":3,\"band\":\"first\",\"seen\":false},"
                + "{\"kind\":\"monthly\",\"period\":\"2026-11\",\"place\":21,\"size\":100,\"points\":60,\"band\":\"twenty-first-on\",\"seen\":false}]}";

            LeagueRecord record = LeagueRecord.FromJson(JToken.Parse(text));
            LeagueRecord seen = record.WithEveryResultSeen();

            Assert.Equal(text, record.ToJson().ToString(Formatting.None));
            Assert.Equal(
                new[] { (LeagueKind.Weekly, "2026-12-07", 1, 31, 3, LeagueBand.First), (LeagueKind.Monthly, "2026-11", 21, 100, 60, LeagueBand.TwentyFirstOn) },
                record.Unseen.Select(result => (result.Kind, result.Period, result.Place.Value, result.Size, result.Points.Value, result.Band)));
            Assert.Empty(seen.Unseen);
            Assert.Equal(record.Results.Select(kept => kept.Result), seen.Results.Select(kept => kept.Result));
        }

        [Theory]
        [InlineData("{\"v\":1,\"groups\":[],\"results\":[]}")]
        [InlineData("{\"v\":1,\"sign\":\"cup\",\"groups\":[],\"results\":[]}")]
        [InlineData("{\"v\":1,\"name\":[7,7],\"sign\":\"none\",\"groups\":[],\"results\":[]}")]
        [InlineData("{\"v\":1,\"name\":[7,7],\"sign\":4,\"groups\":[],\"results\":[]}")]
        [InlineData("{\"v\":2,\"name\":[7,7],\"groups\":[],\"results\":[]}")]
        [InlineData("{\"v\":1,\"name\":[7,7],\"groups\":{},\"results\":[]}")]
        [InlineData("{\"v\":1,\"name\":[7,7],\"groups\":[],\"results\":[],\"more\":1}")]
        [InlineData("{\"v\":1,\"name\":[7,7],\"groups\":[{\"kind\":\"weekly\",\"period\":\"2026-12-15\",\"group\":0}],\"results\":[]}")]
        [InlineData("{\"v\":1,\"name\":[7,7],\"groups\":[{\"kind\":\"weekly\",\"period\":\"2026-12-14\",\"group\":0},{\"kind\":\"weekly\",\"period\":\"2026-12-14\",\"group\":1}],\"results\":[]}")]
        [InlineData("{\"v\":1,\"name\":[7,7],\"groups\":[{\"kind\":\"weekly\",\"period\":\"2026-12-14\",\"group\":-1}],\"results\":[]}")]
        [InlineData("{\"v\":1,\"name\":[7,7],\"groups\":[{\"kind\":\"yearly\",\"period\":\"2026\",\"group\":0}],\"results\":[]}")]
        [InlineData("{\"v\":1,\"name\":[7,7],\"groups\":[{\"kind\":\"monthly\",\"period\":\"2026-12\",\"group\":0,\"v\":1}],\"results\":[]}")]
        [InlineData("{\"v\":1,\"name\":[7,7],\"groups\":[],\"results\":[{\"kind\":\"weekly\",\"period\":\"2026-12-07\",\"place\":4,\"size\":3,\"points\":3,\"band\":\"first\",\"seen\":true}]}")]
        [InlineData("{\"v\":1,\"name\":[7,7],\"groups\":[],\"results\":[{\"kind\":\"weekly\",\"period\":\"2026-12-07\",\"place\":0,\"size\":3,\"points\":3,\"band\":\"first\",\"seen\":true}]}")]
        [InlineData("{\"v\":1,\"name\":[7,7],\"groups\":[],\"results\":[{\"kind\":\"weekly\",\"period\":\"2026-12-07\",\"place\":1,\"size\":3,\"points\":16,\"band\":\"first\",\"seen\":true}]}")]
        [InlineData("{\"v\":1,\"name\":[7,7],\"groups\":[],\"results\":[{\"kind\":\"weekly\",\"period\":\"2026-12-07\",\"place\":1,\"size\":3,\"points\":3,\"band\":\"top\",\"seen\":true}]}")]
        [InlineData("{\"v\":1,\"name\":[7,7],\"groups\":[],\"results\":[{\"kind\":\"weekly\",\"period\":\"2026-12-07\",\"place\":1,\"size\":3,\"points\":3,\"band\":\"first\"}]}")]
        [InlineData("{\"v\":1,\"name\":[7,7],\"groups\":[],\"results\":[{\"kind\":\"weekly\",\"period\":\"2026-12-07\",\"place\":1,\"size\":3,\"points\":3,\"band\":\"first\",\"seen\":1}]}")]
        public void A_stored_league_record_of_another_shape_does_not_read(string text) =>
            Assert.Throws<FormatException>(() => LeagueRecord.FromJson(JToken.Parse(text)));

        [Fact]
        public void A_name_is_two_numbers_from_0_up_to_65536_written_first_then_second()
        {
            Assert.Equal("0 65535", new LeagueName(0, LeagueName.NumberCount - 1).ToString());
            Assert.Equal(new LeagueName(1, 2), new LeagueName(1, 2));
            Assert.NotEqual(new LeagueName(1, 2), new LeagueName(2, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new LeagueName(-1, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new LeagueName(0, LeagueName.NumberCount));
        }

        [Fact]
        public void Each_number_of_a_name_is_drawn_below_65536()
        {
            Assert.Equal(new LeagueName(65535, 65535), new LeagueNames(bound => bound - 1).Draw());
        }

        [Fact]
        public void A_close_puts_the_group_s_result_in_its_place_not_yet_shown_and_takes_off_groups_closed_without_the_player()
        {
            var lastWeek = LeaguePeriod.Of(LeagueKind.Weekly, Day("2026-12-07"));
            var closed = new LeagueGroup(lastWeek, 2);
            LeagueRecord record = LeagueRecord.None
                .Joining(closed, new LeagueName(12, 345))
                .Joining(new LeagueGroup(Month, 0), new LeagueName(1, 1))
                .Joining(new LeagueGroup(Week, 3), new LeagueName(1, 1));
            var result = new LeagueResult(LeagueKind.Weekly, "2026-12-07", new LeaguePlace(2), 30, new LeaguePoints(14), LeagueBand.Second);

            LeagueRecord after = record.Closing(closed, result);

            Assert.Equal(new[] { new LeagueGroup(Month, 0), new LeagueGroup(Week, 3) }, after.Groups);
            Assert.Equal(Option.Some(result), after.ResultIn(lastWeek));
            Assert.Equal(new[] { result }, after.Unseen);
            Assert.Equal(Option.None<LeagueResult>(), record.ResultIn(lastWeek));
            Assert.Equal(Option.None<LeagueResult>(), after.ResultIn(Week));
            Assert.Throws<InvalidOperationException>(() => after.Closing(closed, result));
            Assert.Throws<ArgumentException>(() => record.Closing(new LeagueGroup(Week, 3), result));
            Assert.Equal(new[] { new LeagueGroup(Week, 3) }, after.Without(new[] { new LeagueGroup(Month, 0), new LeagueGroup(Month, 1) }).Groups);
            Assert.Same(after, after.Without(new[] { closed }));
        }

        [Fact]
        public void A_result_has_a_place_and_its_group_ranked_at_least_that_many_players()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new LeagueResult(LeagueKind.Weekly, "2026-12-07", default, 3, new LeaguePoints(3), LeagueBand.First));
            Assert.Throws<ArgumentOutOfRangeException>(() => new LeagueResult(LeagueKind.Weekly, "2026-12-07", new LeaguePlace(4), 3, new LeaguePoints(3), LeagueBand.FourthToTenth));
        }

        private static DailyDay Day(string key) => DailyDay.Parse(key).TryGet(out DailyDay day) ? day : throw new XunitException(key + " is no day.");
    }
}
