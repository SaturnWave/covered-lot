using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Accounts;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Daily;
using CoveredLot.Core.Duels;
using CoveredLot.Core.Leagues;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Online;
using CoveredLot.Core.Session;
using CoveredLot.Core.Testing;
using CoveredLot.Core.Tests.Support;
using PuzzleCore;
using PuzzleCore.Jam;
using PuzzleCore.Records;
using SharedClient;
using Xunit;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The deletion of the player's online data as the game's screens meet it (Q115, NavigatorAccount), with the Daily Lot, the
    /// league and the duels over the module's own code in memory. The settings, which lie over the home screen, show the
    /// account's code and have it deleted; the league and the duels then begin anew, and the levels, the gold and the days the
    /// phone counts itself stay. The game asks the servers nothing more until the player goes to a page that needs them.
    /// </summary>
    public sealed class NavigatorAccountTests
    {
        private static readonly OwnerCode TestOwner = new(OwnerCode.Sha256Of("TESTOWNER2345678"));
        private static readonly PlayerCode Code = PlayerCode.Of("player-of-the-test");
        private static readonly DateTimeOffset Noon = new(2026, 12, 17, 12, 0, 0, TimeSpan.Zero);

        private readonly ModuleDailyServer _dailyServer = new(Noon);
        private readonly ModuleLeagueServer _leagueServer;
        private readonly ModuleDuelServer _duelServer = new(Noon, PoolBoards.Boards(6));
        private readonly ScriptedAccountServer _accountServer = new(new List<string>());
        private readonly CallGate _gate = new();

        private readonly MemorySaves _saves = new(TestSave.Start(new TestPlayer.Owner(TestForm.A)).WithLevelWon(new LevelNumber(20), StarRating.Three));
        private readonly MemoryDailyBooks _dailyBooks = new();
        private readonly MemoryLeagueBooks _leagueBooks = new();
        private readonly MemoryDuelBooks _duelBooks = new();
        private readonly MemoryAccountBooks _accountBooks = new();

        private Navigator _navigator;
        private int _changes;

        public NavigatorAccountTests()
        {
            _leagueServer = new ModuleLeagueServer(_dailyServer);
            _dailyServer.Pool("2026-12-17", PoolBoards.Board(1));
            _navigator = Started();
        }

        [Fact]
        public void The_account_shows_its_code_until_all_that_the_servers_held_is_deleted()
        {
            Option<PlayerCode> atFirst = _navigator.OnlineCode;
            PlayOnline();
            Option<PlayerCode> before = _navigator.OnlineCode;
            var answers = new List<bool>();

            _navigator.DeleteOnlineData(answers.Add);

            Assert.False(atFirst.HasValue);
            Assert.Equal(Option.Some(Code), before);
            Assert.Equal(new[] { true }, answers);
            Assert.False(_navigator.OnlineCode.HasValue);
            Assert.Equal(new[] { ScriptedAccountServer.Data, ScriptedAccountServer.Account }, _accountServer.Told);
        }

        [Fact]
        public void The_league_and_the_duels_begin_anew_on_home_s_tickets_and_the_days_the_gold_and_the_stars_stay()
        {
            PlayOnline();
            AppScreen.Home before = Assert.IsType<AppScreen.Home>(_navigator.Screen);
            int gold = _navigator.Gold.Value;
            _changes = 0;

            _navigator.DeleteOnlineData(_ => { });

            AppScreen.Home after = Assert.IsType<AppScreen.Home>(_navigator.Screen);
            Assert.IsType<LeagueInShort.Placed>(Value(before.LeagueInShort));
            Assert.IsType<LeagueInShort.NotTold>(Value(after.LeagueInShort));
            Assert.Equal((1, true), (Value(before.DuelTicket).Waiting.Count, Value(before.DuelTicket).Rating.HasValue));
            Assert.Equal((0, false, false), (Value(after.DuelTicket).Waiting.Count, Value(after.DuelTicket).Rating.HasValue, Value(after.DuelTicket).IsNew));
            Assert.Equal(1, Value(after.DailyTicket).Counts.Solved);
            Assert.IsType<DailyFigures.Deleted>(Assert.IsType<DailyStanding.Played>(Value(after.DailyTicket).Standing).Figures);
            Assert.Equal((30, 30), (gold, _navigator.Gold.Value));
            Assert.Equal(Option.Some(StarRating.Three), after.Stars.Of(new LevelNumber(20)));
            Assert.Equal(1, _changes);
        }

        [Fact]
        public void The_servers_hear_nothing_more_until_the_player_goes_to_a_page_that_needs_them()
        {
            PlayOnline();
            _navigator.DeleteOnlineData(_ => { });
            _dailyServer.Calls.Clear();
            _duelServer.Line.Calls.Clear();

            _navigator.ComesToTheFront();
            _navigator = Started();
            _navigator.ComesToTheFront();
            _navigator.ShowDaily();
            _navigator.LeaveDaily();
            AppScreen told = _navigator.Screen;
            _navigator.StayOutOfLeague();
            string[] unasked = _dailyServer.Calls.Concat(_duelServer.Line.Calls).ToArray();
            _navigator.ShowDuels();

            Assert.Empty(unasked);
            Assert.IsType<AppScreen.LeagueIntro>(told);
            Assert.Equal(new[] { "GetDuels" }, _duelServer.Line.Calls);
        }

        [Fact]
        public void A_deletion_that_had_no_answer_says_so_and_leaves_the_tickets_as_they_were()
        {
            PlayOnline();
            AppScreen before = _navigator.Screen;
            _accountServer.Unanswered.Add(ScriptedAccountServer.Data);
            var answers = new List<bool>();

            _navigator.DeleteOnlineData(answers.Add);

            Assert.Equal(new[] { false }, answers);
            Assert.Same(before, _navigator.Screen);
            Assert.Equal(Option.Some(Code), _navigator.OnlineCode);
        }

        [Fact]
        public void While_the_deletion_is_on_its_way_the_game_says_so()
        {
            PlayOnline();
            _accountServer.HoldsAnswers = true;

            _navigator.DeleteOnlineData(_ => { });
            bool isOnItsWay = _navigator.IsDeletingOnlineData;
            _accountServer.LetOneAnswerCome();
            _accountServer.LetOneAnswerCome();

            Assert.True(isOnItsWay);
            Assert.False(_navigator.IsDeletingOnlineData);
        }

        [Fact]
        public void From_the_owner_s_level_list_the_deletion_leaves_the_list_where_it_is()
        {
            PlayOnline();
            _navigator.ShowLevelList();
            AppScreen list = _navigator.Screen;

            _navigator.DeleteOnlineData(_ => { });

            Assert.IsType<AppScreen.LevelList>(list);
            Assert.Same(list, _navigator.Screen);
            Assert.False(_navigator.OnlineCode.HasValue);
        }

        [Fact]
        public void A_navigator_without_an_account_has_nothing_to_delete()
        {
            var navigator = new Navigator(new RecordingCatalogues().Load(ShippedPack.FormA));
            var answers = new List<bool>();

            navigator.DeleteOnlineData(answers.Add);

            Assert.False(navigator.OnlineCode.HasValue || navigator.IsDeletingOnlineData);
            Assert.Empty(answers);
        }

        /// <summary>From home and back to it: the player wins today's lot, is in the league, and has a duel's result waiting for a rival.</summary>
        private void PlayOnline()
        {
            _navigator.ShowDaily();
            _navigator.PlayDaily();
            LotPlays.WinAtPar(SessionInPlay());
            _navigator.LeaveTheTry();
            _navigator.ShowLeague();
            _navigator.JoinLeague();
            _navigator.LeaveLeague();
            _navigator.LeaveDaily();
            _navigator.ShowDuels();
            _navigator.StartDuel();
            LotPlays.WinAtPar(SessionInPlay());
            _navigator.LeaveTheTry();
            _navigator.LeaveDuels();
            _navigator.LeaveDuels();
            Assert.IsType<AppScreen.Home>(_navigator.Screen);
        }

        /// <summary>The game as it starts on the phone. Its first call signs the player in, as on the phone.</summary>
        private Navigator Started()
        {
            var account = new AccountDesk(_accountBooks, _accountServer, _gate);
            Func<UtcInstant> now = () => new UtcInstant(_dailyServer.Now.ToUnixTimeSeconds());
            var daily = new DailyDesk(_dailyBooks, new SigningIn(_dailyServer, account), now, new ManualClock(0));
            return new Navigator(
                _saves,
                new RecordingCatalogues().Load,
                TestOwner,
                new ManualClock(0),
                new RecordingAttemptLog(),
                new RecordingOfferBook(),
                new LaterAnalyst(),
                Desks.None.With(daily).With(new LeagueDesk(_leagueBooks, _leagueServer, daily)).With(DuelNavigators.DeskOver(_duelServer, _duelBooks)).With(account))
            {
                ScreenUpdated = () => _changes++,
            };
        }

        private GameSession SessionInPlay() =>
            _navigator.Screen.SessionInPlay.TryGet(out GameSession? session) ? session : throw new XunitException("No lot is in play.");

        private static T Value<T>(Option<T> option)
            where T : class => option.TryGet(out T? value) ? value : throw new XunitException("The home screen shows none.");

        /// <summary>The Daily Lot's server, whose calls sign the player in to their account first.</summary>
        private sealed class SigningIn : IDailyServer
        {
            private readonly ModuleDailyServer _server;
            private readonly AccountDesk _account;

            public SigningIn(ModuleDailyServer server, AccountDesk account)
            {
                _server = server;
                _account = account;
            }

            public void GetDaily(Action<Option<DailyAnswer>> answered)
            {
                _account.SignedIn(Code);
                _server.GetDaily(answered);
            }

            public void SubmitDaily(ActionRecord<Exit> record, Action<Option<DailyRecordAnswer>> answered)
            {
                _account.SignedIn(Code);
                _server.SubmitDaily(record, answered);
            }
        }
    }
}
