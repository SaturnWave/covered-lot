using System;
using System.Linq;
using System.Threading.Tasks;
using CoveredLot.Core.Online;
using CoveredLot.Core.Tests.Support;
using CoveredLotCloud;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using PuzzleCore;
using Xunit;
using ModuleDuels = CoveredLotCloud.Duels;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// DeleteMyData's part for the duels (Q115, docs/duel-server.md section 9). The player leaves every duel their record
    /// lists: one nobody else is in is deleted whole; an open one is withdrawn for its other player, who keeps their own play
    /// and replay and whose rating does not change; and one that ended, or whose deadline had passed by then, keeps its
    /// outcome, both plays and the rating change. No duel, opponent's result or list of blocked players names the player after
    /// it, a friend's code leads nowhere, and the player's own record goes last, so that a call that failed on the way is
    /// finished by the next one, or by the opponent's own next call.
    /// </summary>
    public sealed class DuelDeletionTests : DuelServerTests
    {
        [Fact]
        public async Task A_player_who_never_duelled_has_their_item_deleted_and_nothing_else_is_read_or_written()
        {
            await DeleteDataAsync(One, Noon);

            Assert.Equal(new[] { "read record " + One, "delete record " + One }, Cloud.Calls);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task An_open_attempt_and_a_waiting_result_no_one_took_go_with_their_whole_duel(bool isSent)
        {
            _ = isSent ? await WaitWithAWinAsync(One, Noon, Id(1)) : await StartAsync(One, Noon);
            int before = Cloud.Calls.Count;

            await DeleteDataAsync(One, Noon + Hour);

            Assert.Equal(
                new[]
                {
                    "read record " + One, "read duel " + Id(1).Hex, "write duel " + Id(1).Hex, "delete duel " + Id(1).Hex, "delete record " + One,
                },
                Cloud.Calls.Skip(before));
            Assert.Empty(Cloud.Duels);
            Assert.False(Cloud.HasRecord(One));
        }

        [Fact]
        public async Task A_duel_whose_first_player_deletes_their_data_is_withdrawn_for_the_second_and_takes_no_result_any_more()
        {
            _ = await WaitWithAWinAsync(One, Noon, Id(1));
            _ = await StartAsync(Two, Noon + Hour);
            DateTimeOffset deleted = Noon + 2 * Hour;

            await DeleteDataAsync(One, deleted);

            AssertNamedNowhere(One);
            Assert.False(Cloud.RecordOf(Two).Open.HasValue);
            Assert.False(Cloud.SentRecordOf(Id(1), DuelSeat.First).HasValue);
            await AssertRefusedAsync(Two, deleted + Hour, DuelRecordJson(WonAlongTheParPath(), Id(1)), DuelRefusal.UnknownDuel);
            Assert.Equal(UnratedText(null, null, WithdrawnText(Id(1), UnsentPlay, deleted, isNew: true)), await GetAsync(Two, deleted + Hour));
        }

        [Fact]
        public async Task A_duel_whose_second_player_deletes_their_data_comes_back_to_the_first_withdrawn_with_their_play_and_replay()
        {
            string record = await WaitWithAWinAsync(One, Noon, Id(1));
            _ = await StartAsync(Two, Noon + Hour);
            DateTimeOffset deleted = Noon + 2 * Hour;

            await DeleteDataAsync(Two, deleted);

            AssertNamedNowhere(Two);
            Assert.Equal(UnratedText(null, null, WithdrawnText(Id(1), WonPlay, deleted, isNew: true)), await GetAsync(One, deleted + Hour));
            Assert.Equal(
                "{\"state\":\"replays\",\"mine\":" + JsonConvert.ToString(record) + "}", await ReplaysAsync(One, deleted + Hour, Id(1).Hex));
        }

        [Fact]
        public async Task A_duel_that_ended_stays_as_it_was_in_the_opponent_s_record_but_for_who_the_player_was()
        {
            await PlayToAnEndAsync(One, Two, Noon);
            JObject expected = Cloud.RecordOf(Two).ToJson();
            ((JObject)expected["results"]![0]!).Remove("opponent");
            string mine = Sent(Id(1), DuelSeat.Second);

            await DeleteDataAsync(One, Noon + Day);

            AssertNamedNowhere(One);
            Assert.Equal(expected.ToString(), Cloud.RecordOf(Two).ToJson().ToString());
            Assert.Equal((DuelStage.Ended, true), (Cloud.StateOf(Id(1)).Progress.Stage, Cloud.StateOf(Id(1)).PlayOf(DuelSeat.First).HasValue));
            Assert.Equal("{\"state\":\"replays\",\"mine\":" + JsonConvert.ToString(mine) + "}", await ReplaysAsync(Two, Noon + 2 * Day, Id(1).Hex));
            Assert.Equal(Unknown, await BlockAsync(Two, Noon + 2 * Day, Id(1).Hex));
            string shown = await GetAsync(Two, Noon + 2 * Day);
            Assert.Contains("\"outcome\":\"lost\"", shown, StringComparison.Ordinal);
            Assert.DoesNotContain("\"opponent\"", shown, StringComparison.Ordinal);
        }

        [Fact]
        public async Task A_deadline_passed_before_the_deletion_counts_first_and_the_attempt_not_sent_stays_a_loss()
        {
            _ = await WaitWithAWinAsync(One, Noon, Id(1));
            _ = await StartAsync(Two, Noon + Hour);
            DateTimeOffset due = Noon + Hour + Day;

            await DeleteDataAsync(One, due + Hour);

            AssertNamedNowhere(One);
            KeptDuel lost = Assert.Single(Cloud.RecordOf(Two).Results);
            Assert.Equal((DuelStage.Ended, due), (lost.Stage, lost.At));
            Assert.Equal(After(DuelOutcome.Lost, due), Cloud.RecordOf(Two).Rating);
        }

        [Fact]
        public async Task A_friend_s_code_leads_nowhere_once_either_player_deletes_their_data()
        {
            _ = await WaitForAFriendAsync(One, Noon, 1);
            _ = await WaitForAFriendAsync(Two, Noon, 2);
            _ = await JoinFriendAsync(One, Noon + Hour, Code(2).Text);

            await DeleteDataAsync(One, Noon + 2 * Hour);

            Assert.Equal((false, false), (Cloud.HasCode(Code(1)), Cloud.HasCode(Code(2))));
            Assert.Equal(new[] { Id(2) }, Cloud.Duels);
            Assert.Equal(DuelStage.Withdrawn, Assert.Single(Cloud.RecordOf(Two).Results).Stage);
            AssertNamedNowhere(One);
        }

        [Fact]
        public async Task A_duel_is_deleted_whole_once_its_second_player_to_leave_it_does()
        {
            await PlayToAnEndAsync(One, Two, Noon);

            await DeleteDataAsync(One, Noon + Day);
            int left = Cloud.Duels.Count;
            await DeleteDataAsync(Two, Noon + 2 * Day);

            Assert.Equal(1, left);
            Assert.Empty(Cloud.Duels);
            Assert.Equal((false, false), (Cloud.HasRecord(One), Cloud.HasRecord(Two)));
        }

        [Fact]
        public async Task Every_duel_the_record_lists_is_left_the_open_one_the_waiting_ones_and_the_results()
        {
            await PlayToAnEndAsync(One, Two, Noon);
            _ = await WaitWithAWinAsync(One, Noon + 3 * Hour, Id(2));
            _ = await WaitWithAWinAsync(One, Noon + 4 * Hour, Id(3));
            Assert.Equal(PlayingText(Id(2), "second", Noon + 5 * Hour + Day), await StartAsync(Three, Noon + 5 * Hour));
            Assert.Equal(PlayingText(Id(4), "first", Noon + 6 * Hour + Day), await StartAsync(One, Noon + 6 * Hour));

            await DeleteDataAsync(One, Noon + 7 * Hour);

            Assert.Equal(new[] { Id(1), Id(2) }, Cloud.Duels);
            Assert.Equal(DuelStage.Withdrawn, Assert.Single(Cloud.RecordOf(Three).Results).Stage);
            AssertNamedNowhere(One);
        }

        [Fact]
        public async Task An_opponent_who_blocked_the_player_no_longer_has_them_among_the_blocked()
        {
            await PlayToAnEndAsync(One, Two, Noon);
            Assert.Equal(Blocked, await BlockAsync(Two, Noon + 3 * Hour, Id(1).Hex));
            string[] before = Cloud.RecordOf(Two).Blocked.ToArray();

            await DeleteDataAsync(One, Noon + Day);

            Assert.Equal(new[] { One }, before);
            Assert.Empty(Cloud.RecordOf(Two).Blocked);
            AssertNamedNowhere(One);
        }

        [Fact]
        public async Task An_opponent_without_a_record_gets_none()
        {
            await PlayToAnEndAsync(One, Two, Noon);
            await Cloud.DeleteRecordAsync(Two);

            await DeleteDataAsync(One, Noon + Day);

            Assert.False(Cloud.HasRecord(Two));
            AssertNamedNowhere(One);
        }

        [Fact]
        public async Task A_result_taken_between_the_deletion_s_read_and_its_write_is_withdrawn_for_its_taker()
        {
            _ = await WaitWithAWinAsync(One, Noon, Id(1));
            Cloud.BeforeNextDuelWrite(() =>
            {
                Cloud.ChangeDuel(Id(1), state => Some(state.TakenBy(new DuelSide(Two, Badges.Of(9, 9), DuelRatings.Start), Noon + Hour)));
                Cloud.ChangeRecord(Two, record => record.Opening(new OpenAttempt(Id(1), DuelSeat.Second)));
            });

            await DeleteDataAsync(One, Noon + Hour);

            Assert.Equal(DuelStage.Withdrawn, Assert.Single(Cloud.RecordOf(Two).Results).Stage);
            Assert.False(Cloud.RecordOf(Two).Open.HasValue);
            AssertNamedNowhere(One);
        }

        [Fact]
        public async Task A_duel_other_calls_change_before_every_write_fails_the_deletion_and_leaves_it_to_the_next()
        {
            _ = await WaitWithAWinAsync(One, Noon, Id(1));
            for (int write = 1; write <= ModuleDuels.DuelWriteAttempts; write++)
            {
                Cloud.BeforeNextDuelWrite(() => Cloud.ChangeDuel(Id(1), state => state));
            }

            await Assert.ThrowsAsync<InvalidOperationException>(() => DeleteDataAsync(One, Noon + Hour));
            int listed = Cloud.RecordOf(One).Waiting.Count;
            await DeleteDataAsync(One, Noon + 2 * Hour);

            Assert.Equal(1, listed);
            Assert.Empty(Cloud.Duels);
            Assert.False(Cloud.HasRecord(One));
        }

        [Fact]
        public async Task An_opponent_s_record_other_calls_keep_changing_fails_the_deletion_which_the_next_one_finishes()
        {
            await PlayToAnEndAsync(One, Two, Noon);
            BeatEveryWriteOf(Two);

            await Assert.ThrowsAsync<InvalidOperationException>(() => DeleteDataAsync(One, Noon + Day));
            (bool HasRecord, bool IsNamed) first = (Cloud.HasRecord(One), RecordText(Two).Contains(One, StringComparison.Ordinal));
            await DeleteDataAsync(One, Noon + Day + Minute);

            Assert.Equal((true, true), first);
            AssertNamedNowhere(One);
        }

        [Fact]
        public async Task An_opponent_whose_open_attempt_a_failed_deletion_left_behind_finds_the_duel_withdrawn_at_their_next_call()
        {
            _ = await WaitWithAWinAsync(One, Noon, Id(1));
            _ = await StartAsync(Two, Noon + Hour);
            DateTimeOffset deleted = Noon + 2 * Hour;
            BeatEveryWriteOf(Two);
            await Assert.ThrowsAsync<InvalidOperationException>(() => DeleteDataAsync(One, deleted));
            await DeleteDataAsync(One, deleted + Minute);
            bool isOpen = Cloud.RecordOf(Two).Open.HasValue;

            string answer = await GetAsync(Two, deleted + Hour);

            Assert.True(isOpen);
            Assert.Equal(UnratedText(null, null, WithdrawnText(Id(1), UnsentPlay, deleted, isNew: true)), answer);
            AssertNamedNowhere(One);
        }

        /// <summary>The player has no record, and no duel and no other player's record holds their id.</summary>
        private void AssertNamedNowhere(string player)
        {
            Assert.False(Cloud.HasRecord(player));
            Assert.All(Cloud.Duels, duel => Assert.DoesNotContain(player, Cloud.StateOf(duel).ToJson().ToString(), StringComparison.Ordinal));
            Assert.All(new[] { One, Two, Three }, other => Assert.DoesNotContain(player, RecordText(other), StringComparison.Ordinal));
        }
    }
}
