using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using CoveredLot.Core.Online;
using CoveredLot.Core.Tests.Support;
using CoveredLotCloud;
using PuzzleCore;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The duels' hourly cleanup (docs/duel-server.md section 4). A run stores each deadline passed that no player's call came
    /// to store: a first attempt not sent waits as a concession, a second one ends its duel as one, and a result nobody took in
    /// 7 days goes void; and both players' records follow a duel that is over, with one write for each player, once, whatever
    /// run or call comes after. It deletes a duel 30 days after its end, with its friend's code, once its players' records
    /// follow it, or, for a player who deleted their online data, once their opponent's forgets them. It goes on page by page,
    /// the longest due first, until nothing is due or its 8 seconds are spent; a duel another call changed first, and whatever
    /// is left, is the next run's. It puts right a due key set by hand.
    /// </summary>
    public sealed class DuelCleanupTests : DuelServerTests
    {
        private static readonly TimeSpan Second = TimeSpan.FromSeconds(1);

        [Fact]
        public async Task A_run_ends_a_duel_whose_second_attempt_was_not_sent_in_both_records_without_a_call_of_either_player()
        {
            _ = await WaitWithAWinAsync(One, Noon, Id(1));
            _ = await StartAsync(Two, Noon + Hour);
            DateTimeOffset due = Noon + Hour + Day;
            int before = Cloud.Calls.Count;

            await CleanAsync(due);

            Assert.Equal(
                new[]
                {
                    "search due " + Seconds(due), "write duel " + Id(1).Hex, "read record " + One, "write record " + One, "read record " + Two,
                    "write record " + Two,
                },
                Cloud.Calls.Skip(before));
            Assert.Equal(DuelStage.Ended, Cloud.StateOf(Id(1)).Progress.Stage);
            Assert.Equal((due + DuelDeadlines.KeptAfterEnd).ToUnixTimeSeconds(), Cloud.DueKeyOf(Id(1)));
            DuelRating won = After(DuelOutcome.Won, due);
            DuelRating lost = After(DuelOutcome.Lost, due);
            string wonResult = ResultText(
                Id(1), "won", WonPlay, UnsentPlay, NameOf(Two), (1500, DuelRatings.Shown(won.Value)), due, isNew: true);
            string lostResult = ResultText(
                Id(1), "lost", UnsentPlay, WonPlay, NameOf(One), (1500, DuelRatings.Shown(lost.Value)), due, isNew: true);
            Assert.Equal(DuelsText(won, due, due + Hour, null, null, wonResult), await GetAsync(One, due + Hour));
            Assert.Equal(DuelsText(lost, due, due + Hour, null, null, lostResult), await GetAsync(Two, due + Hour));
        }

        [Fact]
        public async Task A_run_has_a_first_attempt_not_sent_wait_as_a_concession_which_a_second_player_then_takes()
        {
            _ = await StartAsync(One, Noon);

            await CleanAsync(Noon + Day);

            Assert.Equal((Noon + Day).ToUnixTimeSeconds(), Cloud.WaitingKeyOf(Id(1)));
            Assert.Equal((Noon + Day + Week).ToUnixTimeSeconds(), Cloud.DueKeyOf(Id(1)));
            Assert.Equal(PlayingText(Id(1), "second", Noon + Day + Hour + Day), await StartAsync(Two, Noon + Day + Hour));
            Assert.Equal(UnratedText(null, WaitingText(Id(1), UnsentPlay, Noon + Day), null), await GetAsync(One, Noon + Day + 2 * Hour));
        }

        [Fact]
        public async Task A_run_leaves_a_result_no_one_took_void_at_the_very_end_of_its_7_days_and_not_a_second_before()
        {
            _ = await WaitWithAWinAsync(One, Noon, Id(1));

            await CleanAsync(Noon + Week - Second);
            DuelStage before = Cloud.StateOf(Id(1)).Progress.Stage;
            await CleanAsync(Noon + Week);

            Assert.Equal((DuelStage.Waiting, DuelStage.Unanswered), (before, Cloud.StateOf(Id(1)).Progress.Stage));
            Assert.Equal(UnratedText(null, null, VoidText(Id(1), WonPlay, Noon + Week, isNew: true)), await GetAsync(One, Noon + Week + Hour));
        }

        [Fact]
        public async Task A_run_with_nothing_due_makes_one_search_and_nothing_else()
        {
            _ = await WaitWithAWinAsync(One, Noon, Id(1));
            int before = Cloud.Calls.Count;

            await CleanAsync(Noon + Hour);

            Assert.Equal(new[] { "search due " + Seconds(Noon + Hour) }, Cloud.Calls.Skip(before));
        }

        [Fact]
        public async Task A_run_started_twice_whose_second_search_still_finds_the_duel_due_changes_the_records_once()
        {
            _ = await WaitWithAWinAsync(One, Noon, Id(1));
            _ = await StartAsync(Two, Noon + Hour);
            DateTimeOffset due = Noon + Hour + Day;
            Cloud.LeaveDueIndexBehind();
            await CleanAsync(due);
            string[] records = { RecordText(One), RecordText(Two) };
            int before = Cloud.Calls.Count;

            await CleanAsync(due);

            Assert.Equal(new[] { "search due " + Seconds(due), "write duel " + Id(1).Hex }, Cloud.Calls.Skip(before));
            Assert.Equal(records, new[] { RecordText(One), RecordText(Two) });
            Assert.Single(Cloud.RecordOf(One).Results);
        }

        [Fact]
        public async Task A_due_key_set_by_hand_on_a_duel_written_without_one_is_put_right_and_nothing_else_changes()
        {
            await PlayToAnEndAsync(One, Two, Noon);
            _ = await WaitWithAWinAsync(One, Noon + 3 * Hour, Id(2));
            DuelId[] duels = { Id(1), Id(2) };
            string[] records = { RecordText(One), RecordText(Two) };
            string[] states = duels.Select(StateText).ToArray();
            foreach (DuelId duel in duels)
            {
                Cloud.SetDueKey(duel, Noon - Day);
            }

            await CleanAsync(Noon + 4 * Hour);

            Assert.Equal(
                new[] { Noon + 2 * Hour + DuelDeadlines.KeptAfterEnd, Noon + 3 * Hour + Week }.Select(due => due.ToUnixTimeSeconds()),
                duels.Select(Cloud.DueKeyOf));
            Assert.Equal(states, duels.Select(StateText));
            Assert.Equal(records, new[] { RecordText(One), RecordText(Two) });
        }

        [Fact]
        public async Task A_result_a_player_takes_between_the_run_s_search_and_its_write_is_theirs_to_play()
        {
            _ = await WaitWithAWinAsync(One, Noon, Id(1));
            var taker = new DuelSide(Two, new LeagueName(9, 9), DuelRatings.Start);
            Cloud.BeforeNextDuelWrite(() => Cloud.ChangeDuel(Id(1), state => Some(state.TakenBy(taker, Noon + Week - Second))));

            await CleanAsync(Noon + Week);

            Assert.Equal(DuelStage.SecondPlaying, Cloud.StateOf(Id(1)).Progress.Stage);
            Assert.Equal((1, 0), (Cloud.RecordOf(One).Waiting.Count, Cloud.RecordOf(One).Results.Count));
        }

        [Fact]
        public async Task Two_duels_of_one_player_in_one_batch_change_their_rating_in_the_order_they_ended_with_one_write()
        {
            _ = await WaitWithAWinAsync(One, Noon, Id(1));
            _ = await WaitWithAWinAsync(One, Noon + Minute, Id(2));
            _ = await StartAsync(Two, Noon + Hour);
            _ = await StartAsync(Three, Noon + 2 * Hour);
            Cloud.SetDueKey(Id(2), Noon);
            int before = Cloud.Calls.Count;

            await CleanAsync(Noon + 2 * Day);

            Assert.Single(Cloud.Calls.Skip(before), call => call == "write record " + One);
            DuelRecord record = Cloud.RecordOf(One);
            Assert.Equal(new[] { Id(2), Id(1) }, record.Results.Select(result => result.Duel));
            Assert.Equal(1500, ChangeOf(record.Results[1]).Before);
            Assert.Equal(ChangeOf(record.Results[1]).After, ChangeOf(record.Results[0]).Before);
            Assert.Equal(record.ShownRating, ChangeOf(record.Results[0]).After);
            Assert.Equal(Noon + 2 * Hour + Day, ChangedOf(record));
        }

        [Fact]
        public async Task A_duel_is_deleted_30_days_after_its_end_and_not_a_second_before_and_the_records_keep_its_result()
        {
            await PlayToAnEndAsync(One, Two, Noon);
            DateTimeOffset until = Noon + 2 * Hour + DuelDeadlines.KeptAfterEnd;
            string[] records = { RecordText(One), RecordText(Two) };
            await CleanAsync(until - Second);
            IReadOnlyList<DuelId> left = Cloud.Duels;
            int before = Cloud.Calls.Count;

            await CleanAsync(until);

            Assert.Equal(new[] { Id(1) }, left);
            Assert.Equal(
                new[] { "search due " + Seconds(until), "read record " + One, "read record " + Two, "delete duel " + Id(1).Hex }, Cloud.Calls.Skip(before));
            Assert.Empty(Cloud.Duels);
            Assert.Equal(records, new[] { RecordText(One), RecordText(Two) });
            Assert.Equal(Unknown, await ReplaysAsync(One, until, Id(1).Hex));
        }

        [Fact]
        public async Task A_friend_s_code_says_it_ran_out_until_its_duel_is_deleted_right_after_it()
        {
            _ = await WaitForAFriendAsync(One, Noon, 1);
            await CleanAsync(Noon + Week);
            DateTimeOffset until = Noon + Week + DuelDeadlines.KeptAfterEnd;
            string ranOut = await JoinFriendAsync(Two, until - Second, Code(1).Text);
            int before = Cloud.Calls.Count;

            await CleanAsync(until);

            Assert.Equal("{\"state\":\"refused\",\"refusal\":\"" + DuelAnswerJson.NameOf(DuelJoinRefusal.Expired) + "\"}", ranOut);
            Assert.Equal(new[] { "delete code " + Code(1).Text, "delete duel " + Id(1).Hex }, Cloud.Calls.Skip(before).Where(IsDeletion));
            Assert.False(Cloud.HasCode(Code(1)));
            Assert.Empty(Cloud.Duels);
        }

        [Fact]
        public async Task A_duel_no_run_came_to_for_over_a_month_reaches_its_player_s_record_before_it_is_deleted()
        {
            _ = await StartAsync(One, Noon);
            DateTimeOffset voidAt = Noon + Day + Week;

            await CleanAsync(voidAt + DuelDeadlines.KeptAfterEnd);

            Assert.Empty(Cloud.Duels);
            Assert.Equal(
                UnratedText(null, null, VoidText(Id(1), UnsentPlay, voidAt, isNew: true)), await GetAsync(One, voidAt + DuelDeadlines.KeptAfterEnd + Hour));
        }

        [Fact]
        public async Task An_end_a_failed_call_stored_without_the_records_reaches_both_before_the_duel_is_deleted()
        {
            _ = await WaitWithAWinAsync(One, Noon, Id(1));
            _ = await StartAsync(Two, Noon + Hour);
            DateTimeOffset end = Noon + Hour + Day;
            Cloud.ChangeDuel(Id(1), state => state.ReadAt(end));

            await CleanAsync(end + DuelDeadlines.KeptAfterEnd);

            Assert.Empty(Cloud.Duels);
            Assert.Equal((After(DuelOutcome.Won, end), After(DuelOutcome.Lost, end)), (Cloud.RecordOf(One).Rating, Cloud.RecordOf(Two).Rating));
            Assert.Equal((0, false), (Cloud.RecordOf(One).Waiting.Count, Cloud.RecordOf(Two).Open.HasValue));
        }

        [Fact]
        public async Task An_old_duel_stays_for_the_next_run_while_other_calls_keep_changing_a_record_that_does_not_follow_it_yet()
        {
            _ = await WaitWithAWinAsync(One, Noon, Id(1));
            DateTimeOffset old = Noon + Week + DuelDeadlines.KeptAfterEnd;
            BeatEveryWriteOf(One);

            await CleanAsync(old);
            (int Duels, int Results) first = (Cloud.Duels.Count, Cloud.RecordOf(One).Results.Count);
            await CleanAsync(old + Hour);

            Assert.Equal((1, 0), first);
            Assert.Empty(Cloud.Duels);
            Assert.Equal(DuelStage.Unanswered, Assert.Single(Cloud.RecordOf(One).Results).Stage);
        }

        [Fact]
        public async Task An_old_duel_that_still_names_a_player_who_deleted_their_data_goes_once_their_opponent_s_record_forgets_them()
        {
            await PlayToAnEndAsync(One, Two, Noon);
            await DeleteDataPastTheListedResultsAsync(One);
            DateTimeOffset old = Noon + 2 * Hour + DuelDeadlines.KeptAfterEnd;
            BeatEveryWriteOf(Two);

            await CleanAsync(old);
            (int Duels, bool IsNamed) first = (Cloud.Duels.Count, RecordText(Two).Contains(One, StringComparison.Ordinal));
            await CleanAsync(old + Hour);

            Assert.Equal((1, true), first);
            Assert.Empty(Cloud.Duels);
            Assert.DoesNotContain(One, RecordText(Two), StringComparison.Ordinal);
            Assert.Equal(DuelStage.Ended, Assert.Single(Cloud.RecordOf(Two).Results).Stage);
            Assert.False(Cloud.HasRecord(One));
        }

        [Fact]
        public async Task An_old_duel_whose_players_both_deleted_their_data_goes_and_gives_neither_a_record()
        {
            await PlayToAnEndAsync(One, Two, Noon);
            await DeleteDataPastTheListedResultsAsync(One);
            await DeleteDataPastTheListedResultsAsync(Two);

            await CleanAsync(Noon + 2 * Hour + DuelDeadlines.KeptAfterEnd);

            Assert.Empty(Cloud.Duels);
            Assert.Equal((false, false), (Cloud.HasRecord(One), Cloud.HasRecord(Two)));
        }

        [Fact]
        public async Task A_run_starts_no_batch_once_its_budget_is_spent_and_the_next_run_goes_on_with_what_is_left()
        {
            IReadOnlyList<DuelId> duels = WaitElsewhere(25);
            var clock = new MovingTimeProvider(Noon + Week + Hour);
            Cloud.OnEachCall(() => clock.Advance(TimeSpan.FromSeconds(0.2)));

            await new DuelCleanup(Cloud, clock).RunAsync();
            DuelStage[] first = duels.Select(duel => Cloud.StateOf(duel).Progress.Stage).ToArray();
            await new DuelCleanup(Cloud, clock).RunAsync();

            Assert.Equal(Enumerable.Repeat(DuelStage.Unanswered, 20).Concat(Enumerable.Repeat(DuelStage.Waiting, 5)), first);
            AssertEachWentVoidOnce(duels);
        }

        [Fact]
        public async Task A_run_goes_on_past_the_100_duels_that_one_search_finds()
        {
            IReadOnlyList<DuelId> duels = WaitElsewhere(DuelItems.MostFound + 30);
            int before = Cloud.Calls.Count;

            await CleanAsync(Noon + Week + Day);

            Assert.Equal(2, Cloud.Calls.Skip(before).Count(call => call.StartsWith("search due", StringComparison.Ordinal)));
            AssertEachWentVoidOnce(duels);
        }

        [Fact]
        public async Task A_search_that_still_finds_the_100_duels_just_cleaned_ends_the_run()
        {
            IReadOnlyList<DuelId> duels = WaitElsewhere(DuelItems.MostFound);
            Cloud.LeaveDueIndexBehind();
            int before = Cloud.Calls.Count;

            await CleanAsync(Noon + Week + Day);

            string[] calls = Cloud.Calls.Skip(before).ToArray();
            Assert.Equal(2, calls.Count(call => call.StartsWith("search due", StringComparison.Ordinal)));
            Assert.Equal(duels.Count, calls.Count(call => call.StartsWith("write duel", StringComparison.Ordinal)));
            AssertEachWentVoidOnce(duels);
        }

        /// <summary>
        /// So many duels, each with a result of its own player waiting since a minute after the one before, the first since
        /// noon, as calls elsewhere left them; their ids in that order, which is not the order of the ids themselves.
        /// </summary>
        private IReadOnlyList<DuelId> WaitElsewhere(int count)
        {
            var duels = new List<DuelId>();
            for (int index = 0; index < count; index++)
            {
                string player = PlayerNumber(index);
                DuelId duel = Id(1000 - index);
                DateTimeOffset since = Noon + index * Minute;
                DuelState waiting = DuelState.OpenedRated(new DuelSide(player, new LeagueName(1, index), DuelRatings.Start), since - Day).ReadAt(since);
                Cloud.WriteDuel(duel, waiting, BoardOne);
                Cloud.ChangeRecord(
                    player, record => record.Opening(new OpenAttempt(duel, DuelSeat.First)).Settling(duel, waiting, DuelSeat.First, seen: false));
                duels.Add(duel);
            }

            return duels;
        }

        private void AssertEachWentVoidOnce(IReadOnlyList<DuelId> duels)
        {
            Assert.All(duels, duel => Assert.Equal(DuelStage.Unanswered, Cloud.StateOf(duel).Progress.Stage));
            Assert.All(Enumerable.Range(0, duels.Count), index =>
            {
                DuelRecord record = Cloud.RecordOf(PlayerNumber(index));
                Assert.Equal(duels[index], Assert.Single(record.Results).Duel);
                Assert.Empty(record.Waiting);
            });
        }

        /// <summary>
        /// The player deleting their online data when their record no longer lists their duels, as after 100 newer results: the
        /// duels' items still name them.
        /// </summary>
        private async Task DeleteDataPastTheListedResultsAsync(string player)
        {
            Cloud.ChangeRecord(player, _ => DuelRecord.New);
            await DeleteDataAsync(player, Noon + Day);
        }

        private string StateText(DuelId duel) => Cloud.StateOf(duel).ToJson().ToString();

        private static string PlayerNumber(int index) => "player-" + index.ToString("D3", CultureInfo.InvariantCulture);

        private static bool IsDeletion(string call) => call.StartsWith("delete", StringComparison.Ordinal);
    }
}
