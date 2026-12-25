using System;
using System.Collections.Generic;
using System.Globalization;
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
    /// phone counts itself stay. The game asks the servers nothing more until the player goes to a page that needs them. For an
    /// account that was deleted outside the game, the same begins at home, as soon as the game starts or comes back, or once the
    /// player is home again. None is made for the player but by a step of theirs that needs one: PLAY on the Daily Lot's page,
    /// the way to the duels, and their yes to the league.
    /// </summary>
    public sealed class NavigatorAccountTests
    {
        private static readonly OwnerCode TestOwner = new(OwnerCode.Sha256Of("TESTOWNER2345678"));
        private static readonly PlayerCode Code = PlayerCode.Of("player-1");
        private static readonly DateTimeOffset Noon = new(2026, 12, 17, 12, 0, 0, TimeSpan.Zero);

        private readonly ModuleDailyServer _dailyServer = new(Noon);
        private readonly ModuleLeagueServer _leagueServer;
        private readonly ModuleDuelServer _duelServer = new(Noon, PoolBoards.Boards(6));
        private readonly ScriptedAccountServer _accountServer = new(new List<string>());
        private readonly CallGate _gate = new();
        private readonly PhonesSession _session = new();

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
        public void Deleted_outside_the_game_the_account_is_found_gone_at_home_and_none_is_made_until_the_player_plays_online_again()
        {
            LeaveARecordUnsent();
            _session.IsOfNoAccount();

            _navigator = Started();
            _navigator.ComesToTheFront();
            AppScreen.Home home = Assert.IsType<AppScreen.Home>(_navigator.Screen);
            Option<PlayerCode> atHome = _navigator.OnlineCode;
            int accounts = _session.AccountsMade;
            _dailyServer.Now = Noon.AddDays(1);
            _dailyServer.Pool("2026-12-18", PoolBoards.Board(2));
            _navigator.ShowDaily();
            _navigator.PlayDaily();

            Assert.False(atHome.HasValue);
            Assert.Equal(1, accounts);
            Assert.IsType<DailyFigures.Deleted>(Assert.IsType<DailyStanding.Played>(Value(home.DailyTicket).Standing).Figures);
            Assert.Equal(2, _session.AccountsMade);
            Assert.Equal(Option.Some(PlayerCode.Of("player-2")), _navigator.OnlineCode);
        }

        [Fact]
        public void Away_from_home_an_account_deleted_outside_the_game_is_left_until_the_player_is_home_and_none_is_made()
        {
            LeaveARecordUnsent();
            _session.IsOfNoAccount();
            _navigator = Started();
            _navigator.ShowLevelList();
            AppScreen list = _navigator.Screen;

            _navigator.ComesToTheFront();
            Option<PlayerCode> away = _navigator.OnlineCode;
            AppScreen afterwards = _navigator.Screen;
            _navigator.ShowHome();

            Assert.IsType<AppScreen.LevelList>(list);
            Assert.Same(list, afterwards);
            Assert.Equal(Option.Some(Code), away);
            Assert.False(_navigator.OnlineCode.HasValue);
            Assert.Equal(1, _session.AccountsMade);
        }

        [Fact]
        public void Deleted_outside_the_game_it_is_found_gone_at_the_next_start_though_nothing_waits_to_be_sent()
        {
            PlayOnline();
            LeagueInShort before = Value(Assert.IsType<AppScreen.Home>(_navigator.Screen).LeagueInShort);
            _session.IsOfNoAccount();

            _navigator = Started();
            _navigator.ComesToTheFront();

            AppScreen.Home home = Assert.IsType<AppScreen.Home>(_navigator.Screen);
            Assert.IsType<LeagueInShort.Placed>(before);
            Assert.IsType<LeagueInShort.NotTold>(Value(home.LeagueInShort));
            Assert.False(Value(home.DuelTicket).Rating.HasValue);
            Assert.False(_navigator.OnlineCode.HasValue);
            Assert.Equal(1, _session.AccountsMade);
        }

        /// <summary>What the phone keeps of the account that is gone would else go on under the new one.</summary>
        [Fact]
        public void Deleted_while_the_game_runs_no_press_makes_another_before_the_phone_has_begun_anew_at_home()
        {
            PlayOnline();
            _dailyServer.Now = Noon.AddDays(1);
            _dailyServer.Pool("2026-12-18", PoolBoards.Board(2));
            _navigator.ComesToTheFront();
            _navigator.ShowDaily();
            _session.IsOfNoAccount();

            _navigator.PlayDaily();
            AppScreen.Daily unanswered = Assert.IsType<AppScreen.Daily>(_navigator.Screen);
            int madeByThePress = _session.AccountsMade - 1;
            _navigator.CloseDailyNotice();
            _navigator.LeaveDaily();
            LeagueInShort atHome = Value(Assert.IsType<AppScreen.Home>(_navigator.Screen).LeagueInShort);
            Option<PlayerCode> codeAtHome = _navigator.OnlineCode;
            _navigator.ShowDaily();
            _navigator.PlayDaily();

            Assert.Equal(DailyNotice.NoConnection, unanswered.Notice);
            Assert.Equal(0, madeByThePress);
            Assert.IsType<LeagueInShort.NotTold>(atHome);
            Assert.False(codeAtHome.HasValue);
            Assert.IsType<AppScreen.PlayingDaily>(_navigator.Screen);
            Assert.Equal(2, _session.AccountsMade);
        }

        /// <summary>Such a phone has its days from Android's backup, today's try among them, and no account (docs/backup.md).</summary>
        [Fact]
        public void On_a_new_phone_the_Daily_Lot_s_page_alone_makes_no_account()
        {
            _navigator.ShowDaily();
            _navigator.PlayDaily();
            LotPlays.WinAtPar(SessionInPlay());
            _navigator.LeaveTheTry();
            _accountBooks.Written.Clear();
            _session.IsOfNoAccount();
            _navigator = Started();
            _dailyServer.Calls.Clear();

            _navigator.ComesToTheFront();
            _navigator.ShowDaily();
            DailyStanding shown = Assert.IsType<AppScreen.Daily>(_navigator.Screen).Page.Standing;

            Assert.IsType<DailyStanding.Played>(shown);
            Assert.Empty(_dailyServer.Calls);
            Assert.Equal(1, _session.AccountsMade);
            Assert.False(_navigator.OnlineCode.HasValue);
        }

        /// <summary>The figures of a day that the server has counted come anew each time.</summary>
        [Fact]
        public void What_the_Daily_Lot_s_page_asks_as_it_opens_no_step_of_the_player_s_asked_for()
        {
            PlayOnline();
            (List<string> asked, List<string> unasked) = CallsFromNowOn();

            _navigator.ShowDaily();

            Assert.Equal(new[] { ModuleDailyServer.Look }, unasked);
            Assert.Empty(asked);
        }

        [Fact]
        public void What_the_league_s_open_page_asks_as_the_player_comes_back_no_step_of_theirs_asked_for()
        {
            PlayOnline();
            _navigator.ShowDaily();
            _navigator.ShowLeague();
            Assert.IsType<AppScreen.League>(_navigator.Screen);
            _navigator.GoesToTheBackground();
            (List<string> asked, List<string> unasked) = CallsFromNowOn();

            _navigator.ComesToTheFront();

            Assert.Contains("GetLeague", unasked);
            Assert.Empty(asked);
        }

        [Fact]
        public void What_the_duels_open_page_asks_as_the_player_comes_back_no_step_of_theirs_asked_for()
        {
            PlayOnline();
            _navigator.ShowDuels();
            _navigator.GoesToTheBackground();
            (List<string> asked, List<string> unasked) = CallsFromNowOn();

            _navigator.ComesToTheFront();

            Assert.Contains("GetDuels", unasked);
            Assert.Empty(asked);
        }

        [Fact]
        public void What_the_league_and_the_duels_send_as_the_game_starts_no_step_of_the_player_s_asked_for()
        {
            PlayOnline();
            _dailyServer.IsOffline = true;
            _navigator.SwitchLeague(LeagueSwitch.Off);
            _dailyServer.IsOffline = false;
            (List<string> asked, List<string> unasked) = CallsFromNowOn();

            _navigator = Started();
            _navigator.ComesToTheFront();
            string[] askedAtTheStart = asked.ToArray();
            _navigator.ShowDuels();

            Assert.Empty(askedAtTheStart);
            Assert.Equal(new[] { "LeaveLeague", "GetDuels" }, unasked);
            Assert.Equal(new[] { "GetDuels" }, asked);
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

        /// <summary>The functions called from now on: those a step of the player's asks for, and those the game calls by itself.</summary>
        private (List<string> Asked, List<string> Unasked) CallsFromNowOn()
        {
            var asked = new List<string>();
            var unasked = new List<string>();
            Action<string> goesOut = function => (_gate.IsUnasked ? unasked : asked).Add(function);
            _dailyServer.Line.CallGoesOut = goesOut;
            _duelServer.Line.CallGoesOut = goesOut;
            return (asked, unasked);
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

        /// <summary>From home and back to it: the player wins today's lot with no connection, so that its record waits. Then there is one again.</summary>
        private void LeaveARecordUnsent()
        {
            _navigator.ShowDaily();
            _navigator.PlayDaily();
            _dailyServer.IsOffline = true;
            LotPlays.WinAtPar(SessionInPlay());
            _navigator.LeaveTheTry();
            _navigator.ShowLeague();
            _navigator.JoinLeague();
            _navigator.LeaveLeague();
            _navigator.LeaveDaily();
            _dailyServer.IsOffline = false;
            Assert.IsType<AppScreen.Home>(_navigator.Screen);
            Assert.Equal(Option.Some(Code), _navigator.OnlineCode);
        }

        /// <summary>The game as it starts on the phone. Its first call signs the player in, as on the phone.</summary>
        private Navigator Started()
        {
            var account = new AccountDesk(_accountBooks, _accountServer, _gate);
            _accountServer.SigningIn = () => SignsInAsTheGameStarts(account);
            Func<UtcInstant> now = () => new UtcInstant(_dailyServer.Now.ToUnixTimeSeconds());
            var daily = new DailyDesk(_dailyBooks, new SigningIn(_dailyServer, account, _gate, _session), now, new ManualClock(0));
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

        private void SignsInAsTheGameStarts(AccountDesk account)
        {
            if (_gate.LetsOut())
            {
                _ = _session.SignsIn(account, _gate);
                _gate.CameBack();
            }
        }

        private GameSession SessionInPlay() =>
            _navigator.Screen.SessionInPlay.TryGet(out GameSession? session) ? session : throw new XunitException("No lot is in play.");

        private static T Value<T>(Option<T> option)
            where T : class => option.TryGet(out T? value) ? value : throw new XunitException("The home screen shows none.");

        /// <summary>The session that the phone keeps of the player's account, over the game's starts.</summary>
        private sealed class PhonesSession
        {
            /// <summary>Whether the session leads to an account.</summary>
            private bool _hasAccount;

            /// <summary>How many accounts were made for the phone's player, one after the other.</summary>
            public int AccountsMade { get; private set; }

            public PlayerCode Code => PlayerCode.Of("player-" + AccountsMade.ToString(CultureInfo.InvariantCulture));

            /// <summary>The account was deleted outside the game.</summary>
            public void IsOfNoAccount() => _hasAccount = false;

            /// <summary>
            /// Signs the player in for a call, as InstallationPlayer has it: with no account, a step of the player's on a phone that
            /// knows of none makes one, and any other call goes no further. Returns whether they are signed in.
            /// </summary>
            public bool SignsIn(AccountDesk account, CallGate gate)
            {
                if (!_hasAccount && (gate.IsUnasked || account.Code.HasValue))
                {
                    account.FoundNone();
                    return false;
                }

                if (!_hasAccount)
                {
                    AccountsMade++;
                    _hasAccount = true;
                }

                account.SignedIn(Code);
                return true;
            }
        }

        /// <summary>
        /// The Daily Lot's server, whose calls go out by the gate and sign the player in to their account first
        /// (<see cref="PhonesSession.SignsIn"/>).
        /// </summary>
        private sealed class SigningIn : IDailyServer
        {
            private readonly ModuleDailyServer _server;
            private readonly AccountDesk _account;
            private readonly CallGate _gate;
            private readonly PhonesSession _session;

            public SigningIn(ModuleDailyServer server, AccountDesk account, CallGate gate, PhonesSession session)
            {
                _server = server;
                _account = account;
                _gate = gate;
                _session = session;
            }

            public void GetDaily(Action<Option<DailyAnswer>> answered) => Call(_server.GetDaily, answered);

            public void LookAtDaily(Action<Option<DailyAnswer>> answered) => Call(_server.LookAtDaily, answered);

            public void SubmitDaily(ActionRecord<Exit> record, Action<Option<DailyRecordAnswer>> answered) =>
                Call(back => _server.SubmitDaily(record, back), answered);

            private void Call<T>(Action<Action<Option<T>>> call, Action<Option<T>> answered)
            {
                if (!_gate.LetsOut())
                {
                    answered(Option.None<T>());
                }
                else if (_session.SignsIn(_account, _gate))
                {
                    call(answer => ComesBack(answer, answered));
                }
                else
                {
                    ComesBack(Option.None<T>(), answered);
                }
            }

            private void ComesBack<T>(Option<T> answer, Action<Option<T>> answered)
            {
                answered(answer);
                _gate.CameBack();
            }
        }
    }
}
