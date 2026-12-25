using System;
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
    /// says so, and goes through when the player asks again. An account deleted outside the game, by its code, is found out as
    /// the player comes to the game, or by any other call, and none is made in its place: the phone then begins anew too, as
    /// soon as it can.
    /// </summary>
    public sealed class AccountDeskTests
    {
        private const string SharingEnds = "the sharing of how they play ends";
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

        /// <summary>The statistics know the player by another id, so nobody could delete what they hold once the phone has forgotten it (Q115).</summary>
        [Fact]
        public void A_deletion_ends_the_sharing_of_how_they_play_before_anything_else()
        {
            AccountDesk desk = SignedInDesk();
            desk.SharingEnds = () => _told.Add(SharingEnds);
            _ = _gate.LetsOut();

            Delete(desk);
            string[] withACallOut = _told.ToArray();
            _gate.CameBack();

            Assert.Equal(new[] { SharingEnds }, withACallOut);
            Assert.Equal(new[] { SharingEnds, ScriptedAccountServer.Data, BeginsAnew, ScriptedAccountServer.Account, IsGone }, _told);
        }

        [Fact]
        public void With_an_account_deleted_outside_the_game_the_sharing_ends_too()
        {
            AccountDesk desk = SignedInDesk();
            desk.SharingEnds = () => _told.Add(SharingEnds);

            desk.FoundNone();

            Assert.Equal(new[] { SharingEnds, BeginsAnew }, _told);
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

        [Fact]
        public void An_account_deleted_outside_the_game_has_the_phone_begin_anew_once_every_call_is_back()
        {
            AccountDesk desk = SignedInDesk();
            _ = _gate.LetsOut();
            _ = _gate.LetsOut();

            desk.FoundNone();
            bool anotherGoesOut = _gate.LetsOut();
            _gate.CameBack();
            string[] withOneOut = _told.ToArray();
            _gate.CameBack();

            Assert.False(anotherGoesOut);
            Assert.Empty(withOneOut);
            Assert.Equal(new[] { BeginsAnew }, _told);
            Assert.False(desk.Code.HasValue || Desk().Code.HasValue);
            Assert.True(_gate.LetsOut());
        }

        /// <summary>Each of two calls has found the account gone before the other is back.</summary>
        [Fact]
        public void Two_calls_that_find_it_gone_at_once_leave_the_gate_open()
        {
            AccountDesk desk = SignedInDesk();
            _ = _gate.LetsOut();
            _ = _gate.LetsOut();

            desk.FoundNone();
            desk.FoundNone();
            _gate.CameBack();
            _gate.CameBack();

            Assert.Equal(new[] { BeginsAnew }, _told);
            Assert.True(_gate.LetsOut());
        }

        [Fact]
        public void An_account_that_the_player_s_own_step_made_meanwhile_stays_with_what_it_brought()
        {
            AccountDesk desk = SignedInDesk();
            PlayerCode another = PlayerCode.Of("another-player-of-the-test");
            _ = _gate.LetsOut();

            desk.FoundNone();
            desk.SignedIn(another);
            _gate.CameBack();

            Assert.Empty(_told);
            Assert.Equal(Option.Some(another), desk.Code);
            Assert.True(_gate.LetsOut());
        }

        [Fact]
        public void While_the_phone_can_not_begin_anew_all_stays_and_as_soon_as_it_can_it_does_so_once()
        {
            AccountDesk desk = SignedInDesk();
            desk.CanBeginAnew = () => false;

            desk.FoundNone();
            desk.BeginAnewIfItIsGone();
            string[] whileItCanNot = _told.ToArray();
            Option<PlayerCode> code = desk.Code;
            bool letsOut = _gate.LetsOut();
            _gate.CameBack();
            desk.CanBeginAnew = () => true;
            desk.BeginAnewIfItIsGone();
            desk.BeginAnewIfItIsGone();

            Assert.Empty(whileItCanNot);
            Assert.Equal(Option.Some(Code), code);
            Assert.True(letsOut);
            Assert.Equal(new[] { BeginsAnew }, _told);
            Assert.False(desk.Code.HasValue);
        }

        [Fact]
        public void An_account_that_is_there_has_nothing_begin_anew()
        {
            AccountDesk desk = SignedInDesk();

            desk.BeginAnewIfItIsGone();

            Assert.Empty(_told);
            Assert.Equal(Option.Some(Code), desk.Code);
        }

        [Fact]
        public void One_found_gone_that_the_player_deletes_in_the_game_too_begins_anew_once()
        {
            AccountDesk desk = SignedInDesk();
            desk.CanBeginAnew = () => false;
            desk.FoundNone();

            Delete(desk);
            desk.CanBeginAnew = () => true;
            desk.BeginAnewIfItIsGone();

            Assert.Equal(new[] { ScriptedAccountServer.Data, BeginsAnew, ScriptedAccountServer.Account, IsGone }, _told);
        }

        [Fact]
        public void The_player_who_comes_to_the_game_is_signed_in_to_the_account_there_is_by_a_call_of_the_game_s_own()
        {
            AccountDesk desk = Desk();
            var areUnasked = new List<bool>();
            _server.SigningIn = () => areUnasked.Add(_gate.IsUnasked);

            desk.ComesToTheFront();
            string[] withNoAccount = _told.ToArray();
            desk.SignedIn(Code);
            desk.ComesToTheFront();

            Assert.Empty(withNoAccount);
            Assert.Equal(new[] { ScriptedAccountServer.SignedIn }, _told);
            Assert.Equal(new[] { true }, areUnasked);
            Assert.False(_gate.IsUnasked);
        }

        [Fact]
        public void Coming_to_the_game_finds_out_that_the_account_was_deleted_outside_it()
        {
            AccountDesk desk = SignedInDesk();
            _server.SigningIn = desk.FoundNone;

            desk.ComesToTheFront();
            desk.ComesToTheFront();

            Assert.Equal(new[] { ScriptedAccountServer.SignedIn, BeginsAnew }, _told);
            Assert.False(Desk().Code.HasValue);
        }

        [Fact]
        public void A_phone_that_knows_of_no_account_has_nothing_to_begin_anew()
        {
            AccountDesk desk = Desk();

            desk.FoundNone();

            Assert.Empty(_told);
            Assert.Empty(_books.Written);
            Assert.True(_gate.LetsOut());
        }

        [Fact]
        public void A_deletion_in_the_game_goes_on_when_a_call_on_its_way_finds_no_account()
        {
            AccountDesk desk = SignedInDesk();
            _ = _gate.LetsOut();
            Delete(desk);

            desk.FoundNone();
            string[] withOneOut = _told.ToArray();
            _gate.CameBack();

            Assert.Empty(withOneOut);
            Assert.Equal(new[] { ScriptedAccountServer.Data, BeginsAnew, ScriptedAccountServer.Account, IsGone }, _told);
        }

        [Fact]
        public void A_deletion_without_an_answer_leaves_all_as_it_is_though_a_call_on_its_way_found_no_account()
        {
            AccountDesk desk = SignedInDesk();
            _server.Unanswered.Add(ScriptedAccountServer.Data);
            _ = _gate.LetsOut();
            Delete(desk);

            desk.FoundNone();
            _gate.CameBack();

            Assert.Equal(new[] { ScriptedAccountServer.Data, NoAnswer }, _told);
            Assert.Equal(Option.Some(Code), desk.Code);
        }

        [Fact]
        public void The_gate_tells_the_calls_that_the_game_makes_by_itself_from_those_the_player_asked_for()
        {
            AccountDesk desk = Desk();
            bool isUnasked = false;

            desk.CallUnasked(() =>
            {
                desk.CallUnasked(() => { });
                isUnasked = _gate.IsUnasked;
            });
            bool afterwards = _gate.IsUnasked;
            _ = Assert.Throws<InvalidOperationException>(() => desk.CallUnasked(() => throw new InvalidOperationException("A call that fails.")));

            Assert.True(isUnasked);
            Assert.False(afterwards || _gate.IsUnasked);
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
