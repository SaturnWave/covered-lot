using System;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Online;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Session;
using CoveredLot.Core.Testing;
using CoveredLot.Core.Tests.Support;
using PuzzleCore;
using PuzzleCore.Rules;
using Xunit;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// What the duels' pages say in the states that the captures' samples do not hold (DuelSamplesTests compares those with
    /// the design's): with a code that opens no duel, on a friend duel that finds no place, once a try's day is over, while
    /// the server is asked, and when it has not answered yet. The player walks there against the module's own code in memory.
    /// </summary>
    public sealed class DuelPictureTests
    {
        private const string Rival = "a-rival-of-the-test";
        private const string Friend = "a-friend-of-the-test";

        private static readonly DateTimeOffset Noon = new(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);

        private readonly ModuleDuelServer _server = new(Noon, PoolBoards.Boards(6));
        private readonly Navigator _navigator;

        public DuelPictureTests()
        {
            _navigator = PlayerPastLevel20();
            _navigator.ShowDuels();
        }

        [Fact]
        public void Before_the_server_has_given_a_rating_a_question_mark_stands_in_its_place()
        {
            _server.Line.IsOffline = true;
            Navigator neverOnline = PlayerPastLevel20();
            neverOnline.ShowDuels();

            DuelsPicture page = DuelsPicture.Of(Assert.IsType<AppScreen.Duels>(neverOnline.Screen));

            Assert.Equal(("?", false, "The ? goes when your rating settles."), (page.Rating, page.IsSettled, DuelWords.Or(page.RatingSettles)));
        }

        [Fact]
        public void A_code_no_duel_has_says_so()
        {
            _navigator.EnterFriendCode();
            _navigator.PasteCode("ZZZZZZZZ");
            _navigator.StartDuel();

            Assert.Equal(("NO SUCH CODE", "No duel has this code. Check it with your friend."), Refusal());
        }

        [Fact]
        public void The_player_s_own_code_says_so()
        {
            _navigator.PlayAFriend();
            _navigator.StartDuel();
            LotPlays.WinAtPar(InPlay());
            _navigator.LeaveTheTry();
            string own = Assert.IsType<AppScreen.CodeToSend>(_navigator.Screen).Code.Text;
            _navigator.LeaveDuels();
            _navigator.EnterFriendCode();
            _navigator.PasteCode(own);
            _navigator.StartDuel();

            Assert.Equal(("YOUR OWN", "This is your own code. Send it to a friend."), Refusal());
        }

        [Fact]
        public void A_code_older_than_7_days_says_that_it_has_ended()
        {
            FriendCode code = _server.Invites(Friend, solves: true);
            _server.Now = Noon.AddDays(7).AddMinutes(1);
            _navigator.EnterFriendCode();
            _navigator.PasteCode(code.Text);
            _navigator.StartDuel();

            Assert.Equal(("ENDED", "This code has ended. Ask for a new one."), Refusal());
        }

        [Fact]
        public void Without_a_connection_the_friend_s_pages_say_what_a_duel_needs()
        {
            _server.Line.IsOffline = true;
            _navigator.PlayAFriend();
            _navigator.StartDuel();
            Assert.Equal("NO CONNECTION/A duel needs+the internet./Levels play without it.", DuelWords.Of(Held(FriendStart().Slip)));

            _navigator.LeaveDuels();
            _navigator.EnterFriendCode();
            _navigator.PasteCode("ZZZZZZZZ");
            _navigator.StartDuel();
            Assert.Equal("NO CONNECTION/A duel needs+the internet./Levels play without it.", DuelWords.Of(Held(Typing().Slip)));
        }

        [Fact]
        public void A_friend_duel_beside_three_results_that_wait_has_no_place_and_leads_to_a_friend_s_code()
        {
            for (int duel = 1; duel <= DuelRules.MostWaiting; duel++)
            {
                _navigator.StartDuel();
                LotPlays.WinAtPar(InPlay());
                _navigator.LeaveTheTry();
            }

            _navigator.LeaveDuels();
            _navigator.PlayAFriend();
            _navigator.StartDuel();
            SlipPicture slip = Held(FriendStart().Slip);

            Assert.Equal("3 OF 3 WAIT/Three results+wait already./A friend's code still works.+Try again later.", DuelWords.Of(slip));
            Assert.Equal("EnterCode Main Key ENTER A CODE, Back Plain BACK", DuelWords.PlatesOf(slip));
        }

        [Fact]
        public void A_try_the_server_has_no_duel_for_is_not_counted_and_the_page_says_so()
        {
            _navigator.StartDuel();
            GameSession session = InPlay();
            _server.DeletesTheirData(ModuleDuelServer.Player);
            LotPlays.WinAtPar(session);
            _navigator.LeaveTheTry();
            SlipPicture slip = Held(Duels().Slip);

            Assert.Equal("DUEL/This duel could+not be counted./Your rating does not change.", DuelWords.Of(slip));
            Assert.Equal("Back Main BACK", DuelWords.PlatesOf(slip));
        }

        [Fact]
        public void Once_the_day_of_a_try_that_had_no_answer_is_over_the_pages_say_so()
        {
            _navigator.StartDuel();
            GameSession session = InPlay();
            _server.Line.IsOffline = true;
            LotPlays.WinAtPar(session);
            _navigator.LeaveTheTry();
            _server.Now = Noon.AddHours(24).AddMinutes(1);
            _navigator.LeaveDuels();
            DuelTryStubPicture stub = Held(Duels().Try);

            Assert.Equal(("IS NOT SENT", "Its day is over."), (stub.End, stub.Sentence));
            _navigator.ShowDuel(Held(stub.Page));
            Assert.Equal("free: NO CONNECTION It needs the internet. Its day is over.", DuelWords.Of(Ended().Other));
        }

        [Fact]
        public void The_slip_over_a_try_in_play_is_the_Daily_Lot_s_under_the_duel_s_name()
        {
            SlipPicture slip = SlipPicture.Of(LeavingTheTry.DuelStaysOpen);

            Assert.Equal("DUEL/Leave this try?/Your try stays open.", DuelWords.Of(slip));
            Assert.Equal("KeepPlaying Main KEEP PLAYING, Leave Plain LEAVE, GiveUp Quiet GIVE UP (It ends as not solved.)", DuelWords.PlatesOf(slip));
        }

        [Fact]
        public void Blocking_goes_from_the_question_over_a_missing_connection_to_its_word()
        {
            _ = _server.PlaysRated(Rival, solves: false);
            _navigator.StartDuel();
            LotPlays.WinAtPar(InPlay());
            _navigator.LeaveTheTry();
            _navigator.AskToBlock();
            _server.Line.IsOffline = true;
            _navigator.BlockOpponent();
            SlipPicture offline = Held(Ended().Slip);
            _server.Line.IsOffline = false;
            _navigator.BlockOpponent();

            Assert.Equal("NO CONNECTION/Blocking needs+the internet./", DuelWords.Of(offline));
            Assert.Equal("BlockOpponent Main TRY AGAIN, KeepOpponent Plain BACK", DuelWords.PlatesOf(offline));
            Assert.False(Ended().Slip.HasValue);
            Assert.Equal(("BLOCKED", true), (Held(Ended().Block).Word, Held(Ended().Block).IsDone));
        }

        [Fact]
        public void A_line_goes_from_the_slip_that_offers_it_over_a_missing_connection_to_its_stamp()
        {
            _ = _server.PlaysRated(Rival, solves: false);
            _navigator.StartDuel();
            LotPlays.WinAtPar(InPlay());
            _navigator.LeaveTheTry();
            _navigator.ChooseALine();
            _server.Line.IsOffline = true;
            _navigator.SayLine(DuelLine.ToughLot);
            DuelEndedPicture offline = Ended();
            _server.Line.IsOffline = false;
            _server.Line.HoldsAnswers = true;
            _navigator.SayTheLineAgain();
            DuelEndedPicture sending = Ended();
            _server.Line.LetOneAnswerCome();

            SlipPicture slip = Held(offline.Slip);
            Assert.Equal("NO CONNECTION/Saying it needs+the internet./", DuelWords.Of(slip));
            Assert.Equal("SayTheLine Main TRY AGAIN, SayNothing Plain BACK", DuelWords.PlatesOf(slip));
            Assert.Equal((SlipAct.SayNothing, true), (slip.WayBack, slip.KeepsItsLines));
            Assert.False(offline.LinesSlip.HasValue || sending.Slip.HasValue || Ended().Slip.HasValue || Ended().LinesSlip.HasValue);
            LinesSlipPicture asking = Held(sending.LinesSlip);
            Assert.Equal((Option.Some(DuelLine.ToughLot), "ONE MOMENT"), (asking.Sending, string.Join(' ', asking.AskingWords)));
            Assert.Equal(("free: SAY IT | -", "TOUGH/LOT | -"), (DuelWords.Of(sending.Lines), DuelWords.Of(Ended().Lines)));
        }

        [Fact]
        public void A_row_of_the_list_is_new_again_once_the_opponent_has_said_something()
        {
            DuelId duel = _server.PlaysRated(Rival, solves: false);
            _navigator.StartDuel();
            LotPlays.WinAtPar(InPlay());
            _navigator.LeaveTheTry();
            _navigator.LeaveDuels();
            Option<string> before = Duels().Results[0].Badge;
            _navigator.LeaveDuels();
            _server.Says(Rival, duel, DuelLine.Thanks);

            _navigator.ShowDuels();

            Assert.Equal((Option.None<string>(), Option.Some("NEW")), (before, Duels().Results[0].Badge));
        }

        [Fact]
        public void The_opponent_who_has_left_the_game_has_no_name_and_cannot_be_blocked()
        {
            _ = _server.PlaysRated(Rival, solves: false);
            _navigator.StartDuel();
            LotPlays.WinAtPar(InPlay());
            _navigator.LeaveTheTry();
            _server.DeletesTheirData(Rival);
            _navigator.LeaveDuels();
            _server.Now = Noon.AddMinutes(10);
            _navigator.LeaveDuels();
            _navigator.ShowDuels();
            _navigator.ShowDuel(Duels().Results[0].Duel);

            Assert.Equal("A REMOVED PLAYER NOT SOLVED", DuelWords.Of(Ended().Other));
            Assert.False(Ended().Block.HasValue);
        }

        /// <summary>Each page that asks for a duel keeps its plate down until the answer comes; the board has nothing else to show meanwhile.</summary>
        [Fact]
        public void While_the_server_is_asked_each_page_says_so()
        {
            _server.Line.HoldsAnswers = true;
            _navigator.StartDuel();
            Assert.Equal((true, "ONE MOMENT"), (Duels().IsAsking, Duels().AskingPlate));
            Assert.False(Duels().Slip.HasValue);

            _navigator.LeaveDuels();
            _navigator.ShowDuels();
            _navigator.PlayAFriend();
            _navigator.StartDuel();
            Assert.Equal((true, "ONE MOMENT"), (FriendStart().IsAsking, FriendStart().AskingPlate));

            _navigator.LeaveDuels();
            _navigator.EnterFriendCode();
            _navigator.PasteCode("ZZZZZZZZ");
            _navigator.StartDuel();
            Assert.Equal((true, "ONE MOMENT"), (Typing().IsAsking, Typing().AskingPlate));

            _navigator.LeaveDuels();
            _navigator.ShowRatingBoard();
            RatingBoardPicture board = RatingBoardPicture.Of(Assert.IsType<AppScreen.RatingBoard>(_navigator.Screen));
            Assert.Equal("ONE MOMENT", Assert.IsType<RatingBoardBodyPicture.Asking>(board.Body).Word);
            Assert.False(board.Slip.HasValue);
        }

        private static T Held<T>(Option<T> option)
            where T : class => option.TryGet(out T? value) ? value : throw new XunitException("Nothing is held.");

        /// <summary>The game of an owner who has the duels open and has never been on their page.</summary>
        private Navigator PlayerPastLevel20()
        {
            TestSave owner = TestSave.Start(new TestPlayer.Owner(TestForm.A)).WithLevelWon(new LevelNumber(20), StarRating.Three);
            return DuelNavigators.Started(_server, Option.Some(new MemoryDuelBooks()), new MemorySaves(owner), () => { });
        }

        private GameSession InPlay() => Held(_navigator.Screen.SessionInPlay);

        private DuelsPicture Duels() => DuelsPicture.Of(Assert.IsType<AppScreen.Duels>(_navigator.Screen));

        private FriendDuelPicture FriendStart() => FriendDuelPicture.Of(Assert.IsType<AppScreen.FriendDuel>(_navigator.Screen));

        private TypingCodePicture Typing() => TypingCodePicture.Of(Assert.IsType<AppScreen.TypingCode>(_navigator.Screen));

        private DuelEndedPicture Ended() => DuelEndedPicture.Of(Assert.IsType<AppScreen.DuelEnded>(_navigator.Screen));

        private (string Stamp, string Sentence) Refusal() => (Held(Typing().Stamp), Typing().Sentence);
    }
}
