using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Duels;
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
    /// The way to a duel's replays (NavigatorDuels), against the module's own code in memory. The page of a duel that is over
    /// leads to the player's own try and to the opponent's, as long as each was sent and is kept, and the way back leads to
    /// that page. The server is asked once for both, and not at all for the duel the player's own try has just ended.
    /// </summary>
    public sealed class NavigatorReplayTests
    {
        private const string Rival = "a-rival-of-the-test";

        private static readonly DateTimeOffset Noon = new(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);

        private readonly ModuleDuelServer _server = new(Noon, PoolBoards.Boards(6));
        private readonly MemoryDuelBooks _books = new();
        private readonly MemorySaves _saves =
            new(TestSave.Start(new TestPlayer.Owner(TestForm.A)).WithLevelWon(new LevelNumber(20), StarRating.Three));

        private Navigator _navigator;
        private int _changes;

        public NavigatorReplayTests() => _navigator = Started();

        private List<string> Calls => _server.Line.Calls;

        [Fact]
        public void Both_tries_of_the_duel_the_player_has_just_ended_are_watched_with_no_call()
        {
            EndADuel(rivalSolves: false);
            AppScreen.DuelEnded page = Ended();
            Calls.Clear();

            _navigator.Watch(DuelSide.Theirs);
            Watching theirs = WatchedNow();
            _navigator.LeaveDuels();
            Assert.Same(page, _navigator.Screen);
            _navigator.Watch(DuelSide.Mine);
            Watching mine = WatchedNow();

            Assert.Empty(Calls);
            Assert.IsType<Outcome.Failed>(OutcomeOf(theirs));
            Assert.IsType<Outcome.Won>(OutcomeOf(mine));
            Assert.Equal(LotPlays.ParPathOf(mine.Try.Entry.Level).Select(exit => exit.Piece), mine.Try.Order);
        }

        [Fact]
        public void After_the_game_has_started_again_the_server_is_asked_once_for_both()
        {
            EndADuel(rivalSolves: true);
            DuelId duel = Ended().Duel;
            StartAgainOn(duel);

            _navigator.Watch(DuelSide.Mine);
            Watching mine = WatchedNow();
            _navigator.LeaveDuels();
            _navigator.Watch(DuelSide.Theirs);

            Assert.IsType<Outcome.Won>(OutcomeOf(mine));
            Assert.IsType<Outcome.Won>(OutcomeOf(WatchedNow()));
            Assert.Equal(new[] { "GetDuel" }, Calls);
        }

        [Fact]
        public void The_tries_of_another_duel_take_the_place_of_the_last_one_s()
        {
            EndADuel(rivalSolves: true);
            DuelId first = Ended().Duel;
            _navigator.LeaveDuels();
            _server.Now += TimeSpan.FromHours(25);
            EndADuel(rivalSolves: false);
            DuelId second = Ended().Duel;
            _navigator.LeaveDuels();
            Calls.Clear();

            Watching ofTheFirst = WatchTheirs(first);
            Watching ofTheSecond = WatchTheirs(second);

            Assert.IsType<Outcome.Won>(OutcomeOf(ofTheFirst));
            Assert.IsType<Outcome.Failed>(OutcomeOf(ofTheSecond));
            Assert.Equal(2, Calls.Count(call => call == "GetDuel"));
        }

        [Fact]
        public void While_the_tries_are_on_their_way_the_page_says_so_and_the_way_back_is_open()
        {
            EndADuel(rivalSolves: true);
            StartAgainOn(Ended().Duel);
            AppScreen.DuelEnded page = Ended();
            _server.Line.HoldsAnswers = true;

            _navigator.Watch(DuelSide.Theirs);
            AppScreen asking = _navigator.Screen;
            _navigator.Watch(DuelSide.Mine);
            _navigator.AskForTheReplayAgain();
            Assert.Same(asking, _navigator.Screen);
            Assert.IsType<ReplayState.Asked>(ReplayNow().State);
            Assert.Equal("ONE MOMENT", Assert.IsType<ReplayBodyPicture.Asking>(ReplayPicture.Of(ReplayNow()).Body).Word);
            _navigator.LeaveDuels();
            _changes = 0;
            _server.Line.LetOneAnswerCome();

            Assert.Same(page, _navigator.Screen);
            Assert.Equal(0, _changes);
            _navigator.Watch(DuelSide.Theirs);
            Assert.IsType<ReplayState.Given>(ReplayNow().State);
            Assert.Equal(new[] { "GetDuel" }, Calls);
        }

        [Fact]
        public void The_try_begins_with_the_answer()
        {
            EndADuel(rivalSolves: true);
            StartAgainOn(Ended().Duel);
            _server.Line.HoldsAnswers = true;
            _navigator.Watch(DuelSide.Theirs);
            _changes = 0;

            _server.Line.LetOneAnswerCome();

            Assert.Equal((true, 0), (WatchedNow().IsPlaying, WatchedNow().Step));
            Assert.Equal(1, _changes);
        }

        [Fact]
        public void A_try_that_had_no_answer_is_asked_for_once_more_from_its_page()
        {
            EndADuel(rivalSolves: true);
            StartAgainOn(Ended().Duel);
            _server.Line.IsOffline = true;

            _navigator.Watch(DuelSide.Theirs);
            ReplayState offline = ReplayNow().State;
            _server.Line.IsOffline = false;
            _navigator.AskForTheReplayAgain();

            Assert.IsType<ReplayState.NoAnswer>(offline);
            Assert.Equal(DuelSide.Theirs, ReplayNow().Side);
            Assert.IsType<ReplayState.Given>(ReplayNow().State);
        }

        [Fact]
        public void A_rival_who_has_just_left_the_game_leaves_no_try_to_watch_but_the_player_s_own()
        {
            EndADuel(rivalSolves: true);
            StartAgainOn(Ended().Duel);
            _server.DeletesTheirData(Rival);

            _navigator.Watch(DuelSide.Theirs);
            ReplayState theirs = ReplayNow().State;
            _navigator.AskForTheReplayAgain();
            Assert.Same(theirs, ReplayNow().State);
            _navigator.LeaveDuels();
            _navigator.Watch(DuelSide.Mine);

            Assert.IsType<ReplayState.Gone>(theirs);
            Assert.IsType<ReplayState.Given>(ReplayNow().State);
        }

        [Fact]
        public void A_rival_who_did_not_send_their_try_has_none_to_watch()
        {
            _navigator.ShowDuels();
            _navigator.StartDuel();
            LotPlays.WinAtPar(InPlay());
            _navigator.LeaveTheTry();
            DuelId duel = Ended().Duel;
            _server.Opens(Rival);
            _server.Now += TimeSpan.FromHours(25);
            StartAgainOn(duel);

            Assert.Equal((true, false), WhatCanBeWatched());
            _navigator.Watch(DuelSide.Theirs);
            Assert.Equal(duel, Ended().Duel);
            _navigator.Watch(DuelSide.Mine);
            Assert.IsType<Outcome.Won>(OutcomeOf(WatchedNow()));
        }

        [Fact]
        public void A_player_who_did_not_send_their_try_can_watch_the_rival_s()
        {
            DuelId duel = _server.PlaysRated(Rival, solves: true);
            _navigator.ShowDuels();
            _navigator.StartDuel();
            _navigator.LeaveTheTry();
            _server.Now += TimeSpan.FromHours(25);
            StartAgainOn(duel);

            Assert.Equal((false, true), WhatCanBeWatched());
            _navigator.Watch(DuelSide.Mine);
            Assert.Equal(duel, Ended().Duel);
            _navigator.Watch(DuelSide.Theirs);
            Assert.IsType<Outcome.Won>(OutcomeOf(WatchedNow()));
        }

        [Fact]
        public void The_own_try_of_a_duel_nobody_took_can_be_watched()
        {
            _navigator.ShowDuels();
            _navigator.StartDuel();
            LotPlays.WinAtPar(InPlay());
            _navigator.LeaveTheTry();
            Assert.False(Ended().Standing is DuelStanding.Over);
            DuelId duel = Ended().Duel;
            _navigator.Watch(DuelSide.Mine);
            Assert.Equal(duel, Ended().Duel);
            _server.Now += TimeSpan.FromDays(7);
            StartAgainOn(duel);

            Assert.Equal((true, false), WhatCanBeWatched());
            _navigator.Watch(DuelSide.Mine);
            Assert.IsType<Outcome.Won>(OutcomeOf(WatchedNow()));
        }

        /// <summary>The server's cleanup deletes the duel at the same moment, and the page's sentence says the same days.</summary>
        [Fact]
        public void A_try_can_be_watched_for_30_days_and_no_longer()
        {
            Assert.Contains(" " + DuelRules.ReplayDays.ToString(CultureInfo.InvariantCulture) + " days.", Copy.ReplaysStay, StringComparison.Ordinal);
            EndADuel(rivalSolves: true);
            DuelId duel = Ended().Duel;
            _server.Now = Noon + TimeSpan.FromDays(30) - TimeSpan.FromSeconds(1);
            StartAgainOn(duel);
            Assert.Equal((true, true), WhatCanBeWatched());
            _navigator.Watch(DuelSide.Theirs);
            Assert.IsType<ReplayState.Given>(ReplayNow().State);

            _server.Now = Noon + TimeSpan.FromDays(30);
            _server.CleansUp();
            StartAgainOn(duel);

            Assert.Equal((false, false), WhatCanBeWatched());
            _navigator.Watch(DuelSide.Theirs);
            Assert.Equal(duel, Ended().Duel);
        }

        [Fact]
        public void While_the_page_asks_or_says_something_no_try_is_watched()
        {
            EndADuel(rivalSolves: true);
            Calls.Clear();
            _navigator.AskToBlock();
            AppScreen asks = _navigator.Screen;
            _navigator.Watch(DuelSide.Theirs);
            Assert.Same(asks, _navigator.Screen);
            _navigator.KeepOpponent();
            _server.Line.IsOffline = true;
            _navigator.StartDuel();
            AppScreen offline = _navigator.Screen;
            _navigator.Watch(DuelSide.Theirs);

            Assert.Same(offline, _navigator.Screen);
            Assert.Equal(DuelNotice.NoConnection, Ended().Notice);
        }

        [Fact]
        public void The_try_of_an_opponent_who_is_blocked_can_still_be_watched()
        {
            EndADuel(rivalSolves: true);
            _navigator.AskToBlock();
            _navigator.BlockOpponent();

            _navigator.Watch(DuelSide.Theirs);
            Assert.IsType<ReplayState.Given>(ReplayNow().State);
            _navigator.LeaveDuels();

            Assert.True(Assert.IsType<DuelResult.Played>(Assert.IsType<DuelStanding.Over>(Ended().Standing).Result).Talk.IsBlocked);
        }

        [Fact]
        public void On_a_replay_s_page_nothing_else_of_the_duels_can_be_pressed()
        {
            EndADuel(rivalSolves: true);
            _navigator.Watch(DuelSide.Mine);
            AppScreen watching = _navigator.Screen;

            _navigator.StartDuel();
            _navigator.CloseDuelNotice();
            _navigator.EnterFriendCode();
            _navigator.PlayAFriend();
            _navigator.ShowRatingBoard();
            _navigator.AskToBlock();
            _navigator.Watch(DuelSide.Theirs);

            Assert.Same(watching, _navigator.Screen);
            Assert.False(_navigator.CanBlock);
        }

        /// <summary>A rival's whole try and the player's own, which solves the lot at par and ends the duel: its page shows.</summary>
        private void EndADuel(bool rivalSolves)
        {
            _ = _server.PlaysRated(Rival, rivalSolves);
            if (_navigator.Screen is AppScreen.Home)
            {
                _navigator.ShowDuels();
            }

            _navigator.StartDuel();
            LotPlays.WinAtPar(InPlay());
            _navigator.LeaveTheTry();
        }

        /// <summary>The game starts again, and the player goes to the page of the duel. The calls until then are not counted.</summary>
        private void StartAgainOn(DuelId duel)
        {
            _navigator = Started();
            _navigator.ShowDuels();
            _navigator.ShowDuel(duel);
            Calls.Clear();
        }

        /// <summary>From the duels' page, watches the opponent's try of the duel, and goes back there.</summary>
        private Watching WatchTheirs(DuelId duel)
        {
            _navigator.ShowDuel(duel);
            _navigator.Watch(DuelSide.Theirs);
            Watching watched = WatchedNow();
            _navigator.LeaveDuels();
            _navigator.LeaveDuels();
            return watched;
        }

        /// <summary>How the try ends that is watched to its last piece.</summary>
        private static Outcome OutcomeOf(Watching watching)
        {
            while (watching.StepOn().HasValue)
            {
            }

            return watching.Session.Outcome;
        }

        private (bool Mine, bool Theirs) WhatCanBeWatched()
        {
            DuelStanding.Over over = Assert.IsType<DuelStanding.Over>(Ended().Standing);
            return (over.CanWatch(DuelSide.Mine), over.CanWatch(DuelSide.Theirs));
        }

        private AppScreen.DuelEnded Ended() => Assert.IsType<AppScreen.DuelEnded>(_navigator.Screen);

        private AppScreen.Replay ReplayNow() => Assert.IsType<AppScreen.Replay>(_navigator.Screen);

        private Watching WatchedNow() => Assert.IsType<ReplayState.Given>(ReplayNow().State).Watching;

        private GameSession InPlay() =>
            _navigator.Screen.SessionInPlay.TryGet(out GameSession? session) ? session : throw new XunitException("No try is in play.");

        private Navigator Started() => DuelNavigators.Started(_server, Option.Some(_books), _saves, () => _changes++);
    }
}
