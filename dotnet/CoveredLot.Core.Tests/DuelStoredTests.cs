using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Online;
using CoveredLot.Core.Session;
using CoveredLot.Core.Tests.Support;
using CoveredLotCloud;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using PuzzleCore;
using PuzzleCore.Jam;
using Xunit;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The duels' stored values (docs/duel-server.md): a duel's state at every stage, rated and a friend's, and a player's
    /// duel record, new and full. Each reads back from what it writes after Cloud Save and the module's SDK give it back,
    /// whole numbers without their ".0" and a text that looks like a date and a time read as a date, which is why moments are
    /// stored as their Unix seconds; and each is refused in any other shape. Only a rated duel's waiting stage has a waiting
    /// key, the second its result began to wait; every duel has a due key, its deadline while it is open and then the moment
    /// until which it is kept. A player who deleted their online data leaves a closed duel their rating and their play alone,
    /// and their opponent's record no trace of who they were. A record holds at most 3 waiting results, 100 results and 200
    /// blocked players and never a duel both open and waiting; it opens one attempt at a time, and blocks a player once,
    /// unblocking the first blocked past 200. A friend duel's state holds its code, and a rated one's none; a result names its
    /// kind only when it is a friend's, so that the records written before friend duels read as they are, and says it was
    /// withdrawn only when it was; and a code's item names its duel. A record gives a row of the rating board, with the badge
    /// it holds, once its rating has settled, and the row's keys read back as the row, or as none under the rating that takes
    /// a player off the board. A sign stands beside a name only for a player who chose one, so that what was written before
    /// there were signs reads as it is, and a record that no rated duel changed holds a badge once its player chose a sign.
    /// </summary>
    public sealed class DuelStoredTests
    {
        private static readonly DateTimeOffset Noon = new(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);
        private static readonly TimeSpan Hour = TimeSpan.FromHours(1);
        private static readonly TimeSpan Day = TimeSpan.FromDays(1);

        private static readonly FriendCode Code = Some(FriendCode.Parse("7KQ4MXT9"));

        private const string PlayerOne = "player-one-of-the-test";
        private const string PlayerTwo = "player-two-of-the-test";

        private static readonly DuelSide First = new(PlayerOne, Badges.Of(12, 345, PlayerSign.Snail), DuelRatings.Start);
        private static readonly DuelSide Second = new(PlayerTwo, Badges.Of(0, 65535), DuelRatings.Start with { Value = new RatingValue(1662.5) });

        private static readonly DailyResult Won = new(DailyEnd.Won, new Peak(new CapacityCount(4)), new PeakPar(new CapacityCount(4)));
        private static readonly DailyResult Failed = new(DailyEnd.Failed, new Peak(new CapacityCount(3)), new PeakPar(new CapacityCount(4)));

        [Fact]
        public void The_stand_in_gives_a_value_back_as_Cloud_Save_and_the_module_s_SDK_do()
        {
            Assert.Equal(JTokenType.Date, MemoryDuelCloud.GivenBack(new JValue("2026-12-20T12:00:00Z")).Type);
            Assert.Equal(JTokenType.String, MemoryDuelCloud.GivenBack(new JValue("2026-12-20")).Type);
            Assert.Equal(JTokenType.Integer, MemoryDuelCloud.GivenBack(new JValue(1500.0)).Type);
            Assert.Equal(JTokenType.Float, MemoryDuelCloud.GivenBack(new JValue(0.09)).Type);
            Assert.Equal(JTokenType.Integer, MemoryDuelCloud.GivenBack(new JObject { ["rating"] = new JObject { ["value"] = 1500.0 } })["rating"]!["value"]!.Type);
        }

        [Fact]
        public void A_duel_s_state_at_every_stage_reads_back_from_what_it_writes()
        {
            IReadOnlyList<DuelState> states = States();

            IReadOnlyList<DuelState> read = states.Select(state => DuelState.FromJson(MemoryDuelCloud.GivenBack(state.ToJson()))).ToList();

            Assert.Equal(
                new[]
                {
                    DuelStage.FirstPlaying, DuelStage.Waiting, DuelStage.SecondPlaying, DuelStage.Ended, DuelStage.Unanswered,
                    DuelStage.Withdrawn, DuelStage.Waiting, DuelStage.Ended, DuelStage.Withdrawn, DuelStage.Withdrawn, DuelStage.Ended,
                    DuelStage.Waiting,
                },
                read.Select(state => state.Progress.Stage));
            Assert.All(states.Zip(read), pair => Assert.True(
                JToken.DeepEquals(pair.First.ToJson(), pair.Second.ToJson()), pair.First.ToJson().ToString(Formatting.None)));
            Assert.Equal((DuelKind.Friend, Code), (read[^1].Progress.Kind, Some(read[^1].Code)));
            Assert.All(read.Take(read.Count - 1), state => Assert.False(state.Code.HasValue));
            Assert.Equal(Second, Some(read[3].Second));
            Assert.Equal((Noon + Hour).ToUnixTimeSeconds(), (long)states[1].ToJson()["since"]!);
        }

        [Fact]
        public void Only_a_rated_duel_s_waiting_stage_has_a_waiting_key_the_second_its_result_began_to_wait()
        {
            IReadOnlyList<DuelState> states = States();

            Assert.Equal(
                new[] { 0, (Noon + Hour).ToUnixTimeSeconds(), 0, 0, 0, 0, (Noon + Day).ToUnixTimeSeconds(), 0, 0, 0, 0, 0 },
                states.Select(state => state.WaitingKey));
        }

        [Fact]
        public void A_duel_s_due_key_is_its_deadline_while_it_is_open_and_then_the_moment_until_which_it_is_kept()
        {
            TimeSpan kept = DuelDeadlines.KeptAfterEnd;

            Assert.Equal(
                new[]
                {
                    Noon + Day, Noon + Hour + DuelDeadlines.WaitTime, Noon + 2 * Hour + Day, Noon + 3 * Hour + kept,
                    Noon + Hour + DuelDeadlines.WaitTime + kept, Noon + TimeSpan.FromMinutes(1) + kept, Noon + Day + DuelDeadlines.WaitTime,
                    Noon + 2 * Hour + Day + kept, Noon + 2 * Hour + kept, Noon + 3 * Hour + kept, Noon + 3 * Hour + kept,
                    Noon + Hour + DuelDeadlines.WaitTime,
                }.Select(due => due.ToUnixTimeSeconds()),
                States().Select(state => state.DueKey));
        }

        [Fact]
        public void A_player_who_deleted_their_data_leaves_a_closed_duel_their_rating_and_their_play_alone()
        {
            IReadOnlyList<DuelState> states = States();
            DuelState ended = states[3];

            DuelState left = ended.Without(PlayerOne);

            Assert.Equal(
                "{\"rating\":{\"value\":1500.0,\"deviation\":500.0,\"volatility\":0.09},\"play\":{\"end\":\"won\",\"peak\":4,\"par\":4}}",
                left.ToJson()["first"]!.ToString(Formatting.None));
            Assert.True(JToken.DeepEquals(ended.ToJson()["second"], left.ToJson()["second"]));
            Assert.Equal(new[] { PlayerTwo }, left.Players.Select(player => player.Player));
            Assert.False(left.SeatOf(PlayerOne).HasValue);
            Assert.Equal((DuelSeat.Second, false), (Some(left.SeatOf(PlayerTwo)), left.OpponentOf(PlayerTwo).HasValue));
            Assert.Equal((PlayerTwo, PlayerOne), (Some(ended.OpponentOf(PlayerOne)).Player, Some(ended.OpponentOf(PlayerTwo)).Player));
            Assert.All(states.Take(3), open => Assert.Throws<ArgumentException>(() => open.Without(PlayerOne)));
        }

        [Fact]
        public void A_stored_state_in_any_other_shape_is_refused()
        {
            IReadOnlyList<DuelState> states = States();
            JObject waiting = states[1].ToJson();
            JObject friend = states[^1].ToJson();
            JObject ended = states[3].ToJson();
            JToken secondSide = ended["second"]!;
            var firstSide = (JObject)ended["first"]!;
            JObject withdrawn = states[9].ToJson();

            JToken[] shapes =
            {
                new JValue("waiting"),
                With(waiting, "v", 2),
                With(waiting, "kind", "ranked"),
                With(waiting, "stage", "paused"),
                With(waiting, "since", "2026-12-20T13:00:00Z"),
                With(waiting, "since", -1),
                With(waiting, "opened", 1.5),
                With(waiting, "since", long.MaxValue),
                With(waiting, "more", 1),
                Without(waiting, "since"),
                Without(waiting, "first"),
                With(waiting, "second", secondSide),
                Without(states[3].ToJson(), "second"),
                With(waiting, "at", Noon.ToUnixTimeSeconds()),
                With(waiting, "code", Code.Text),
                Without(friend, "code"),
                With(friend, "code", "7KQ4 MXT9"),
                With(friend, "code", 7),
                With(friend, "kind", "rated"),
                With(waiting, "first", Without(Without(firstSide, "player"), "name")),
                With(ended, "first", Without(firstSide, "player")),
                With(ended, "first", Without(firstSide, "name")),
                With(ended, "first", With(firstSide, "sign", "none")),
                With(waiting, "first", Without(Without(Without(firstSide, "player"), "name"), "play")),
                With(ended, "first", Without(firstSide, "play")),
                With(withdrawn, "second", secondSide),
            };

            Assert.All(shapes, shape => Assert.Throws<FormatException>(() => DuelState.FromJson(shape)));
        }

        [Fact]
        public void A_new_record_holds_the_start_rating_and_nothing_else_and_reads_back()
        {
            JObject written = DuelRecord.New.ToJson();

            DuelRecord read = DuelRecord.FromJson(MemoryDuelCloud.GivenBack(written));

            Assert.Equal(
                "{\"v\":1,\"rating\":{\"value\":1500.0,\"deviation\":500.0,\"volatility\":0.09},\"waiting\":[],\"results\":[],\"blocked\":[]}",
                written.ToString(Formatting.None));
            Assert.True(JToken.DeepEquals(written, read.ToJson()));
            Assert.Equal(DuelRatings.Start, read.Rating);
            Assert.False(read.Changed.HasValue);
            Assert.False(read.Badge.HasValue);
            Assert.False(read.Open.HasValue);
        }

        [Fact]
        public void A_record_no_rated_duel_changed_holds_the_badge_of_a_player_who_chose_a_sign_and_gives_no_row()
        {
            DuelRecord record = DuelRecord.New.Showing(Badges.Of(3, 21, PlayerSign.Cup));
            JObject written = record.ToJson();

            DuelRecord read = DuelRecord.FromJson(MemoryDuelCloud.GivenBack(written));

            Assert.StartsWith(
                "{\"v\":1,\"rating\":{\"value\":1500.0,\"deviation\":500.0,\"volatility\":0.09},\"name\":[3,21],\"sign\":\"cup\",\"waiting\":[],",
                written.ToString(Formatting.None),
                StringComparison.Ordinal);
            Assert.True(JToken.DeepEquals(written, read.ToJson()));
            Assert.Equal((Option.Some(Badges.Of(3, 21, PlayerSign.Cup)), false, false), (read.Badge, read.Changed.HasValue, read.BoardRow.HasValue));
            Assert.Same(record, record.Showing(Badges.Of(3, 21, PlayerSign.Cup)));
        }

        [Fact]
        public void A_full_record_reads_back_from_what_it_writes()
        {
            JObject written = FullRecord();

            DuelRecord read = DuelRecord.FromJson(MemoryDuelCloud.GivenBack(written));

            Assert.True(JToken.DeepEquals(written, read.ToJson()), read.ToJson().ToString(Formatting.None));
            Assert.Equal((1662.5, 120.0, 0.0899), (read.Rating.Value.Points, read.Rating.Deviation.Points, read.Rating.Volatility.Value));
            Assert.Equal((Noon, Badges.Of(3, 21)), (Some(read.Changed), Some(read.Badge)));
            Assert.Equal(new OpenAttempt(Id('a'), DuelSeat.Second), Some(read.Open));
            Assert.Equal(new[] { Id('b'), Id('c'), Id('d') }, read.Waiting);
            Assert.Equal(
                new[]
                {
                    (Id('e'), DuelKind.Rated, DuelStage.Ended), (Id('f'), DuelKind.Rated, DuelStage.Unanswered),
                    (Id('8'), DuelKind.Friend, DuelStage.Ended), (Id('7'), DuelKind.Rated, DuelStage.Withdrawn),
                },
                read.Results.Select(result => (result.Duel, result.Kind, result.Stage)));
            KeptDuel played = read.Results[0];
            Assert.Equal((Noon, false), (played.At, played.Seen));
            Assert.Equal(new DuelOpponent("opponent-of-the-test", Badges.Of(7, 9)), Some(played.Opponent));
            Assert.Equal((1500, 1662), (Some(played.Rating).Before, Some(played.Rating).After));
            Assert.Equal((Option.Some(DuelLine.GoodDuel), Option.Some(DuelLine.Thanks)), (played.Said, played.Heard));
            Assert.All(read.Results.Skip(1), result => Assert.Equal((false, false), (result.Said.HasValue, result.Heard.HasValue)));
            Assert.IsType<DuelPlay.Unsent>(read.Results[1].Mine);
            Assert.False(read.Results[1].Theirs.HasValue);
            Assert.Equal(new[] { "blocked-player-of-the-test" }, read.Blocked);
        }

        [Fact]
        public void A_stored_record_in_any_other_shape_is_refused()
        {
            JObject full = FullRecord();
            JObject result = (JObject)full["results"]![0]!;
            JObject voided = (JObject)full["results"]![1]!;

            JToken[] shapes =
            {
                new JArray(),
                With(full, "v", 2),
                With(full, "changed", "2026-12-20T12:00:00Z"),
                Without(full, "name"),
                With(Without(Without(full, "name"), "changed"), "sign", "cup"),
                With(full, "name", new JArray(3)),
                With(full, "name", "Teal Trailer"),
                With(full, "sign", "none"),
                With(full, "sign", 4),
                With(full, "waiting", new JArray(Hex('b'), Hex('c'), Hex('d'), Hex('9'))),
                With(full, "waiting", new JArray(Hex('a'))),
                With(full, "waiting", new JArray("not a duel")),
                With(full, "blocked", new JArray(Enumerable.Range(0, DuelRecord.MostBlocked + 1).Select(index => "player-" + index.ToString(CultureInfo.InvariantCulture)))),
                With(full, "results", new JArray(Enumerable.Repeat(result, DuelRules.ResultsKept + 1))),
                With(full, "results", new JArray(Without(result, "seen"))),
                With(full, "results", new JArray(With(result, "opponent", new JObject { ["player"] = "p", ["name"] = new JArray(7) }))),
                With(full, "results", new JArray(With(result, "at", 1.5))),
                With(full, "results", new JArray(With(result, "kind", "rated"))),
                With(full, "results", new JArray(With(result, "kind", "ranked"))),
                With(full, "results", new JArray(With(result, "withdrawn", true))),
                With(full, "results", new JArray(With(voided, "withdrawn", false))),
                With(full, "results", new JArray(With(voided, "withdrawn", 1))),
                With(full, "results", new JArray(With(result, "said", "so close"))),
                With(full, "results", new JArray(With(result, "heard", 4))),
                With(full, "results", new JArray(Without(result, "opponent"))),
                With(full, "results", new JArray(With(voided, "heard", "thanks"))),
                With(full, "results", new JArray(With((JObject)full["results"]![2]!, "said", "thanks"))),
                With(full, "open", new JObject { ["duel"] = Hex('a'), ["seat"] = "third" }),
                With(full, "rating", new JObject { ["value"] = 1500.0, ["deviation"] = 0.0, ["volatility"] = 0.09 }),
                With(full, "rating", new JObject { ["value"] = 1500.0, ["deviation"] = 500.0 }),
                With(full, "more", 1),
                Without(full, "blocked"),
            };

            Assert.All(shapes, shape => Assert.Throws<FormatException>(() => DuelRecord.FromJson(shape)));
        }

        [Theory]
        [InlineData(75.0, true)]
        [InlineData(75.1, false)]
        [InlineData(500.0, false)]
        public void A_record_gives_a_row_of_the_rating_board_once_its_rating_has_settled(double deviation, bool onTheBoard)
        {
            JObject stored = With(FullRecord(), "rating", new JObject { ["value"] = 1839.6, ["deviation"] = deviation, ["volatility"] = 0.06 });

            Option<BoardRow> row = DuelRecord.FromJson(stored).BoardRow;

            Assert.Equal(onTheBoard ? Option.Some(new BoardRow(Badges.Of(3, 21), 1840, Noon)) : Option.None<BoardRow>(), row);
        }

        [Fact]
        public void A_record_whose_rating_never_changed_gives_no_row() => Assert.False(DuelRecord.New.BoardRow.HasValue);

        [Theory]
        [InlineData("none")]
        [InlineData("heart")]
        public void A_row_s_keys_hold_its_rating_its_last_duel_its_name_and_its_sign_or_none_and_read_back_as_the_row(string sign)
        {
            var row = new BoardRow(new PlayerBadge(new LeagueName(3, 21), LeagueAnswerJson.SignNamed(sign)), 1840, Noon);

            var keys = new JObject(BoardRow.KeysOf(Option.Some(row)));

            Assert.Equal(
                "{\"rating\":1840,\"last-duel\":" + Noon.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture) + ",\"name\":[3,21],\"sign\":\"" + sign + "\"}",
                keys.ToString(Formatting.None));
            Assert.Equal(row, Some(BoardRow.Of((JObject)MemoryDuelCloud.GivenBack(keys))));
        }

        [Fact]
        public void A_row_written_before_there_were_signs_reads_as_one_without()
        {
            var keys = new JObject(BoardRow.KeysOf(Option.Some(new BoardRow(Badges.Of(3, 21, PlayerSign.Heart), 1840, Noon))));

            Assert.Equal(new BoardRow(Badges.Of(3, 21), 1840, Noon), Some(BoardRow.Of((JObject)MemoryDuelCloud.GivenBack(Without(keys, "sign")))));
        }

        [Fact]
        public void No_row_is_a_rating_of_0_alone_which_reads_back_as_no_row_whatever_the_other_keys_still_hold()
        {
            var none = new JObject(BoardRow.KeysOf(Option.None<BoardRow>()));
            var left = new JObject(BoardRow.KeysOf(Option.Some(new BoardRow(Badges.Of(3, 21), 1840, Noon)))) { ["rating"] = 0 };

            Assert.Equal("{\"rating\":0}", none.ToString(Formatting.None));
            Assert.False(BoardRow.Of((JObject)MemoryDuelCloud.GivenBack(none)).HasValue);
            Assert.False(BoardRow.Of(left).HasValue);
        }

        [Fact]
        public void A_row_s_keys_in_any_other_shape_are_refused()
        {
            var keys = (JObject)MemoryDuelCloud.GivenBack(new JObject(BoardRow.KeysOf(Option.Some(new BoardRow(Badges.Of(3, 21), 1840, Noon)))));
            Assert.True(BoardRow.Of(keys).HasValue);
            JObject[] shapes =
            {
                Without(keys, "rating"),
                With(keys, "rating", -1),
                With(keys, "rating", 1840.5),
                With(keys, "rating", "1840"),
                Without(keys, "last-duel"),
                With(keys, "last-duel", "2026-12-20T12:00:00Z"),
                Without(keys, "name"),
                With(keys, "name", new JArray(3)),
                With(keys, "sign", "dog"),
                With(keys, "sign", 4),
            };

            Assert.All(shapes, shape => Assert.Throws<FormatException>(() => BoardRow.Of(shape)));
        }

        [Fact]
        public void A_code_s_item_names_its_duel_and_is_refused_in_any_other_shape()
        {
            var stored = new FriendCodeDuel(Id('a'));
            JObject written = stored.ToJson();

            Assert.Equal("{\"v\":1,\"duel\":\"" + Hex('a') + "\"}", written.ToString(Formatting.None));
            Assert.Equal(stored, FriendCodeDuel.FromJson(MemoryDuelCloud.GivenBack(written)));
            Assert.All(
                new JToken[] { new JValue(Hex('a')), With(written, "v", 2), With(written, "duel", "a duel"), With(written, "more", 1), Without(written, "duel") },
                shape => Assert.Throws<FormatException>(() => FriendCodeDuel.FromJson(shape)));
        }

        [Fact]
        public void A_friend_duel_has_a_code_and_a_rated_one_none()
        {
            DuelState friend = DuelState.OpenedForFriend(Code, First, Noon);
            DuelState rated = DuelState.OpenedRated(First, Noon);

            Assert.Throws<ArgumentException>(() => new DuelState(friend.Progress, Option.None<FriendCode>(), First, Option.None<DuelSide>()));
            Assert.Throws<ArgumentException>(() => new DuelState(rated.Progress, Option.Some(Code), First, Option.None<DuelSide>()));
        }

        [Fact]
        public void A_record_opens_one_attempt_at_a_time_and_blocks_a_player_once_unblocking_the_first_blocked_past_200()
        {
            DuelRecord open = DuelRecord.New.Opening(new OpenAttempt(Id('a'), DuelSeat.First));
            DuelRecord blocked = Enumerable.Range(0, DuelRecord.MostBlocked + 1)
                .Aggregate(DuelRecord.New, (record, index) => record.Blocking("player-" + index.ToString(CultureInfo.InvariantCulture)));

            Assert.Throws<InvalidOperationException>(() => open.Opening(new OpenAttempt(Id('b'), DuelSeat.Second)));
            Assert.Same(blocked, blocked.Blocking("player-200"));
            Assert.Equal(DuelRecord.MostBlocked, blocked.Blocked.Count);
            Assert.False(blocked.HasBlocked("player-0"));
            Assert.Equal(new[] { "player-1", "player-200" }, new[] { blocked.Blocked[0], blocked.Blocked[^1] });
            Assert.Equal(new[] { Id('a') }, open.Unsettled);
            Assert.Empty(open.Dropping(Id('a')).Unsettled);
        }

        [Fact]
        public void A_record_forgets_a_player_as_an_opponent_and_among_the_blocked_and_is_the_same_when_it_does_not_name_them()
        {
            const string gone = "opponent-of-the-test";
            DuelRecord record = DuelRecord.FromJson(With(FullRecord(), "blocked", new JArray("blocked-player-of-the-test", gone)));

            DuelRecord forgetting = record.Forgetting(gone);

            Assert.Equal(
                record.Results.Select(result => result with
                {
                    Opponent = Option.None<DuelOpponent>(), Said = Option.None<DuelLine>(), Heard = Option.None<DuelLine>(),
                }),
                forgetting.Results);
            Assert.Equal(new[] { "blocked-player-of-the-test" }, forgetting.Blocked);
            Assert.Equal((record.Rating, record.Open, record.Changed, record.Badge), (forgetting.Rating, forgetting.Open, forgetting.Changed, forgetting.Badge));
            Assert.Equal(record.Waiting, forgetting.Waiting);
            JObject written = forgetting.ToJson();
            Assert.DoesNotContain(gone, written.ToString(Formatting.None), StringComparison.Ordinal);
            Assert.True(JToken.DeepEquals(written, DuelRecord.FromJson(MemoryDuelCloud.GivenBack(written)).ToJson()));
            Assert.Same(forgetting, forgetting.Forgetting(gone));
            Assert.Equal(new[] { gone }, record.Forgetting("blocked-player-of-the-test").Blocked);
        }

        [Fact]
        public void A_record_hears_the_first_line_of_a_duel_s_opponent_alone_and_none_once_the_player_has_blocked_them()
        {
            const string opponent = "opponent-of-the-test";
            JObject full = FullRecord();
            JObject silent = With(full, "results", new JArray(Without(Without((JObject)full["results"]![0]!, "said"), "heard"), full["results"]![1]!, full["results"]![2]!));
            DuelRecord record = DuelRecord.FromJson(silent);

            DuelRecord hearing = record.Hearing(Id('e'), DuelLine.WellPlayed, opponent);

            Assert.Equal(Option.Some(DuelLine.WellPlayed), hearing.Results[0].Heard);
            Assert.Equal(record.Results.Skip(1), hearing.Results.Skip(1));
            Assert.Same(hearing, hearing.Hearing(Id('e'), DuelLine.Thanks, opponent));
            Assert.Same(record, record.Hearing(Id('e'), DuelLine.Thanks, "another-player-of-the-test"));
            Assert.Same(record, record.Hearing(Id('f'), DuelLine.Thanks, opponent));
            Assert.Same(record, record.Hearing(Id('8'), DuelLine.Thanks, opponent));
            Assert.Same(record, record.Hearing(Id('9'), DuelLine.Thanks, opponent));
            DuelRecord blocking = record.Blocking(opponent);
            Assert.Same(blocking, blocking.Hearing(Id('e'), DuelLine.Thanks, opponent));
            Assert.Equal(Option.Some(DuelLine.Thanks), record.Saying(Id('e'), DuelLine.Thanks).Results[0].Said);
        }

        /// <summary>
        /// A duel at every stage: opened; the first result waiting; taken; ended; void; withdrawn; waiting with the first's
        /// attempt not sent; ended with the second's not sent; withdrawn once the first result was in, its player gone, and once
        /// it was taken, its second player gone; ended with neither player left; and a friend's duel waiting.
        /// </summary>
        private static IReadOnlyList<DuelState> States()
        {
            DuelState opened = DuelState.OpenedRated(First, Noon);
            DuelState waiting = Some(opened.SentBy(DuelSeat.First, Won, Noon + Hour));
            DuelState taken = Some(waiting.TakenBy(Second, Noon + 2 * Hour));
            DuelState ended = Some(taken.SentBy(DuelSeat.Second, Failed, Noon + 3 * Hour));
            DuelState friend = Some(DuelState.OpenedForFriend(Code, First, Noon).SentBy(DuelSeat.First, Won, Noon + Hour));
            return new[]
            {
                opened,
                waiting,
                taken,
                ended,
                waiting.ReadAt(Noon + Hour + DuelDeadlines.WaitTime),
                opened.WithdrawnAt(Noon + TimeSpan.FromMinutes(1)),
                opened.ReadAt(Noon + Day),
                taken.ReadAt(Noon + 2 * Hour + Day),
                waiting.WithdrawnAt(Noon + 2 * Hour).Without(PlayerOne),
                taken.WithdrawnAt(Noon + 3 * Hour).Without(PlayerTwo),
                ended.Without(PlayerOne).Without(PlayerTwo),
                friend,
            };
        }

        /// <summary>
        /// A record with a changed rating, an open attempt, 3 waiting results, a played result after which both players said a
        /// line, a void one, a friend duel's with a try never sent and a withdrawn one, and a block.
        /// </summary>
        private static JObject FullRecord()
        {
            string noon = Noon.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture);
            string dayBefore = (Noon - Day).ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture);
            return JObject.Parse(
                "{\"v\":1,\"rating\":{\"value\":1662.5,\"deviation\":120.0,\"volatility\":0.0899},\"changed\":" + noon
                + ",\"name\":[3,21],\"open\":{\"duel\":\"" + Hex('a') + "\",\"seat\":\"second\"},\"waiting\":[\"" + Hex('b') + "\",\"" + Hex('c') + "\",\"" + Hex('d') + "\"],"
                + "\"results\":[{\"duel\":\"" + Hex('e') + "\",\"at\":" + noon + ",\"mine\":{\"end\":\"won\",\"peak\":4,\"par\":4},"
                + "\"theirs\":{\"end\":\"failed\",\"peak\":3,\"par\":4},\"opponent\":{\"player\":\"opponent-of-the-test\",\"name\":[7,9]},"
                + "\"rating\":{\"before\":1500,\"after\":1662},\"said\":\"good-duel\",\"heard\":\"thanks\",\"seen\":false},"
                + "{\"duel\":\"" + Hex('f') + "\",\"at\":" + dayBefore + ",\"mine\":{\"end\":\"unsent\"},\"seen\":true},"
                + "{\"duel\":\"" + Hex('8') + "\",\"at\":" + dayBefore + ",\"mine\":{\"end\":\"won\",\"peak\":4,\"par\":4},\"kind\":\"friend\","
                + "\"theirs\":{\"end\":\"unsent\"},\"opponent\":{\"player\":\"opponent-of-the-test\",\"name\":[7,9]},\"seen\":true},"
                + "{\"duel\":\"" + Hex('7') + "\",\"at\":" + dayBefore + ",\"mine\":{\"end\":\"unsent\"},\"withdrawn\":true,\"seen\":false}],"
                + "\"blocked\":[\"blocked-player-of-the-test\"]}");
        }

        private static JObject With(JObject value, string field, JToken replacement)
        {
            var changed = (JObject)value.DeepClone();
            changed[field] = replacement;
            return changed;
        }

        private static JObject Without(JObject value, string field)
        {
            var changed = (JObject)value.DeepClone();
            Assert.True(changed.Remove(field), field + " is not there to take out.");
            return changed;
        }

        private static string Hex(char digit) => new(digit, DuelId.Length);

        private static DuelId Id(char digit) =>
            DuelId.Parse(Hex(digit)).TryGet(out DuelId? duel) ? duel : throw new XunitException(digit + " gives no duel's id.");

        private static T Some<T>(Option<T> option) => option.TryGet(out T? value) ? value : throw new XunitException("There is no value.");
    }
}
