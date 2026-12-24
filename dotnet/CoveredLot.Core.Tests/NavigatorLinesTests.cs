using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Duels;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Online;
using CoveredLot.Core.Session;
using CoveredLot.Core.Testing;
using CoveredLot.Core.Tests.Support;
using PuzzleCore;
using Xunit;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The ready-made lines on a duel's page (NavigatorLines, Q232), against the module's own code in memory. The page of a duel
    /// that both have played offers them until the player has said one, which takes one press, stands there from then on and
    /// reaches the opponent. The opponent's comes with the list of the duels, is new there until the duel's own page has shown
    /// it, and goes when the player blocks them. The settings' switch takes both away.
    /// </summary>
    public sealed class NavigatorLinesTests
    {
        private const string Rival = "a-rival-of-the-test";

        private static readonly DateTimeOffset Noon = new(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);

        private readonly ModuleDuelServer _server = new(Noon, PoolBoards.Boards(6));
        private readonly MemoryDuelBooks _books = new();
        private readonly MemorySaves _saves =
            new(TestSave.Start(new TestPlayer.Owner(TestForm.A)).WithLevelWon(new LevelNumber(20), StarRating.Three));

        private readonly Navigator _navigator;
        private int _changes;

        public NavigatorLinesTests() => _navigator = Started();

        private List<string> Calls => _server.Line.Calls;

        [Fact]
        public void A_line_is_said_with_one_press_and_stands_on_the_duel_s_page_from_then_on()
        {
            DuelId duel = EndADuel();
            Calls.Clear();

            _navigator.ChooseALine();
            Assert.IsType<LineStep.Choosing>(StepNow());
            _navigator.SayLine(DuelLine.GoodDuel);

            Assert.Equal(new[] { "SayLine" }, Calls);
            Assert.True(Ended().HasNothingOver);
            Assert.Equal((Option.Some(DuelLine.GoodDuel), Option.None<DuelLine>()), LinesNow());
            Assert.Equal(Option.Some(DuelLine.GoodDuel), _server.HeardBy(Rival, duel));
            Navigator startedAgain = Started();
            startedAgain.ShowDuels();
            startedAgain.ShowDuel(duel);
            Assert.Equal((Option.Some(DuelLine.GoodDuel), Option.None<DuelLine>()), LinesOn(startedAgain));
        }

        [Fact]
        public void Only_a_line_the_page_offers_is_said_and_only_one()
        {
            _ = EndADuel();
            Calls.Clear();
            AppScreen before = _navigator.Screen;

            _navigator.SayLine(DuelLine.Thanks);
            _navigator.SayTheLineAgain();
            _navigator.SayNothing();
            Assert.Same(before, _navigator.Screen);
            _navigator.ChooseALine();
            _navigator.SayTheLineAgain();
            Assert.Empty(Calls);
            _navigator.SayLine(DuelLine.AgainSoon);
            AppScreen said = _navigator.Screen;
            _navigator.ChooseALine();
            _navigator.SayLine(DuelLine.Thanks);

            Assert.Same(said, _navigator.Screen);
            Assert.Equal(new[] { "SayLine" }, Calls);
            Assert.Equal(Option.Some(DuelLine.AgainSoon), LinesNow().Mine);
        }

        [Fact]
        public void The_player_can_say_nothing_after_all_by_the_slip_s_plate_or_by_Back()
        {
            _ = EndADuel();
            Calls.Clear();

            _navigator.ChooseALine();
            _navigator.SayNothing();
            bool put = Ended().HasNothingOver;
            _navigator.ChooseALine();
            _navigator.LeaveDuels();
            bool back = Ended().HasNothingOver;
            _navigator.LeaveDuels();

            Assert.True(put && back);
            Assert.IsType<AppScreen.Duels>(_navigator.Screen);
            Assert.DoesNotContain("SayLine", Calls);
        }

        [Fact]
        public void A_line_that_had_no_answer_can_be_tried_again_and_while_it_is_on_its_way_the_page_takes_no_other_step()
        {
            _ = EndADuel();
            _server.Line.IsOffline = true;
            Choose(DuelLine.ToughLot);
            Assert.Equal(DuelLine.ToughLot, Assert.IsType<LineStep.NoConnection>(StepNow()).Line);
            _server.Line.IsOffline = false;
            _server.Line.HoldsAnswers = true;
            Calls.Clear();
            _changes = 0;

            _navigator.SayTheLineAgain();
            AppScreen sending = _navigator.Screen;
            _navigator.SayTheLineAgain();
            _navigator.SayLine(DuelLine.Thanks);
            _navigator.SayNothing();
            _navigator.ChooseALine();
            _navigator.AskToBlock();
            _navigator.Watch(DuelSide.Mine);

            Assert.Same(sending, _navigator.Screen);
            Assert.Equal(DuelLine.ToughLot, Assert.IsType<LineStep.Sending>(StepNow()).Line);
            _server.Line.LetOneAnswerCome();
            Assert.Equal(new[] { "SayLine" }, Calls);
            Assert.Equal((Option.Some(DuelLine.ToughLot), 1), (LinesNow().Mine, _changes));
        }

        [Fact]
        public void After_a_line_that_had_no_answer_the_player_can_leave_it_at_that()
        {
            _ = EndADuel();
            _server.Line.IsOffline = true;
            Choose(DuelLine.ToughLot);

            _navigator.SayNothing();

            Assert.True(Ended().HasNothingOver);
            Assert.Equal((Option.None<DuelLine>(), Option.None<DuelLine>()), LinesNow());
        }

        [Fact]
        public void A_line_whose_answer_was_lost_is_the_one_that_stands_whatever_the_player_presses_next()
        {
            DuelId duel = EndADuel();
            _server.Line.LosesAnswers = true;
            Choose(DuelLine.GoodDuel);
            _server.Line.LosesAnswers = false;
            _navigator.SayNothing();

            Choose(DuelLine.Thanks);

            Assert.Equal(Option.Some(DuelLine.GoodDuel), LinesNow().Mine);
            Assert.Equal(Option.Some(DuelLine.GoodDuel), _server.HeardBy(Rival, duel));
        }

        [Fact]
        public void A_line_on_its_way_is_kept_when_its_answer_comes_after_the_player_has_left_the_page()
        {
            DuelId duel = EndADuel();
            _server.Line.HoldsAnswers = true;
            Choose(DuelLine.WellPlayed);
            _navigator.LeaveDuels();
            AppScreen left = _navigator.Screen;

            _server.Line.LetOneAnswerCome();

            Assert.Same(left, _navigator.Screen);
            _navigator.ShowDuel(duel);
            Assert.Equal(Option.Some(DuelLine.WellPlayed), LinesNow().Mine);
        }

        [Fact]
        public void Only_a_duel_that_both_have_played_offers_the_lines()
        {
            _navigator.ShowDuels();
            _navigator.StartDuel();
            LotPlays.WinAtPar(InPlay());
            _navigator.LeaveTheTry();
            Assert.IsType<DuelStanding.Waiting>(Ended().Standing);
            _navigator.ChooseALine();
            Assert.True(Ended().HasNothingOver);

            _server.Opens(Rival);
            _server.Now = Noon.AddHours(25);
            _navigator.LeaveDuels();
            _navigator.ShowDuel(Listed().Results[0].Duel);
            _navigator.ChooseALine();

            Assert.True(Ended().HasNothingOver);
            Assert.False(Assert.IsType<DuelStanding.Over>(Ended().Standing).Talk.HasValue);
        }

        [Fact]
        public void An_opponent_who_has_left_the_game_is_told_of_in_place_of_the_line_to_them()
        {
            _ = EndADuel();
            _server.DeletesTheirData(Rival);
            Calls.Clear();

            Choose(DuelLine.Thanks);

            Assert.Equal(new[] { "SayLine", "GetDuels" }, Calls);
            Assert.True(Ended().HasNothingOver);
            DuelStanding.Over over = Assert.IsType<DuelStanding.Over>(Ended().Standing);
            Assert.False(Assert.IsType<DuelResult.Played>(over.Result).Opponent.HasValue);
            Assert.False(over.Talk.HasValue);
        }

        [Fact]
        public void The_opponent_s_line_comes_onto_the_page_that_shows_and_is_no_news_in_the_list_then()
        {
            DuelId duel = EndADuel();
            _server.Says(Rival, duel, DuelLine.Thanks);
            _server.Line.HoldsAnswers = true;
            _navigator.LeaveDuels();
            _navigator.ShowDuel(duel);
            (Option<DuelLine> Mine, Option<DuelLine> Theirs) before = LinesNow();
            _changes = 0;

            _server.Line.LetOneAnswerCome();

            Assert.False(before.Theirs.HasValue);
            Assert.Equal((Option.Some(DuelLine.Thanks), 1), (LinesNow().Theirs, _changes));
            _navigator.LeaveDuels();
            Assert.False(Listed().HasNewLine(duel));
        }

        [Fact]
        public void An_answer_that_tells_nothing_new_leaves_the_page_as_it_is()
        {
            DuelId duel = EndADuel();
            _server.Line.HoldsAnswers = true;
            _navigator.LeaveDuels();
            _navigator.ShowDuel(duel);
            AppScreen shown = _navigator.Screen;
            _changes = 0;

            _server.Line.LetOneAnswerCome();

            Assert.Same(shown, _navigator.Screen);
            Assert.Equal(0, _changes);
        }

        [Fact]
        public void A_line_of_the_opponent_s_that_comes_while_the_page_offers_the_lines_is_there_once_they_go()
        {
            DuelId duel = EndADuel();
            _server.Says(Rival, duel, DuelLine.WellPlayed);
            _server.Line.HoldsAnswers = true;
            _navigator.LeaveDuels();
            _navigator.ShowDuel(duel);
            _navigator.ChooseALine();
            AppScreen choosing = _navigator.Screen;

            _server.Line.LetOneAnswerCome();

            Assert.Same(choosing, _navigator.Screen);
            _navigator.SayNothing();
            Assert.Equal(Option.Some(DuelLine.WellPlayed), LinesNow().Theirs);
        }

        [Fact]
        public void A_line_that_has_come_is_new_in_the_list_until_the_duel_s_own_page_has_shown_it()
        {
            DuelId duel = EndADuel();
            _navigator.LeaveDuels();
            _navigator.LeaveDuels();
            _server.Says(Rival, duel, DuelLine.AgainSoon);

            _navigator.ShowDuels();
            bool isNew = Listed().HasNewLine(duel);
            _navigator.LeaveDuels();
            int newResults = Some(Assert.IsType<AppScreen.Home>(_navigator.Screen).DuelTicket).NewResults;
            _navigator.ShowDuels();
            bool isNewStill = Listed().HasNewLine(duel);
            _navigator.ShowDuel(duel);
            Assert.Equal(Option.Some(DuelLine.AgainSoon), LinesNow().Theirs);
            _navigator.LeaveDuels();

            Assert.True(isNew && isNewStill);
            Assert.Equal(0, newResults);
            Assert.False(Listed().HasNewLine(duel));
        }

        [Fact]
        public void A_blocked_opponent_s_line_goes_and_the_player_s_own_stays()
        {
            DuelId duel = EndADuel();
            Choose(DuelLine.GoodDuel);
            _server.Says(Rival, duel, DuelLine.Thanks);
            _navigator.LeaveDuels();
            _navigator.ShowDuel(duel);
            (Option<DuelLine> Mine, Option<DuelLine> Theirs) before = LinesNow();

            _navigator.AskToBlock();
            _navigator.BlockOpponent();

            Assert.Equal((Option.Some(DuelLine.GoodDuel), Option.Some(DuelLine.Thanks)), before);
            Assert.Equal((Option.Some(DuelLine.GoodDuel), Option.None<DuelLine>()), LinesNow());
            _navigator.LeaveDuels();
            _navigator.ShowDuel(duel);
            Assert.Equal((Option.Some(DuelLine.GoodDuel), Option.None<DuelLine>()), LinesNow());
        }

        [Fact]
        public void No_line_is_said_to_an_opponent_the_player_has_blocked()
        {
            _ = EndADuel();
            _navigator.AskToBlock();
            _navigator.BlockOpponent();

            _navigator.ChooseALine();

            Assert.True(Ended().HasNothingOver);
            Assert.False(Assert.IsType<DuelStanding.Over>(Ended().Standing).Talk.HasValue);
        }

        [Fact]
        public void The_lines_and_the_question_whether_to_block_are_never_over_the_page_together()
        {
            _ = EndADuel();
            _navigator.AskToBlock();
            AppScreen asks = _navigator.Screen;
            _navigator.ChooseALine();
            Assert.Same(asks, _navigator.Screen);
            _navigator.KeepOpponent();
            _navigator.ChooseALine();
            AppScreen choosing = _navigator.Screen;

            _navigator.AskToBlock();
            _navigator.Watch(DuelSide.Theirs);

            Assert.Same(choosing, _navigator.Screen);
        }

        [Fact]
        public void The_settings_have_a_switch_for_the_lines_once_the_player_knows_the_duels_and_keep_it()
        {
            Assert.False(_navigator.LinesSetting.HasValue);
            _navigator.SwitchLines(LinesSwitch.Off);
            _navigator.ShowDuels();
            Option<LinesSwitch> first = _navigator.LinesSetting;
            _navigator.LeaveDuels();

            _navigator.SwitchLines(LinesSwitch.Off);

            Assert.Equal(Option.Some(LinesSwitch.On), first);
            Assert.All(new[] { _navigator, Started() }, now => Assert.Equal(Option.Some(LinesSwitch.Off), now.LinesSetting));
        }

        [Fact]
        public void With_the_lines_switched_off_the_page_shows_and_offers_none_and_none_is_new_and_switched_on_all_are_there()
        {
            DuelId duel = EndADuel();
            GoHome();
            _server.Says(Rival, duel, DuelLine.Thanks);
            _navigator.SwitchLines(LinesSwitch.Off);
            _navigator.ShowDuels();
            bool isNewWhenOff = Listed().HasNewLine(duel);
            _navigator.ShowDuel(duel);
            _navigator.ChooseALine();
            Assert.True(Ended().HasNothingOver);
            Assert.False(Assert.IsType<DuelStanding.Over>(Ended().Standing).Talk.HasValue);

            GoHome();
            _navigator.SwitchLines(LinesSwitch.On);
            _navigator.ShowDuels();

            Assert.False(isNewWhenOff);
            Assert.True(Listed().HasNewLine(duel));
            _navigator.ShowDuel(duel);
            Assert.Equal(Option.Some(DuelLine.Thanks), LinesNow().Theirs);
        }

        /// <summary>A rival's whole try and the player's own, which solves the lot at par and ends the duel: its page shows.</summary>
        private DuelId EndADuel()
        {
            DuelId duel = _server.PlaysRated(Rival, solves: false);
            _navigator.ShowDuels();
            _navigator.StartDuel();
            LotPlays.WinAtPar(InPlay());
            _navigator.LeaveTheTry();
            Assert.Equal(duel, Ended().Duel);
            return duel;
        }

        private void Choose(DuelLine line)
        {
            _navigator.ChooseALine();
            _navigator.SayLine(line);
        }

        private void GoHome()
        {
            while (!(_navigator.Screen is AppScreen.Home))
            {
                _navigator.LeaveDuels();
            }
        }

        private GameSession InPlay() => Some(_navigator.Screen.SessionInPlay);

        private AppScreen.DuelEnded Ended() => Assert.IsType<AppScreen.DuelEnded>(_navigator.Screen);

        private LineStep StepNow() => Some(Ended().Line);

        private DuelsPage Listed() => Assert.IsType<AppScreen.Duels>(_navigator.Screen).Page;

        private (Option<DuelLine> Mine, Option<DuelLine> Theirs) LinesNow() => LinesOn(_navigator);

        /// <summary>The two lines as the duel's page shows them, which has a place for them.</summary>
        private static (Option<DuelLine> Mine, Option<DuelLine> Theirs) LinesOn(Navigator navigator)
        {
            DuelStanding.Over over = Assert.IsType<DuelStanding.Over>(Assert.IsType<AppScreen.DuelEnded>(navigator.Screen).Standing);
            return over.Talk.TryGet(out DuelTalk talk) ? (talk.Said, talk.Heard) : throw new XunitException("The page has no place for lines.");
        }

        private static T Some<T>(Option<T> value) => value.TryGet(out T? some) ? some : throw new XunitException("Nothing where something was expected.");

        private Navigator Started() => DuelNavigators.Started(_server, Option.Some(_books), _saves, () => _changes++);
    }
}
