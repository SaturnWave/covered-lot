using System;
using System.Linq;
using System.Threading.Tasks;
using CoveredLot.Core.Online;
using CoveredLot.Core.Session;
using CoveredLot.Core.Tests.Support;
using CoveredLotCloud;
using PuzzleCore;
using Xunit;
using Xunit.Sdk;
using ModuleDuels = CoveredLotCloud.Duels;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The friend duels' server side (Q196, docs/duel-server.md section 5). CreateFriendDuel resumes the player's open attempt
    /// of either kind, or opens a friend duel on a board from the pool, which they play first; the code that leads to it is
    /// written before the player's record lists the duel, and no answer shows it before the first result is in, sent or run
    /// out of its time. JoinFriendDuel gives the duel to the friend who types the code in, who plays second, and resumes their
    /// attempt when they type it again. The friend's result ends the duel for both players and changes no rating. A code is
    /// refused at the first check it fails, in DuelJoinRefusal's order, which leaves the duel as it is: one that leads to no
    /// result yet, or to a duel whose first player deleted their online data, or between two players one of whom blocked the
    /// other, is unknown; one's own; one a friend took; one nobody took in 7 days; and any code while another attempt is open.
    /// No rated StartDuel takes a friend duel, but its two players are not paired in a rated one within a day. A friend another
    /// call beats is told so, and an attempt another call of the player opens first stands, with the duel this call took or
    /// opened put back.
    /// </summary>
    public sealed class FriendDuelsTests : DuelServerTests
    {
        private const string Four = "player-four-of-the-test";

        [Fact]
        public async Task CreateFriendDuel_opens_a_friend_duel_on_a_pool_board_which_the_player_plays_first_for_24_hours()
        {
            string answer = await CreateFriendAsync(One, Noon);

            Assert.Equal(PlayingText(Id(1), "first", Noon + Day, DuelKind.Friend), answer);
            DuelState state = Cloud.StateOf(Id(1));
            Assert.Equal((DuelKind.Friend, DuelStage.FirstPlaying), (state.Progress.Kind, state.Progress.Stage));
            Assert.Equal(Code(1), Some(state.Code));
            Assert.Equal(0, Cloud.WaitingKeyOf(Id(1)));
            Assert.Equal(new OpenAttempt(Id(1), DuelSeat.First), OpenOf(One));
            Assert.Equal(15, Pool.Slots.Count);
        }

        [Fact]
        public async Task The_code_leads_to_the_duel_before_the_player_s_record_lists_it()
        {
            _ = await CreateFriendAsync(One, Noon);

            Assert.Equal(
                new[] { "read code " + Code(1).Text, "create duel " + Id(1).Hex, "write code " + Code(1).Text, "write record " + One },
                Cloud.Calls.TakeLast(4));
        }

        [Fact]
        public async Task CreateFriendDuel_and_StartDuel_each_resume_the_open_attempt_of_the_other_s_kind()
        {
            string friend = await CreateFriendAsync(One, Noon);
            string rated = await StartAsync(Two, Noon);

            Assert.Equal(friend, await CreateFriendAsync(One, Noon + Hour));
            Assert.Equal(friend, await StartAsync(One, Noon + Hour));
            Assert.Equal(rated, await CreateFriendAsync(Two, Noon + Hour));
            Assert.Equal(new[] { Id(1), Id(2) }, Cloud.Duels);
        }

        [Fact]
        public async Task The_first_result_waits_with_the_code_which_no_answer_showed_before_it()
        {
            string created = await CreateFriendAsync(One, Noon);
            string whilePlaying = await GetAsync(One, Noon + Minute);
            string record = DuelRecordJson(WonAlongTheParPath(), Id(1));

            string sent = await SubmitAsync(One, Noon + Hour, record);
            string waiting = await GetAsync(One, Noon + 2 * Hour);

            Assert.DoesNotContain(Code(1).Text, created, StringComparison.Ordinal);
            Assert.Equal(UnratedText(AttemptText(Id(1), "first", Noon + Day, DuelKind.Friend), null, null), whilePlaying);
            string result = FriendWaitingText(Id(1), WonPlay, Noon + Hour, Option.Some(Code(1)));
            Assert.Equal("{\"verdict\":\"waiting\",\"waiting\":" + result + "}", sent);
            Assert.Equal(UnratedText(null, result, null), waiting);
            Assert.Equal(0, Cloud.WaitingKeyOf(Id(1)));
            Assert.Equal(record, Sent(Id(1), DuelSeat.First));
        }

        [Fact]
        public async Task An_attempt_not_sent_in_24_hours_waits_as_a_concession_with_its_code_and_a_friend_wins_against_it()
        {
            _ = await CreateFriendAsync(One, Noon);

            string answer = await GetAsync(One, Noon + Day);
            string joined = await JoinFriendAsync(Two, Noon + Day + Hour, Code(1).Text);
            string ended = await SubmitAsync(Two, Noon + Day + 2 * Hour, DuelRecordJson(WonAlongTheParPath(), Id(1)));

            Assert.Equal(UnratedText(null, FriendWaitingText(Id(1), UnsentPlay, Noon + Day, Option.Some(Code(1))), null), answer);
            Assert.Equal(PlayingText(Id(1), "second", Noon + Day + Hour + Day, DuelKind.Friend), joined);
            Assert.Equal(
                EndedText(FriendResultText(Id(1), "won", WonPlay, UnsentPlay, BadgeOf(One), Noon + Day + 2 * Hour, isNew: false), Option.None<string>()),
                ended);
        }

        [Fact]
        public async Task JoinFriendDuel_gives_the_duel_s_board_for_24_hours_and_the_first_player_s_result_then_shows_no_code()
        {
            await WaitForAFriendAsync(One, Noon, 1);

            string answer = await JoinFriendAsync(Two, Noon + Hour, Code(1).Text);
            string first = await GetAsync(One, Noon + 2 * Hour);

            Assert.Equal(PlayingText(Id(1), "second", Noon + Hour + Day, DuelKind.Friend), answer);
            Assert.Equal((DuelStage.SecondPlaying, Two), (Cloud.StateOf(Id(1)).Progress.Stage, SecondOf(Id(1)).Player));
            Assert.Equal(new OpenAttempt(Id(1), DuelSeat.Second), OpenOf(Two));
            Assert.Equal(UnratedText(null, FriendWaitingText(Id(1), WonPlay, Noon, Option.None<FriendCode>()), null), first);
        }

        [Fact]
        public async Task Typing_the_code_again_resumes_the_attempt_and_opens_it_in_a_record_that_a_failed_call_left_without_it()
        {
            await WaitForAFriendAsync(One, Noon, 1);
            string joined = await JoinFriendAsync(Two, Noon + Hour, Code(1).Text);

            string again = await JoinFriendAsync(Two, Noon + 2 * Hour, Code(1).Text);
            Cloud.ChangeRecord(Two, record => record.Dropping(Id(1)));
            string repaired = await JoinFriendAsync(Two, Noon + 3 * Hour, Code(1).Text);

            Assert.Equal(joined, again);
            Assert.Equal(joined, repaired);
            Assert.Equal(new OpenAttempt(Id(1), DuelSeat.Second), OpenOf(Two));
        }

        [Fact]
        public async Task The_friend_s_result_ends_the_duel_for_both_players_and_changes_no_rating()
        {
            string firstRecord = await WaitForAFriendAsync(One, Noon, 1);
            _ = await JoinFriendAsync(Two, Noon + Hour, Code(1).Text);
            GameSession failed = FailedAlongALosingOrder();
            string secondRecord = DuelRecordJson(failed, Id(1));
            string failedPlay = PlayText("failed", failed.Peak.Bays.Value);
            DateTimeOffset end = Noon + 2 * Hour;

            string second = await SubmitAsync(Two, end, secondRecord);
            string first = await GetAsync(One, end + Minute);

            Assert.Equal(EndedText(FriendResultText(Id(1), "lost", failedPlay, WonPlay, BadgeOf(One), end, isNew: false), firstRecord), second);
            Assert.Equal(UnratedText(null, null, FriendResultText(Id(1), "won", WonPlay, failedPlay, BadgeOf(Two), end, isNew: true)), first);
            Assert.All(new[] { One, Two }, player =>
            {
                DuelRecord record = Cloud.RecordOf(player);
                KeptDuel kept = Assert.Single(record.Results);
                Assert.Equal((DuelKind.Friend, false), (kept.Kind, kept.Rating.HasValue));
                Assert.Equal((DuelRatings.Start, false), (record.Rating, record.Changed.HasValue));
                Assert.Empty(record.Unsettled);
            });
            Assert.Equal(ReplaysText(firstRecord, secondRecord), await ReplaysAsync(One, end + Hour, Id(1).Hex));
        }

        [Fact]
        public async Task Text_that_is_no_code_and_a_code_no_duel_has_are_unknown_and_write_nothing()
        {
            await AssertRefusedAsync(Two, Noon, "not a code", DuelJoinRefusal.UnknownCode);
            await AssertRefusedAsync(Two, Noon, Code(9).Text.ToLowerInvariant() + " ", DuelJoinRefusal.UnknownCode);
            await AssertRefusedAsync(Two, Noon, Code(9).Text, DuelJoinRefusal.UnknownCode);

            Assert.Equal(new[] { "read code " + Code(9).Text }, Cloud.Calls);
        }

        [Fact]
        public async Task A_code_whose_first_result_is_not_in_or_whose_duel_is_gone_is_unknown()
        {
            _ = await CreateFriendAsync(One, Noon);
            await AssertRefusedAsync(Two, Noon + Hour, Code(1).Text, DuelJoinRefusal.UnknownCode);
            await AssertRefusedAsync(One, Noon + Hour, Code(1).Text, DuelJoinRefusal.UnknownCode);
            Assert.Equal(DuelStage.FirstPlaying, Cloud.StateOf(Id(1)).Progress.Stage);

            Cloud.DeleteDuel(Id(1));

            await AssertRefusedAsync(Two, Noon + Hour, Code(1).Text, DuelJoinRefusal.UnknownCode);
        }

        [Fact]
        public async Task A_player_s_own_code_is_refused_while_it_waits_and_once_it_went_void()
        {
            await WaitForAFriendAsync(One, Noon, 1);

            await AssertRefusedAsync(One, Noon + Hour, Code(1).Text, DuelJoinRefusal.OwnCode);
            await AssertRefusedAsync(One, Noon + Week, Code(1).Text, DuelJoinRefusal.OwnCode);
        }

        [Fact]
        public async Task A_code_one_friend_took_is_refused_as_taken_while_they_play_and_to_them_too_once_the_duel_ended()
        {
            await WaitForAFriendAsync(One, Noon, 1);
            _ = await JoinFriendAsync(Two, Noon + Hour, Code(1).Text);

            await AssertRefusedAsync(Three, Noon + 2 * Hour, Code(1).Text, DuelJoinRefusal.Taken);
            _ = await SubmitAsync(Two, Noon + 3 * Hour, DuelRecordJson(FailedAlongALosingOrder(), Id(1)));
            await AssertRefusedAsync(Three, Noon + 4 * Hour, Code(1).Text, DuelJoinRefusal.Taken);
            await AssertRefusedAsync(Two, Noon + 4 * Hour, Code(1).Text, DuelJoinRefusal.Taken);

            Assert.Equal(Two, SecondOf(Id(1)).Player);
        }

        [Fact]
        public async Task A_code_is_good_for_7_days_from_the_first_result_then_expired_and_its_duel_void()
        {
            await WaitForAFriendAsync(One, Noon, 1);
            await WaitForAFriendAsync(One, Noon, 2);

            string lastSecond = await JoinFriendAsync(Two, Noon + Week - TimeSpan.FromSeconds(1), Code(1).Text);
            await AssertRefusedAsync(Three, Noon + Week, Code(2).Text, DuelJoinRefusal.Expired);
            string first = await GetAsync(One, Noon + Week);

            Assert.Equal(PlayingText(Id(1), "second", Noon + Week - TimeSpan.FromSeconds(1) + Day, DuelKind.Friend), lastSecond);
            Assert.Equal(
                UnratedText(
                    null,
                    FriendWaitingText(Id(1), WonPlay, Noon, Option.None<FriendCode>()),
                    VoidText(Id(2), WonPlay, Noon + Week, isNew: true, DuelKind.Friend)),
                first);
        }

        [Fact]
        public async Task With_another_attempt_open_a_code_is_refused_and_still_waits_for_the_player()
        {
            await WaitForAFriendAsync(One, Noon, 1);
            _ = await StartAsync(Two, Noon + Hour);

            await AssertRefusedAsync(Two, Noon + Hour, Code(1).Text, DuelJoinRefusal.AttemptOpen);
            _ = await SubmitAsync(Two, Noon + 2 * Hour, DuelRecordJson(WonAlongTheParPath(), Id(2)));
            string joined = await JoinFriendAsync(Two, Noon + 3 * Hour, Code(1).Text);

            Assert.Equal(PlayingText(Id(1), "second", Noon + 3 * Hour + Day, DuelKind.Friend), joined);
        }

        [Fact]
        public async Task Between_two_players_either_of_whom_blocked_the_other_a_code_is_unknown_and_a_third_still_takes_it()
        {
            await PlayToAnEndAsync(One, Two, Noon);
            Assert.Equal(Blocked, await BlockAsync(Two, Noon + 3 * Hour, Id(1).Hex));
            DateTimeOffset later = Noon + Day;
            await WaitForAFriendAsync(One, later, 2, code: 1);
            await WaitForAFriendAsync(Two, later, 3, code: 2);

            await AssertRefusedAsync(Two, later + Hour, Code(1).Text, DuelJoinRefusal.UnknownCode);
            await AssertRefusedAsync(One, later + Hour, Code(2).Text, DuelJoinRefusal.UnknownCode);
            await AssertRefusedAsync(Two, later + Week, Code(1).Text, DuelJoinRefusal.UnknownCode);
            string third = await JoinFriendAsync(Three, later + Hour, Code(1).Text);

            Assert.Equal(PlayingText(Id(2), "second", later + Hour + Day, DuelKind.Friend), third);
        }

        [Fact]
        public async Task With_three_results_waiting_CreateFriendDuel_says_full_and_a_friend_s_code_is_still_taken()
        {
            await WaitForAFriendAsync(One, Noon, 1);
            _ = await WaitWithAWinAsync(One, Noon, Id(2));
            await WaitForAFriendAsync(One, Noon, 3, code: 2);
            await WaitForAFriendAsync(Two, Noon, 4, code: 3);

            string full = await CreateFriendAsync(One, Noon + Hour);
            string joined = await JoinFriendAsync(One, Noon + Hour, Code(3).Text);

            Assert.Equal("{\"state\":\"full\"}", full);
            Assert.Equal(PlayingText(Id(4), "second", Noon + Hour + Day, DuelKind.Friend), joined);
        }

        [Fact]
        public async Task With_an_empty_pool_CreateFriendDuel_says_no_board_and_writes_no_duel_and_no_code()
        {
            Pool = new MemoryDuelPool();

            string answer = await CreateFriendAsync(One, Noon);

            Assert.Equal("{\"state\":\"no-board\"}", answer);
            Assert.Empty(Cloud.Duels);
            Assert.DoesNotContain(Cloud.Calls, call => call.StartsWith("write code", StringComparison.Ordinal));
        }

        [Fact]
        public async Task A_drawn_code_that_another_duel_has_is_drawn_again_and_three_in_a_row_fail_the_call()
        {
            Cloud.WriteCode(Code(1), Id(90));
            _ = await CreateFriendAsync(One, Noon);
            Cloud.WriteCode(Code(3), Id(90));
            Cloud.WriteCode(Code(4), Id(90));
            Cloud.WriteCode(Code(5), Id(90));

            await Assert.ThrowsAsync<InvalidOperationException>(() => CreateFriendAsync(Two, Noon));

            Assert.Equal(Code(2), Some(Cloud.StateOf(Id(1)).Code));
            Assert.False(Cloud.RecordOf(Two).Open.HasValue);
        }

        [Fact]
        public async Task No_StartDuel_takes_a_friend_duel_s_result()
        {
            await WaitForAFriendAsync(One, Noon, 1);

            string started = await StartAsync(Two, Noon + Hour);

            Assert.Equal(PlayingText(Id(2), "first", Noon + Hour + Day), started);
            Assert.Equal(DuelStage.Waiting, Cloud.StateOf(Id(1)).Progress.Stage);
        }

        [Fact]
        public async Task A_friend_duel_s_players_are_not_paired_in_a_rated_one_within_a_day_and_may_play_friend_duels_at_once()
        {
            await WaitForAFriendAsync(One, Noon, 1);
            _ = await JoinFriendAsync(Two, Noon, Code(1).Text);
            _ = await SubmitAsync(Two, Noon, DuelRecordJson(FailedAlongALosingOrder(), Id(1)));
            _ = await WaitWithAWinAsync(One, Noon + Hour, Id(2));
            await WaitForAFriendAsync(One, Noon + Hour, 3, code: 2);

            string rated = await StartAsync(Two, Noon + 2 * Hour);
            _ = await SubmitAsync(Two, Noon + 2 * Hour, DuelRecordJson(WonAlongTheParPath(), Id(4)));
            string friend = await JoinFriendAsync(Two, Noon + 2 * Hour, Code(2).Text);

            Assert.Equal(PlayingText(Id(4), "first", Noon + 2 * Hour + Day), rated);
            Assert.Equal(PlayingText(Id(3), "second", Noon + 2 * Hour + Day, DuelKind.Friend), friend);
        }

        [Fact]
        public async Task A_friend_another_call_beats_to_the_duel_is_told_it_is_taken()
        {
            await WaitForAFriendAsync(One, Noon, 1);
            var other = new DuelSide(Four, Badges.Of(9, 9), DuelRatings.Start);
            Cloud.BeforeNextDuelWrite(() => Cloud.ChangeDuel(Id(1), state => Some(state.TakenBy(other, Noon + Hour))));

            await AssertRefusedAsync(Two, Noon + Hour, Code(1).Text, DuelJoinRefusal.Taken);

            Assert.Equal(Four, SecondOf(Id(1)).Player);
            Assert.False(Cloud.RecordOf(Two).Open.HasValue);
        }

        [Fact]
        public async Task A_duel_other_calls_change_before_every_write_fails_the_call_and_still_waits()
        {
            await WaitForAFriendAsync(One, Noon, 1);
            for (int write = 0; write < ModuleDuels.DuelWriteAttempts; write++)
            {
                Cloud.BeforeNextDuelWrite(() => Cloud.ChangeDuel(Id(1), state => state));
            }

            await Assert.ThrowsAsync<InvalidOperationException>(() => JoinFriendAsync(Two, Noon + Hour, Code(1).Text));

            Assert.Equal(DuelStage.Waiting, Cloud.StateOf(Id(1)).Progress.Stage);
            Assert.False(Cloud.RecordOf(Two).Open.HasValue);
        }

        [Fact]
        public async Task When_another_call_of_the_player_opens_an_attempt_first_the_friend_s_result_waits_again_with_its_code()
        {
            await WaitForAFriendAsync(One, Noon, 1);
            _ = await GetAsync(One, Noon);
            Cloud.BeforeNextRecordWrite(() => { });
            Cloud.BeforeNextRecordWrite(() => OpenElsewhere(Two, Id(99), Noon + Hour));

            await AssertRefusedAsync(Two, Noon + Hour, Code(1).Text, DuelJoinRefusal.AttemptOpen);
            string first = await GetAsync(One, Noon + 2 * Hour);

            Assert.False(Cloud.StateOf(Id(1)).Second.HasValue);
            Assert.Equal(new OpenAttempt(Id(99), DuelSeat.First), OpenOf(Two));
            Assert.Equal(UnratedText(null, FriendWaitingText(Id(1), WonPlay, Noon, Option.Some(Code(1))), null), first);
        }

        [Fact]
        public async Task When_another_call_with_the_same_code_opens_the_attempt_first_both_answer_that_attempt()
        {
            await WaitForAFriendAsync(One, Noon, 1);
            int callsBefore = Cloud.Calls.Count;
            Cloud.BeforeNextRecordWrite(() => { });
            Cloud.BeforeNextRecordWrite(() => Cloud.ChangeRecord(Two, record => record.Opening(new OpenAttempt(Id(1), DuelSeat.Second))));

            string answer = await JoinFriendAsync(Two, Noon + Hour, Code(1).Text);

            Assert.Equal(PlayingText(Id(1), "second", Noon + Hour + Day, DuelKind.Friend), answer);
            Assert.Single(Cloud.Calls.Skip(callsBefore), "write duel " + Id(1).Hex);
            Assert.Equal((DuelStage.SecondPlaying, Two), (Cloud.StateOf(Id(1)).Progress.Stage, SecondOf(Id(1)).Player));
            Assert.Equal(new OpenAttempt(Id(1), DuelSeat.Second), OpenOf(Two));
        }

        [Fact]
        public async Task When_another_call_of_the_player_opens_an_attempt_first_a_friend_duel_this_call_opened_is_withdrawn_and_its_code_unknown()
        {
            Cloud.BeforeNextRecordWrite(() => { });
            Cloud.BeforeNextRecordWrite(() => OpenElsewhere(One, Id(99), Noon));

            string answer = await CreateFriendAsync(One, Noon);

            Assert.Equal(PlayingText(Id(99), "first", Noon + Day), answer);
            Assert.Equal(DuelStage.Withdrawn, Cloud.StateOf(Id(1)).Progress.Stage);
            await AssertRefusedAsync(Two, Noon + Hour, Code(1).Text, DuelJoinRefusal.UnknownCode);
        }

        [Fact]
        public async Task A_duel_whose_first_player_deleted_their_data_after_the_code_was_read_is_as_unknown_as_its_code()
        {
            await WaitForAFriendAsync(One, Noon, 1);
            _ = await JoinFriendAsync(Two, Noon + Hour, Code(1).Text);
            _ = await SubmitAsync(Two, Noon + 2 * Hour, DuelRecordJson(FailedAlongALosingOrder(), Id(1)));
            await DeleteDataAsync(One, Noon + 3 * Hour);
            bool hasCode = Cloud.HasCode(Code(1));

            Cloud.WriteCode(Code(1), Id(1));

            Assert.False(hasCode);
            await AssertRefusedAsync(Three, Noon + 4 * Hour, Code(1).Text, DuelJoinRefusal.UnknownCode);
            await AssertRefusedAsync(Two, Noon + 4 * Hour, Code(1).Text, DuelJoinRefusal.UnknownCode);
        }

        private async Task AssertRefusedAsync(string player, DateTimeOffset now, string code, DuelJoinRefusal reason) =>
            Assert.Equal("{\"state\":\"refused\",\"refusal\":\"" + DuelAnswerJson.NameOf(reason) + "\"}", await JoinFriendAsync(player, now, code));
    }
}
