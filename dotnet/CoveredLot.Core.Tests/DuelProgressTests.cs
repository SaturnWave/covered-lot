using System;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Online;
using CoveredLot.Core.Session;
using CoveredLotCloud;
using PuzzleCore;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// A duel's progress (docs/duel-server.md, Q193): it opens with its first player's attempt due in 24 hours; a result sent
    /// in time moves it on, and one sent at or after its deadline is refused; an attempt not sent in time counts as a
    /// concession from its deadline on; a first result waits 7 days for a second player, and the duel is void after them;
    /// a duel nobody reads has passed every deadline due by the moment it is read; each seat sends only its own open attempt,
    /// once, and only a waiting result can be taken; a deletion leaves an open duel void, with the first player's play when it
    /// was in, and a closed one as it was; and a closed duel is kept for 30 days.
    /// </summary>
    public sealed class DuelProgressTests
    {
        private static readonly DateTimeOffset Opened = new(2026, 12, 19, 9, 0, 0, TimeSpan.Zero);

        [Theory]
        [InlineData(DuelKind.Rated)]
        [InlineData(DuelKind.Friend)]
        public void A_duel_opens_with_its_first_player_s_attempt_due_in_24_hours(DuelKind kind)
        {
            DuelProgress duel = DuelProgress.Open(kind, Opened);

            Assert.IsType<DuelProgress.FirstPlaying>(duel);
            Assert.Equal(DuelStage.FirstPlaying, duel.Stage);
            Assert.Equal(kind, duel.Kind);
            Assert.Equal(Opened, duel.Opened);
            Assert.Equal(Option.Some(Opened.AddHours(24)), duel.Due);
            Assert.Equal(Option.None<DateTimeOffset>(), duel.ClosedAt);
            Assert.Equal(Option.None<DateTimeOffset>(), duel.KeptUntil);
        }

        [Fact]
        public void A_first_result_sent_in_time_waits_7_days_from_its_send_for_a_second_player()
        {
            DateTimeOffset sent = Opened.AddHours(3);

            DuelProgress duel = Sent(DuelProgress.Open(DuelKind.Rated, Opened), DuelSeat.First, Won(4), sent);

            DuelProgress.Waiting waiting = Assert.IsType<DuelProgress.Waiting>(duel);
            Assert.Equal(DuelStage.Waiting, duel.Stage);
            Assert.Equal(sent, waiting.Since);
            Assert.Equal(Option.Some(new Peak(new CapacityCount(4))), waiting.First.WinningPeak);
            Assert.Equal(Option.Some(sent.AddDays(7)), duel.Due);
            Assert.Equal(Opened, duel.Opened);
        }

        [Fact]
        public void An_attempt_sent_at_its_deadline_or_after_it_is_refused()
        {
            DuelProgress duel = DuelProgress.Open(DuelKind.Rated, Opened);
            DateTimeOffset due = Opened.AddHours(24);

            Assert.True(duel.Send(DuelSeat.First, Won(4), due.AddTicks(-1)).HasValue);
            Assert.False(duel.Send(DuelSeat.First, Won(4), due).HasValue);
            Assert.False(duel.Send(DuelSeat.First, Won(4), due.AddHours(1)).HasValue);
        }

        [Fact]
        public void A_first_attempt_not_sent_in_time_counts_as_a_concession_from_its_deadline()
        {
            DuelProgress read = DuelProgress.Open(DuelKind.Rated, Opened).ReadAt(Opened.AddHours(30));

            DuelProgress.Waiting waiting = Assert.IsType<DuelProgress.Waiting>(read);
            Assert.IsType<DuelPlay.Unsent>(waiting.First);
            Assert.Equal(Opened.AddHours(24), waiting.Since);
            Assert.Equal(Option.Some(Opened.AddHours(24).AddDays(7)), read.Due);
        }

        [Fact]
        public void A_second_player_takes_a_waiting_result_and_the_duel_ends_with_the_two_results_compared()
        {
            DuelProgress waiting = Sent(DuelProgress.Open(DuelKind.Rated, Opened), DuelSeat.First, Won(5), Opened.AddHours(1));
            DateTimeOffset taken = Opened.AddDays(2);
            DateTimeOffset sent = taken.AddHours(2);

            DuelProgress second = Taken(waiting, taken);
            DuelProgress duel = Sent(second, DuelSeat.Second, Won(4), sent);

            Assert.Equal(DuelStage.SecondPlaying, second.Stage);
            Assert.Equal(taken, Assert.IsType<DuelProgress.SecondPlaying>(second).SecondOpened);
            Assert.Equal(Option.Some(taken.AddHours(24)), second.Due);
            DuelProgress.Ended ended = Assert.IsType<DuelProgress.Ended>(duel);
            Assert.Equal(DuelStage.Ended, duel.Stage);
            Assert.Equal(sent, ended.At);
            Assert.Equal(DuelOutcome.Lost, ended.OutcomeFor(DuelSeat.First));
            Assert.Equal(DuelOutcome.Won, ended.OutcomeFor(DuelSeat.Second));
            Assert.Equal(Option.None<DateTimeOffset>(), duel.Due);
            Assert.Equal(Option.Some(sent), duel.ClosedAt);
            Assert.Equal(Option.Some(sent.AddDays(30)), duel.KeptUntil);
        }

        [Fact]
        public void A_second_attempt_not_sent_in_time_ends_the_duel_as_a_concession_from_its_deadline()
        {
            DateTimeOffset taken = Opened.AddDays(1);
            DuelProgress second = Taken(Sent(DuelProgress.Open(DuelKind.Friend, Opened), DuelSeat.First, Won(6), Opened.AddHours(1)), taken);

            DuelProgress read = second.ReadAt(taken.AddDays(3));

            DuelProgress.Ended ended = Assert.IsType<DuelProgress.Ended>(read);
            Assert.IsType<DuelPlay.Unsent>(ended.Second);
            Assert.Equal(taken.AddHours(24), ended.At);
            Assert.Equal(DuelOutcome.Won, ended.OutcomeFor(DuelSeat.First));
            Assert.Equal(DuelKind.Friend, read.Kind);
            Assert.False(second.Send(DuelSeat.Second, Won(1), taken.AddHours(24)).HasValue);
        }

        [Fact]
        public void A_first_result_nobody_takes_within_7_days_leaves_the_duel_unanswered()
        {
            DateTimeOffset sent = Opened.AddHours(1);
            DuelProgress waiting = Sent(DuelProgress.Open(DuelKind.Rated, Opened), DuelSeat.First, Won(4), sent);
            DateTimeOffset due = sent.AddDays(7);

            DuelProgress read = waiting.ReadAt(due);

            DuelProgress.Unanswered unanswered = Assert.IsType<DuelProgress.Unanswered>(read);
            Assert.Equal(DuelStage.Unanswered, read.Stage);
            Assert.Equal(due, unanswered.At);
            Assert.Equal(Option.Some(due.AddDays(30)), read.KeptUntil);
            Assert.True(waiting.Take(due.AddTicks(-1)).HasValue);
            Assert.False(waiting.Take(due).HasValue);
        }

        [Fact]
        public void A_duel_nobody_reads_has_passed_every_deadline_due_by_the_moment_it_is_read()
        {
            DuelProgress read = DuelProgress.Open(DuelKind.Rated, Opened).ReadAt(Opened.AddDays(8));

            DuelProgress.Unanswered unanswered = Assert.IsType<DuelProgress.Unanswered>(read);
            Assert.IsType<DuelPlay.Unsent>(unanswered.First);
            Assert.Equal(Opened.AddHours(24).AddDays(7), unanswered.At);
            Assert.Equal(Option.Some(unanswered.At), read.ClosedAt);
        }

        [Fact]
        public void Reading_before_a_deadline_changes_nothing()
        {
            DuelProgress duel = DuelProgress.Open(DuelKind.Rated, Opened);

            Assert.Same(duel, duel.ReadAt(Opened.AddHours(23)));
            Assert.Same(duel, duel.ReadAt(Opened.AddHours(-5)));
        }

        [Fact]
        public void Each_seat_sends_only_its_own_open_attempt_once_and_only_a_waiting_result_can_be_taken()
        {
            DuelProgress first = DuelProgress.Open(DuelKind.Rated, Opened);
            Assert.False(first.Send(DuelSeat.Second, Won(4), Opened.AddHours(1)).HasValue);
            Assert.False(first.Take(Opened.AddHours(1)).HasValue);

            DuelProgress waiting = Sent(first, DuelSeat.First, Won(4), Opened.AddHours(1));
            Assert.False(waiting.Send(DuelSeat.First, Won(3), Opened.AddHours(2)).HasValue);
            Assert.False(waiting.Send(DuelSeat.Second, Won(3), Opened.AddHours(2)).HasValue);

            DuelProgress second = Taken(waiting, Opened.AddHours(3));
            Assert.False(second.Send(DuelSeat.First, Won(3), Opened.AddHours(4)).HasValue);
            Assert.False(second.Take(Opened.AddHours(4)).HasValue);

            DuelProgress ended = Sent(second, DuelSeat.Second, Won(3), Opened.AddHours(4));
            Assert.False(ended.Send(DuelSeat.Second, Won(2), Opened.AddHours(5)).HasValue);
            Assert.False(ended.Take(Opened.AddHours(5)).HasValue);
        }

        [Fact]
        public void A_deletion_leaves_an_open_duel_void_from_its_moment_with_the_first_player_s_play_when_it_was_in()
        {
            DuelProgress first = DuelProgress.Open(DuelKind.Rated, Opened);
            DuelProgress waiting = Sent(first, DuelSeat.First, Won(4), Opened.AddHours(1));
            DuelProgress second = Taken(waiting, Opened.AddHours(2));
            DateTimeOffset deleted = Opened.AddHours(3);
            Option<DuelPlay> sent = Option.Some(Assert.IsType<DuelProgress.Waiting>(waiting).First);

            foreach ((DuelProgress open, Option<DuelPlay> play) in new[] { (first, Option.None<DuelPlay>()), (waiting, sent), (second, sent) })
            {
                DuelProgress duel = open.Withdraw(deleted);

                DuelProgress.Withdrawn withdrawn = Assert.IsType<DuelProgress.Withdrawn>(duel);
                Assert.Equal(DuelStage.Withdrawn, duel.Stage);
                Assert.Equal(deleted, withdrawn.At);
                Assert.Equal(play, withdrawn.First);
                Assert.Equal(Opened, duel.Opened);
                Assert.Equal(Option.None<DateTimeOffset>(), duel.Due);
                Assert.Equal(Option.Some(deleted.AddDays(30)), duel.KeptUntil);
                Assert.False(duel.Send(DuelSeat.Second, Won(3), deleted).HasValue);
                Assert.False(duel.Take(deleted).HasValue);
            }
        }

        [Fact]
        public void A_deletion_leaves_an_ended_or_void_duel_as_it_was()
        {
            DuelProgress waiting = Sent(DuelProgress.Open(DuelKind.Rated, Opened), DuelSeat.First, Won(4), Opened.AddHours(1));
            DuelProgress ended = Sent(Taken(waiting, Opened.AddHours(2)), DuelSeat.Second, Won(5), Opened.AddHours(3));
            DuelProgress withdrawn = waiting.Withdraw(Opened.AddHours(2));
            DateTimeOffset later = Opened.AddDays(10);

            Assert.Same(ended, ended.Withdraw(later));
            Assert.Same(withdrawn, withdrawn.Withdraw(later));
            Assert.IsType<DuelProgress.Unanswered>(waiting.Withdraw(later));
        }

        [Fact]
        public void The_deadlines_are_the_ones_the_user_decided()
        {
            Assert.Equal(TimeSpan.FromHours(24), DuelDeadlines.AttemptTime);
            Assert.Equal(TimeSpan.FromDays(7), DuelDeadlines.WaitTime);
            Assert.Equal(TimeSpan.FromDays(30), DuelDeadlines.KeptAfterEnd);
            Assert.Equal(TimeSpan.FromHours(24), DuelDeadlines.SamePairGap);
            Assert.Equal(TimeSpan.FromDays(7), DuelDeadlines.BoardActivity);
        }

        private static DuelProgress Sent(DuelProgress duel, DuelSeat seat, DailyResult result, DateTimeOffset now)
        {
            Assert.True(duel.Send(seat, result, now).TryGet(out DuelProgress? after));
            return after;
        }

        private static DuelProgress Taken(DuelProgress duel, DateTimeOffset now)
        {
            Assert.True(duel.Take(now).TryGet(out DuelProgress? after));
            return after;
        }

        private static DailyResult Won(int peak) =>
            new(DailyEnd.Won, new Peak(new CapacityCount(peak)), new PeakPar(new CapacityCount(4)));
    }
}
