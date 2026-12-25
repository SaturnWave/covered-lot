using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Daily;
using CoveredLot.Core.Duels;
using CoveredLot.Core.Leagues;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Online;
using CoveredLot.Core.Session;
using CoveredLot.Core.Testing;
using CoveredLot.Core.Tests.Support;
using CoveredLotCloud;
using PuzzleCore;
using PuzzleCore.Rules;
using SharedClient;
using Xunit;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The duels' way through the game's screens (NavigatorDuels), against the module's own code in memory. Home's ticket opens
    /// the duels' page, which leads to a rated duel, to a duel with a friend, whose code is sent or typed, to the rating board
    /// and to each duel's own page. A duel begins with the server's answer, and the page that asked says so meanwhile and says
    /// why when none comes. A try that is left stays open; one that has ended leads to what came of the duel, which the page
    /// follows as the answers come. The ways back lead to the duels' page and from there home.
    /// </summary>
    public sealed class NavigatorDuelsTests
    {
        private const string Rival = "a-rival-of-the-test";
        private const string Friend = "a-friend-of-the-test";

        private static readonly TesterCode FormBCode = TesterCode.Parse("K7Q2MU").TryGet(out TesterCode? code) ? code : throw new XunitException("no code");

        private static readonly DateTimeOffset Noon = new(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);

        private readonly ModuleDuelServer _server = new(Noon, PoolBoards.Boards(6));
        private readonly MemoryDuelBooks _books = new();

        private MemorySaves _saves = new(Owner(wonUpTo: 20));
        private Navigator _navigator;
        private int _changes;

        public NavigatorDuelsTests() => _navigator = Started();

        private List<string> Calls => _server.Line.Calls;

        [Fact]
        public void Home_s_ticket_opens_the_duels_from_level_20_s_win_on_and_for_the_owner_alone()
        {
            Navigator before = StartedAs(Owner(wonUpTo: 19));
            Navigator tester = StartedAs(TestSave.Of(new TestPlayer.Tester(FormBCode), new LevelNumber(21)));
            Navigator without = Started(withDuels: false);

            Assert.All(new[] { before, tester, without }, navigator =>
            {
                Assert.False(Assert.IsType<AppScreen.Home>(navigator.Screen).DuelTicket.HasValue);
                navigator.ShowDuels();
                Assert.IsType<AppScreen.Home>(navigator.Screen);
            });

            Assert.True(TicketOf(_navigator).IsNew);
            _navigator.ShowDuels();
            Assert.Equal(DuelNotice.None, Assert.IsType<AppScreen.Duels>(_navigator.Screen).Notice);
            _navigator.LeaveDuels();
            Assert.False(TicketOf(_navigator).IsNew);
        }

        [Fact]
        public void Whoever_has_been_on_the_duels_page_finds_the_duels_open_from_then_on()
        {
            _navigator.ShowDuels();

            Navigator later = StartedAs(Owner(wonUpTo: 3));
            later.ShowDuels();

            Assert.IsType<AppScreen.Duels>(later.Screen);
        }

        [Fact]
        public void A_duel_begins_with_the_server_s_answer_and_the_page_says_that_it_asks_until_then()
        {
            _navigator.ShowDuels();
            _server.Line.HoldsAnswers = true;
            _navigator.StartDuel();
            AppScreen asking = _navigator.Screen;
            _navigator.StartDuel();
            _navigator.PlayAFriend();
            _navigator.EnterFriendCode();
            _navigator.ShowRatingBoard();
            _navigator.CloseDuelNotice();
            Assert.Same(asking, _navigator.Screen);
            Assert.Equal(DuelNotice.Asking, Assert.IsType<AppScreen.Duels>(asking).Notice);
            _changes = 0;

            _server.Line.LetOneAnswerCome();

            GameSession session = Assert.IsType<AppScreen.PlayingDuel>(_navigator.Screen).Game.Session;
            Assert.Same(session, SessionIn(_navigator));
            Assert.Equal(1, _changes);
            Assert.Equal(new[] { "GetDuels", "StartDuel" }, Calls);
        }

        [Fact]
        public void In_a_duel_nothing_helps_and_the_levels_ways_out_do_nothing()
        {
            Begin();
            AppScreen playing = _navigator.Screen;

            _navigator.BackToList();
            _navigator.Again();
            _navigator.ShowDuels();
            _navigator.LeaveDuels();

            Assert.Same(playing, _navigator.Screen);
            Assert.False(_navigator.HasInsight);
            Assert.False(_navigator.CanUseInsight);
            Assert.False(_navigator.CanPlayAgain);
        }

        [Fact]
        public void Without_a_connection_the_page_says_so_and_the_same_press_asks_once_more()
        {
            _navigator.ShowDuels();
            _server.Line.IsOffline = true;

            _navigator.StartDuel();
            DuelNotice first = NoticeNow();
            _navigator.CloseDuelNotice();
            DuelNotice closed = NoticeNow();
            _navigator.StartDuel();
            _server.Line.IsOffline = false;
            _navigator.StartDuel();

            Assert.Equal((DuelNotice.NoConnection, DuelNotice.None), (first, closed));
            Assert.IsType<AppScreen.PlayingDuel>(_navigator.Screen);
        }

        [Fact]
        public void With_three_results_waiting_the_page_says_so_and_leads_to_a_friend_s_code()
        {
            WaitWithThree();
            _navigator.StartDuel();
            DuelNotice full = NoticeNow();

            _navigator.EnterFriendCode();

            Assert.Equal(DuelNotice.Full, full);
            Assert.Empty(Assert.IsType<AppScreen.TypingCode>(_navigator.Screen).Code.Letters);
            FriendCode code = _server.Invites(Friend, solves: true);
            _navigator.PasteCode(code.Text);
            _navigator.StartDuel();
            Assert.Equal(DuelKind.Friend, Assert.IsType<AppScreen.PlayingDuel>(_navigator.Screen).Game.Lot.Attempt.Kind);
        }

        [Fact]
        public void A_new_duel_with_a_friend_finds_no_place_beside_three_results_either()
        {
            WaitWithThree();
            _navigator.PlayAFriend();

            _navigator.StartDuel();
            DuelNotice full = Assert.IsType<AppScreen.FriendDuel>(_navigator.Screen).Notice;
            _navigator.EnterFriendCode();

            Assert.Equal(DuelNotice.Full, full);
            Assert.IsType<AppScreen.TypingCode>(_navigator.Screen);
        }

        [Fact]
        public void With_no_lot_left_the_page_says_so()
        {
            var empty = new ModuleDuelServer(Noon, Enumerable.Empty<PoolBoard>());
            _navigator = Started(empty);
            _navigator.ShowDuels();

            _navigator.StartDuel();

            Assert.Equal(DuelNotice.NoLot, NoticeNow());
        }

        [Fact]
        public void A_try_that_is_left_stays_open_and_goes_on_from_the_page_with_no_call()
        {
            GameSession session = Begin();
            LotPlays.PlayTheFirst(2, session);
            Assert.Equal(LeavingTheTry.DuelStaysOpen, Asked());

            _navigator.LeaveTheTry();
            Assert.True(Assert.IsType<AppScreen.Duels>(_navigator.Screen).Page.Open.HasValue);
            Assert.False(_navigator.AsksBeforeLeaving.HasValue);
            Calls.Clear();
            _navigator.StartDuel();

            Assert.Equal(2, SessionIn(_navigator).MovesMade.Value);
            Assert.Empty(Calls);
        }

        [Fact]
        public void The_first_try_of_a_duel_leads_to_its_page_where_it_waits_for_a_rival()
        {
            GameSession session = Begin();
            DuelId duel = DuelNow();
            LotPlays.WinAtPar(session);
            Assert.False(_navigator.AsksBeforeLeaving.HasValue);

            _navigator.LeaveTheTry();

            AppScreen.DuelEnded ended = Ended();
            Assert.Equal((duel, DuelNotice.None, OpponentBlock.None), (ended.Duel, ended.Notice, ended.Block));
            Assert.Equal(duel, Assert.IsType<DuelStanding.Waiting>(ended.Standing).Result.Duel);
            Assert.False(_navigator.CanBlock);
        }

        [Fact]
        public void The_second_try_of_a_duel_leads_to_its_result_which_is_new_no_more()
        {
            _ = _server.PlaysRated(Rival, solves: false);
            LotPlays.WinAtPar(Begin());

            _navigator.LeaveTheTry();

            Assert.Equal(DuelOutcome.Won, Played().Outcome);
            _navigator.LeaveDuels();
            Assert.Equal(0, Assert.IsType<AppScreen.Duels>(_navigator.Screen).Page.NewResults);
        }

        [Fact]
        public void A_try_given_up_leads_to_what_came_of_the_duel_too()
        {
            _ = _server.PlaysRated(Rival, solves: true);
            _ = Begin();

            bool isGivenUp = _navigator.GiveUpTheTry();
            bool once = _navigator.GiveUpTheTry();

            Assert.True(isGivenUp);
            Assert.False(once);
            Assert.Equal((DuelOutcome.Lost, DailyEnd.Conceded), (Played().Outcome, Assert.IsType<DuelPlay.Counted>(Played().Mine).Result.End));
        }

        [Fact]
        public void While_the_record_is_on_its_way_the_page_says_so_and_turns_with_the_answer()
        {
            _ = _server.PlaysRated(Rival, solves: false);
            GameSession session = Begin();
            _server.Line.HoldsAnswers = true;
            LotPlays.WinAtPar(session);
            _navigator.LeaveTheTry();
            Assert.IsType<DuelStanding.Sending>(Ended().Standing);
            _changes = 0;

            _server.Line.LetOneAnswerCome();

            Assert.Equal(DuelOutcome.Won, Played().Outcome);
            Assert.True(_changes > 0);
            Assert.Equal(0, TicketAfterHome().NewResults);
        }

        [Fact]
        public void A_record_that_had_no_answer_is_sent_once_more_from_its_page()
        {
            GameSession session = Begin();
            _server.Line.IsOffline = true;
            LotPlays.WinAtPar(session);
            _navigator.LeaveTheTry();
            Assert.IsType<DuelStanding.Unsent>(Ended().Standing);
            _navigator.SendTheTryAgain();
            Assert.IsType<DuelStanding.Unsent>(Ended().Standing);

            _server.Line.IsOffline = false;
            _navigator.SendTheTryAgain();
            AppScreen waiting = _navigator.Screen;
            Calls.Clear();
            _navigator.SendTheTryAgain();

            Assert.IsType<DuelStanding.Waiting>(Assert.IsType<AppScreen.DuelEnded>(waiting).Standing);
            Assert.Same(waiting, _navigator.Screen);
            Assert.Empty(Calls);
        }

        [Fact]
        public void A_try_the_server_has_no_duel_for_leads_to_the_duels_page_which_says_so()
        {
            GameSession session = Begin();
            _server.DeletesTheirData(ModuleDuelServer.Player);
            LotPlays.WinAtPar(session);

            _navigator.LeaveTheTry();

            Assert.Equal(DuelNotice.NotCounted, NoticeNow());
            _navigator.CloseDuelNotice();
            Assert.Equal(DuelNotice.None, NoticeNow());
        }

        [Fact]
        public void A_waiting_page_turns_to_the_result_when_the_game_comes_to_the_front_after_a_rival_has_played()
        {
            LotPlays.WinAtPar(Begin());
            _navigator.LeaveTheTry();
            _ = _server.PlaysRated(Rival, solves: false);
            _server.Now = Noon.AddMinutes(10);
            _changes = 0;

            _navigator.ComesToTheFront();

            Assert.Equal(DuelOutcome.Won, Played().Outcome);
            Assert.Equal(1, _changes);
        }

        [Fact]
        public void What_a_duel_s_page_says_stays_when_an_answer_makes_the_page_anew()
        {
            WaitWithThree();
            DuelId oldest = Assert.IsType<AppScreen.Duels>(_navigator.Screen).Page.Waiting[0].Duel;
            _navigator.ShowDuel(oldest);
            _navigator.StartDuel();
            Assert.Equal(DuelNotice.Full, Ended().Notice);
            _ = _server.PlaysRated(Rival, solves: false);
            _server.Now = Noon.AddMinutes(10);

            _navigator.ComesToTheFront();

            Assert.Equal((DuelNotice.Full, DuelOutcome.Won), (Ended().Notice, Played().Outcome));
            _navigator.CloseDuelNotice();
            Assert.Equal((DuelNotice.None, DuelOutcome.Won), (Ended().Notice, Played().Outcome));
        }

        [Fact]
        public void The_next_duel_from_a_result_s_page_leaves_the_opponent_blocked()
        {
            _ = _server.PlaysRated(Rival, solves: false);
            LotPlays.WinAtPar(Begin());
            _navigator.LeaveTheTry();
            _navigator.AskToBlock();
            _navigator.BlockOpponent();
            _server.Line.IsOffline = true;

            _navigator.StartDuel();

            Assert.Equal((DuelNotice.NoConnection, true), (Ended().Notice, Played().Talk.IsBlocked));
        }

        [Fact]
        public void Home_s_ticket_tells_of_a_result_that_has_come_until_the_player_has_been_on_the_page()
        {
            LotPlays.WinAtPar(Begin());
            _navigator.LeaveTheTry();
            DuelsPage waiting = TicketAfterHome();
            _ = _server.PlaysRated(Rival, solves: true);
            _server.Now = Noon.AddMinutes(10);

            _navigator.ComesToTheFront();
            DuelsPage come = TicketOf(_navigator);
            _navigator.ShowDuels();
            bool newOnThePage = Assert.Single(Assert.IsType<AppScreen.Duels>(_navigator.Screen).Page.Results).IsNew;
            DuelsPage seen = TicketAfterHome();

            Assert.Equal((1, 0), (waiting.Waiting.Count, waiting.NewResults));
            Assert.Equal((0, 1), (come.Waiting.Count, come.NewResults));
            Assert.True(newOnThePage);
            Assert.Equal(0, seen.NewResults);
        }

        [Fact]
        public void The_duels_page_opens_each_duel_and_one_more_starts_from_there()
        {
            _ = _server.PlaysRated(Rival, solves: false);
            LotPlays.WinAtPar(Begin());
            _navigator.LeaveTheTry();
            DuelId over = Ended().Duel;
            _navigator.StartDuel();
            LotPlays.WinAtPar(SessionIn(_navigator));
            _navigator.LeaveTheTry();
            DuelId waiting = Ended().Duel;
            _navigator.ShowDuel(over);
            Assert.Equal(waiting, Ended().Duel);
            _navigator.LeaveDuels();

            _navigator.ShowDuel(over);
            AppScreen.DuelEnded result = Ended();
            _navigator.LeaveDuels();
            _navigator.ShowDuel(waiting);

            Assert.NotEqual(over, waiting);
            Assert.IsType<DuelStanding.Over>(result.Standing);
            Assert.IsType<DuelStanding.Waiting>(Ended().Standing);
        }

        [Fact]
        public void A_duel_with_a_friend_starts_with_the_player_s_own_try_and_leads_to_its_code()
        {
            _navigator.ShowDuels();
            _navigator.PlayAFriend();
            Assert.Equal(DuelNotice.None, Assert.IsType<AppScreen.FriendDuel>(_navigator.Screen).Notice);

            _navigator.StartDuel();
            DuelId duel = DuelNow();
            LotPlays.WinAtPar(SessionIn(_navigator));
            _navigator.LeaveTheTry();
            AppScreen.CodeToSend toSend = Assert.IsType<AppScreen.CodeToSend>(_navigator.Screen);
            _navigator.LeaveDuels();
            _navigator.ShowDuel(duel);
            AppScreen.CodeToSend again = Assert.IsType<AppScreen.CodeToSend>(_navigator.Screen);

            Assert.Equal(duel, toSend.Result.Duel);
            Assert.Equal(toSend.Code.Text, again.Code.Text);
            _navigator.LeaveDuels();
            _ = _server.PlaysWith(Friend, toSend.Code, solves: false);
            _navigator.ComesToTheFront();
            _navigator.ShowDuel(duel);
            Assert.Equal(DuelKind.Friend, Played().Kind);
        }

        [Fact]
        public void The_page_of_a_code_turns_to_the_duel_once_the_friend_has_taken_it_and_to_its_result_after()
        {
            _navigator.ShowDuels();
            _navigator.PlayAFriend();
            _navigator.StartDuel();
            LotPlays.WinAtPar(SessionIn(_navigator));
            _navigator.LeaveTheTry();
            AppScreen.CodeToSend toSend = Assert.IsType<AppScreen.CodeToSend>(_navigator.Screen);
            _navigator.ComesToTheFront();
            Assert.Same(toSend, _navigator.Screen);

            _server.Takes(Friend, toSend.Code);
            _server.Now = Noon.AddMinutes(10);
            _navigator.ComesToTheFront();
            DuelWaiting taken = Assert.IsType<DuelStanding.Waiting>(Ended().Standing).Result;
            _ = _server.PlaysWith(Friend, toSend.Code, solves: false);
            _server.Now = Noon.AddMinutes(20);
            _navigator.ComesToTheFront();

            Assert.Equal((toSend.Result.Duel, false), (taken.Duel, taken.Code.HasValue));
            Assert.Equal(DuelOutcome.Won, Played().Outcome);
        }

        [Fact]
        public void A_friend_s_code_is_typed_letter_by_letter_and_opens_their_duel()
        {
            FriendCode code = _server.Invites(Friend, solves: true);
            _navigator.ShowDuels();
            _navigator.EnterFriendCode();
            _navigator.DeleteLetter();
            _navigator.TypeLetter('Z');
            _navigator.DeleteLetter();
            for (int at = 0; at < FriendCode.Length; at++)
            {
                _navigator.StartDuel();
                Assert.Equal(at, Typing().Code.Letters.Length);
                Assert.False(Typing().Code.Whole.HasValue);
                _navigator.TypeLetter('O');
                _navigator.TypeLetter(code.Text[at]);
            }

            _navigator.TypeLetter('Z');
            Assert.Equal(code.Text, Typing().Code.Letters);
            Assert.DoesNotContain("JoinFriendDuel", Calls);
            _navigator.StartDuel();

            DuelLot lot = Assert.IsType<AppScreen.PlayingDuel>(_navigator.Screen).Game.Lot;
            Assert.Equal((DuelKind.Friend, DuelSeat.Second), (lot.Attempt.Kind, lot.Attempt.Seat));
        }

        [Theory]
        [InlineData("7KQ4MXT9", "7KQ4MXT9")]
        [InlineData(" 7kq4 mxt9\n", "7KQ4MXT9")]
        [InlineData("7KQ4-MXT9", "7KQ4MXT9")]
        [InlineData("Play me in Covered Lot. My code is 7KQ4 MXT9, it is good for 7 days.", "7KQ4MXT9")]
        [InlineData("Duel! (7kq4mxt9)", "7KQ4MXT9")]
        [InlineData("Code: 7KQ4-MXT9.", "7KQ4MXT9")]
        [InlineData("7KQ4MXT", "7K")]
        [InlineData("7KQ4MXT99", "7K")]
        [InlineData("What a nice game with 12345678 levels", "7K")]
        [InlineData("", "7K")]
        public void A_copied_text_gives_the_code_that_is_in_it_whole_or_leaves_what_is_typed(string copied, string letters)
        {
            _navigator.ShowDuels();
            _navigator.EnterFriendCode();
            _navigator.TypeLetter('7');
            _navigator.TypeLetter('K');

            _navigator.PasteCode(copied);

            Assert.Equal(letters, Typing().Code.Letters);
        }

        [Fact]
        public void A_code_that_opens_no_duel_says_why_until_it_is_changed()
        {
            _navigator.ShowDuels();
            _navigator.EnterFriendCode();
            _navigator.PasteCode("ZZZZZZZZ");

            _navigator.StartDuel();
            Option<DuelJoinRefusal> refused = Typing().Refusal;
            _navigator.TypeLetter('Z');
            Option<DuelJoinRefusal> oneTooMany = Typing().Refusal;
            _navigator.DeleteLetter();

            Assert.Equal(Option.Some(DuelJoinRefusal.UnknownCode), refused);
            Assert.Equal(refused, oneTooMany);
            Assert.False(Typing().Refusal.HasValue);
            Assert.Equal("ZZZZZZZ", Typing().Code.Letters);
        }

        [Fact]
        public void Without_a_connection_the_typed_code_stays_and_the_page_says_so()
        {
            _navigator.ShowDuels();
            _navigator.EnterFriendCode();
            _navigator.PasteCode("ZZZZZZZZ");
            _server.Line.IsOffline = true;

            _navigator.StartDuel();

            Assert.Equal(("ZZZZZZZZ", DuelNotice.NoConnection), (Typing().Code.Letters, Typing().Notice));
            _navigator.LeaveDuels();
            Assert.IsType<AppScreen.Duels>(_navigator.Screen);
        }

        [Fact]
        public void A_code_refused_for_a_try_that_is_open_leads_to_the_page_that_has_the_try()
        {
            FriendCode code = _server.Invites(Friend, solves: true);
            _navigator.ShowDuels();
            _navigator.EnterFriendCode();
            _navigator.PasteCode(code.Text);
            Navigator otherPhone = Started(books: new MemoryDuelBooks());
            otherPhone.ShowDuels();
            otherPhone.StartDuel();

            _navigator.StartDuel();

            Assert.True(Assert.IsType<AppScreen.Duels>(_navigator.Screen).Page.Open.HasValue);
        }

        [Fact]
        public void While_a_try_is_open_neither_a_friend_duel_nor_a_code_can_be_started()
        {
            _ = Begin();
            _navigator.LeaveTheTry();
            AppScreen page = _navigator.Screen;

            _navigator.PlayAFriend();
            _navigator.EnterFriendCode();

            Assert.Same(page, _navigator.Screen);
        }

        [Fact]
        public void The_rating_board_comes_from_the_server_at_each_visit_and_says_when_none_came()
        {
            _navigator.ShowDuels();
            _server.Line.HoldsAnswers = true;
            _navigator.ShowRatingBoard();
            AppScreen asking = _navigator.Screen;
            _navigator.ShowRatingBoard();
            Assert.Same(asking, _navigator.Screen);
            Assert.IsType<RatingBoardState.Asked>(BoardNow().State);
            _server.Line.LetOneAnswerCome();
            RatingBoardState given = BoardNow().State;
            _server.Line.HoldsAnswers = false;
            _navigator.LeaveDuels();
            _server.Line.IsOffline = true;
            _navigator.ShowRatingBoard();
            RatingBoardState none = BoardNow().State;
            _server.Line.IsOffline = false;
            _navigator.ShowRatingBoard();

            Assert.IsType<RatingBoardStanding.Unsettled>(Assert.IsType<RatingBoardState.Given>(given).Answer.Standing);
            Assert.IsType<RatingBoardState.NoAnswer>(none);
            Assert.IsType<RatingBoardState.Given>(BoardNow().State);
            _navigator.StartDuel();
            Assert.IsType<AppScreen.PlayingDuel>(_navigator.Screen);
        }

        [Fact]
        public void A_board_or_a_duel_that_comes_after_the_player_has_gone_on_changes_only_what_the_pages_show()
        {
            _navigator.ShowDuels();
            _server.Line.HoldsAnswers = true;
            _navigator.ShowRatingBoard();
            _navigator.LeaveDuels();
            _server.Line.LetOneAnswerCome();
            Assert.IsType<AppScreen.Duels>(_navigator.Screen);

            _server.Line.LetOneAnswerCome();
            _navigator.StartDuel();
            _navigator.LeaveDuels();
            _navigator.ShowDuels();
            _changes = 0;
            _server.Line.LetOneAnswerCome();

            Assert.True(Assert.IsType<AppScreen.Duels>(_navigator.Screen).Page.Open.HasValue);
            Assert.True(_changes > 0);
        }

        [Fact]
        public void An_opponent_is_blocked_once_the_player_is_sure()
        {
            _ = _server.PlaysRated(Rival, solves: false);
            LotPlays.WinAtPar(Begin());
            _navigator.LeaveTheTry();
            Assert.True(_navigator.CanBlock);
            Calls.Clear();

            _navigator.BlockOpponent();
            _navigator.AskToBlock();
            OpponentBlock asks = Ended().Block;
            _navigator.KeepOpponent();
            OpponentBlock kept = Ended().Block;
            Assert.Empty(Calls);
            _navigator.AskToBlock();
            _navigator.LeaveDuels();
            Assert.Equal(OpponentBlock.None, Ended().Block);
            _navigator.AskToBlock();
            _navigator.BlockOpponent();

            Assert.Equal((OpponentBlock.Asks, OpponentBlock.None, OpponentBlock.None), (asks, kept, Ended().Block));
            Assert.True(Played().Talk.IsBlocked);
            Assert.Equal(new[] { "BlockOpponent" }, Calls);
            Assert.False(_navigator.CanBlock);
            _navigator.AskToBlock();
            Assert.Equal(OpponentBlock.None, Ended().Block);
        }

        [Fact]
        public void Blocking_without_a_connection_says_so_and_can_be_tried_again()
        {
            _ = _server.PlaysRated(Rival, solves: false);
            LotPlays.WinAtPar(Begin());
            _navigator.LeaveTheTry();
            _server.Line.IsOffline = true;
            _navigator.AskToBlock();
            _navigator.BlockOpponent();
            OpponentBlock offline = Ended().Block;
            _server.Line.IsOffline = false;
            _server.Line.HoldsAnswers = true;
            _navigator.BlockOpponent();
            OpponentBlock sending = Ended().Block;
            _navigator.KeepOpponent();
            _server.Line.LetOneAnswerCome();

            Assert.Equal((OpponentBlock.NoConnection, OpponentBlock.Sending, OpponentBlock.None), (offline, sending, Ended().Block));
            Assert.True(Played().Talk.IsBlocked);
        }

        [Fact]
        public void A_duel_that_was_called_off_has_no_opponent_to_block()
        {
            _ = _server.PlaysRated(Rival, solves: true);
            GameSession session = Begin();
            _server.DeletesTheirData(Rival);
            LotPlays.WinAtPar(session);
            _navigator.LeaveTheTry();

            _navigator.AskToBlock();

            Assert.IsType<DuelResult.Withdrawn>(Assert.IsType<DuelStanding.Over>(Ended().Standing).Result);
            Assert.False(_navigator.CanBlock);
            Assert.Equal(OpponentBlock.None, Ended().Block);
        }

        [Fact]
        public void The_game_in_the_background_keeps_the_try_in_play_as_it_stands()
        {
            LotPlays.PlayTheFirst(2, Begin());

            _navigator.GoesToTheBackground();
            Navigator startedAgain = Started();
            startedAgain.ShowDuels();
            startedAgain.StartDuel();

            Assert.Equal(2, SessionIn(startedAgain).MovesMade.Value);
        }

        /// <summary>A crash gives no notice, so the game cannot wait for one.</summary>
        [Fact]
        public void The_try_goes_on_after_a_crash_from_the_last_move_the_lot_lay_still_after()
        {
            GameSession session = Begin();
            LotPlays.PlayTheFirst(2, session);

            _navigator.LotLiesStill();
            Navigator startedAgain = Started();
            startedAgain.ShowDuels();
            startedAgain.StartDuel();

            Assert.Equal(2, SessionIn(startedAgain).MovesMade.Value);
        }

        private static TestSave Owner(int wonUpTo) => TestSave.Start(new TestPlayer.Owner(TestForm.A)).WithLevelWon(new LevelNumber(wonUpTo), StarRating.Three);

        private static DuelsPage TicketOf(Navigator navigator) => Some(Assert.IsType<AppScreen.Home>(navigator.Screen).DuelTicket);

        private static GameSession SessionIn(Navigator navigator) => Some(navigator.Screen.SessionInPlay);

        private static T Some<T>(Option<T> value) => value.TryGet(out T? some) ? some : throw new XunitException("Nothing where something was expected.");

        /// <summary>Goes to the duels' page and starts a rated duel: the session in play.</summary>
        private GameSession Begin()
        {
            _navigator.ShowDuels();
            _navigator.StartDuel();
            return SessionIn(_navigator);
        }

        /// <summary>Plays three rated duels that wait for a rival, and goes back to the duels' page.</summary>
        private void WaitWithThree()
        {
            _navigator.ShowDuels();
            for (int duel = 1; duel <= DuelRules.MostWaiting; duel++)
            {
                _navigator.StartDuel();
                LotPlays.WinAtPar(SessionIn(_navigator));
                _navigator.LeaveTheTry();
            }

            _navigator.LeaveDuels();
        }

        /// <summary>The duel whose try is in play.</summary>
        private DuelId DuelNow() => Assert.IsType<AppScreen.PlayingDuel>(_navigator.Screen).Game.Lot.Duel;

        private AppScreen.DuelEnded Ended() => Assert.IsType<AppScreen.DuelEnded>(_navigator.Screen);

        private DuelResult.Played Played() => Assert.IsType<DuelResult.Played>(Assert.IsType<DuelStanding.Over>(Ended().Standing).Result);

        private DuelNotice NoticeNow() => Assert.IsType<AppScreen.Duels>(_navigator.Screen).Notice;

        private AppScreen.TypingCode Typing() => Assert.IsType<AppScreen.TypingCode>(_navigator.Screen);

        private AppScreen.RatingBoard BoardNow() => Assert.IsType<AppScreen.RatingBoard>(_navigator.Screen);

        private LeavingTheTry Asked() => Some(_navigator.AsksBeforeLeaving);

        /// <summary>Goes home from a page of the duels: the ticket there.</summary>
        private DuelsPage TicketAfterHome()
        {
            while (!(_navigator.Screen is AppScreen.Home))
            {
                _navigator.LeaveDuels();
            }

            return TicketOf(_navigator);
        }

        /// <summary>The game started with this save in place of the phone's.</summary>
        private Navigator StartedAs(TestSave save)
        {
            _saves = new MemorySaves(save);
            return Started();
        }

        private Navigator Started(ModuleDuelServer? server = null, MemoryDuelBooks? books = null, bool withDuels = true) => DuelNavigators.Started(
            server ?? _server,
            withDuels ? Option.Some(books ?? _books) : Option.None<MemoryDuelBooks>(),
            _saves,
            () => _changes++);
    }
}
