using System.Collections.Generic;
using CoveredLot.Core.Accounts;
using CoveredLot.Core.Tests.Support;
using PuzzleCore;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The player's account online on the phone (Q114), and its deletion (Q115). The phone knows the account's code from the
    /// sign-in that made it on. A deletion waits for the calls on their way and lets none out until it is over; it takes the
    /// data first, has what the phone keeps of it begin anew, and takes the account last; one that had no answer on the way
    /// says so, and goes through when the player asks again.
    /// </summary>
    public sealed class AccountDeskTests
    {
        private const string BeginsAnew = "the phone's books begin anew";
        private const string IsGone = "it is gone";
        private const string NoAnswer = "no answer";

        private static readonly PlayerCode Code = PlayerCode.Of("player-of-the-test");

        private readonly MemoryAccountBooks _books = new();
        private readonly CallGate _gate = new();

        /// <summary>What the servers were asked and what the phone was told, in order.</summary>
        private readonly List<string> _told = new();

        private readonly ScriptedAccountServer _server;

        public AccountDeskTests() => _server = new ScriptedAccountServer(_told);

        [Fact]
        public void The_phone_knows_the_account_from_its_first_sign_in_on()
        {
            AccountDesk desk = Desk();
            Option<PlayerCode> before = desk.Code;

            desk.SignedIn(Code);

            Assert.False(before.HasValue);
            Assert.Equal(Option.Some(Code), desk.Code);
            Assert.Equal(Option.Some(Code), Desk().Code);
        }

        [Fact]
        public void The_same_account_signed_in_again_writes_nothing()
        {
            Desk().SignedIn(Code);

            Desk().SignedIn(PlayerCode.Of("player-of-the-test"));

            Assert.Single(_books.Written);
        }

        [Fact]
        public void An_account_made_in_place_of_one_that_was_deleted_elsewhere_shows_its_own_code()
        {
            Desk().SignedIn(Code);
            PlayerCode another = PlayerCode.Of("another-player-of-the-test");

            Desk().SignedIn(another);

            Assert.Equal(Option.Some(another), Desk().Code);
        }

        [Fact]
        public void A_deletion_takes_the_data_first_then_what_the_phone_keeps_of_it_and_the_account_last()
        {
            AccountDesk desk = SignedInDesk();

            Delete(desk);

            Assert.Equal(new[] { ScriptedAccountServer.Data, BeginsAnew, ScriptedAccountServer.Account, IsGone }, _told);
            Assert.False(desk.Code.HasValue);
            Assert.False(desk.IsDeleting);
            Assert.False(Desk().Code.HasValue);
        }

        [Fact]
        public void A_deletion_waits_for_the_calls_on_their_way_and_lets_none_out_until_it_is_over()
        {
            AccountDesk desk = SignedInDesk();
            _server.HoldsAnswers = true;
            bool first = _gate.LetsOut();
            bool second = _gate.LetsOut();

            Delete(desk);
            bool third = _gate.LetsOut();
            _gate.CameBack();
            string[] withOneOut = _told.ToArray();
            _gate.CameBack();
            string[] withNoneOut = _told.ToArray();
            _server.LetOneAnswerCome();
            bool betweenTheTwo = _gate.LetsOut();
            _server.LetOneAnswerCome();

            Assert.True(first && second);
            Assert.False(third || betweenTheTwo);
            Assert.Empty(withOneOut);
            Assert.Equal(new[] { ScriptedAccountServer.Data }, withNoneOut);
            Assert.Equal(IsGone, _told[^1]);
            Assert.True(_gate.LetsOut());
        }

        [Fact]
        public void A_call_that_comes_back_when_nothing_waits_for_it_deletes_nothing()
        {
            AccountDesk desk = SignedInDesk();
            Delete(desk);
            _told.Clear();

            bool isOut = _gate.LetsOut();
            _gate.CameBack();

            Assert.True(isOut);
            Assert.Empty(_told);
        }

        [Fact]
        public void With_no_answer_to_the_data_s_deletion_all_stays_and_asking_again_goes_through()
        {
            AccountDesk desk = SignedInDesk();
            _server.Unanswered.Add(ScriptedAccountServer.Data);

            Delete(desk);
            string[] unanswered = _told.ToArray();
            bool isDeleting = desk.IsDeleting;
            Option<PlayerCode> code = desk.Code;
            bool letsOut = _gate.LetsOut();
            _gate.CameBack();
            _server.Unanswered.Clear();
            Delete(desk);

            Assert.Equal(new[] { ScriptedAccountServer.Data, NoAnswer }, unanswered);
            Assert.False(isDeleting);
            Assert.True(letsOut);
            Assert.Equal(Option.Some(Code), code);
            Assert.Equal(IsGone, _told[^1]);
            Assert.False(desk.Code.HasValue);
        }

        [Fact]
        public void With_no_answer_to_the_account_s_deletion_the_code_stays_until_asking_again_takes_it_too()
        {
            AccountDesk desk = SignedInDesk();
            _server.Unanswered.Add(ScriptedAccountServer.Account);

            Delete(desk);
            string[] unanswered = _told.ToArray();
            Option<PlayerCode> code = Desk().Code;
            bool letsOut = _gate.LetsOut();
            _gate.CameBack();
            _server.Unanswered.Clear();
            Delete(desk);

            Assert.Equal(new[] { ScriptedAccountServer.Data, BeginsAnew, ScriptedAccountServer.Account, NoAnswer }, unanswered);
            Assert.True(letsOut);
            Assert.Equal(Option.Some(Code), code);
            Assert.Equal(IsGone, _told[^1]);
            Assert.False(Desk().Code.HasValue);
        }

        [Fact]
        public void While_a_deletion_is_on_its_way_another_changes_nothing()
        {
            AccountDesk desk = SignedInDesk();
            _server.HoldsAnswers = true;
            Delete(desk);

            Delete(desk);
            bool isDeleting = desk.IsDeleting;
            _server.LetOneAnswerCome();
            _server.LetOneAnswerCome();

            Assert.True(isDeleting);
            Assert.Equal(new[] { ScriptedAccountServer.Data, BeginsAnew, ScriptedAccountServer.Account, IsGone }, _told);
        }

        /// <summary>The desk of the game just started on the phone.</summary>
        private AccountDesk Desk() => new(_books, _server, _gate) { DataDeleted = () => _told.Add(BeginsAnew) };

        private AccountDesk SignedInDesk()
        {
            AccountDesk desk = Desk();
            desk.SignedIn(Code);
            return desk;
        }

        private void Delete(AccountDesk desk) => desk.Delete(isGone => _told.Add(isGone ? IsGone : NoAnswer));
    }
}
