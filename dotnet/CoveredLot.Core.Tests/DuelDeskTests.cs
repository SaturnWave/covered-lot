using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Duels;
using CoveredLot.Core.Online;
using CoveredLot.Core.Session;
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
    /// The player's duels on the phone (Q168), against the module's own code in memory. A duel's answer opens the player's try,
    /// which goes on from where it was left, also after a new start of the game; its record reaches the server whenever the
    /// phone is online, before the next duel is asked for; the phone then knows what became of the duel, also when the server
    /// would not take the record; and a result is new until the player has been shown it.
    /// </summary>
    public sealed class DuelDeskTests
    {
        private const string Rival = "a-rival-of-the-test";
        private const string Friend = "a-friend-of-the-test";

        private static readonly DateTimeOffset Noon = new(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);

        private readonly ModuleDuelServer _server = new(Noon, PoolBoards.Boards(6));
        private readonly MemoryDuelBooks _books = new();

        /// <summary>What came of each duel the player asked for, in order.</summary>
        private readonly List<DuelAsk> _asked = new();

        private int _changes;

        /// <summary>What the phone's clock reads; the server's is the server's own.</summary>
        private DateTimeOffset _phone = Noon;

        private IReadOnlyList<string> Calls => _server.Line.Calls;

        [Fact]
        public void A_player_comes_to_know_the_duels_on_their_page_for_good()
        {
            DuelDesk desk = Desk();
            bool knownBefore = desk.IsKnown;
            bool newBefore = desk.Page.IsNew;

            desk.PageShown();

            Assert.False(knownBefore);
            Assert.True(newBefore);
            Assert.All(new[] { desk, Desk() }, now => Assert.True(now.IsKnown && !now.Page.IsNew));
        }

        [Fact]
        public void The_page_of_a_player_s_first_visit_has_the_start_rating_still_settling_and_nothing_else()
        {
            DuelDesk desk = Desk();
            Assert.False(desk.Page.Rating.HasValue);

            desk.PageShown();

            DuelsPage page = desk.Page;
            Assert.Equal((1500, true), RatingOf(page));
            Assert.Equal((0, 0, 0), (page.Counts.Won, page.Counts.Drawn, page.Counts.Lost));
            Assert.False(page.Open.HasValue);
            Assert.False(page.Unsent.HasValue);
            Assert.True(page.Waiting.IsEmpty);
            Assert.True(page.Results.IsEmpty);
            Assert.Equal(0, page.NewResults);
            Assert.Equal(new[] { "GetDuels" }, Calls);
            Assert.Equal(1, _changes);
        }

        [Fact]
        public void The_first_try_of_a_duel_waits_for_a_rival_and_ends_with_theirs()
        {
            DuelDesk desk = Desk();
            DuelGame game = Begun(desk);
            Assert.True(desk.Page.Open.HasValue);
            LotPlays.WinAtPar(game.Session);

            DuelWaiting waiting = Assert.IsType<DuelStanding.Waiting>(desk.StandingOf(game.Lot.Duel)).Result;
            Assert.Equal((DuelKind.Rated, false), (waiting.Kind, waiting.Code.HasValue));
            Assert.Equal(new[] { game.Lot.Duel }, desk.Page.Waiting.Select(result => result.Duel));
            Assert.False(desk.Page.Open.HasValue);
            Assert.Equal(new[] { "StartDuel", "SubmitDuel" }, Calls);

            Assert.Equal(game.Lot.Duel, _server.PlaysRated(Rival, solves: false));
            desk.PageShown();

            DuelsPage page = desk.Page;
            DuelResult.Played played = Assert.IsType<DuelResult.Played>(Assert.IsType<DuelStanding.Over>(desk.StandingOf(game.Lot.Duel)).Result);
            Assert.Equal(DuelOutcome.Won, played.Outcome);
            Assert.True(page.Waiting.IsEmpty);
            Assert.Equal((1, 0, 0), (page.Counts.Won, page.Counts.Drawn, page.Counts.Lost));
            Assert.Equal(1, page.NewResults);
            Assert.Equal(RatingOf(page).Points, ChangeOf(played).After);
        }

        [Fact]
        public void The_second_try_of_a_duel_ends_it_at_once_and_moves_the_rating()
        {
            DuelId duel = _server.PlaysRated(Rival, solves: true);
            DuelDesk desk = Desk();
            DuelGame game = Begun(desk);
            Assert.Equal((duel, DuelSeat.Second), (game.Lot.Duel, game.Lot.Attempt.Seat));

            LotPlays.Lose(game.Session);

            DuelResult.Played played = Assert.IsType<DuelResult.Played>(Assert.IsType<DuelStanding.Over>(desk.StandingOf(duel)).Result);
            Assert.Equal(DuelOutcome.Lost, played.Outcome);
            Assert.True(ChangeOf(played).After < 1500);
            Assert.Equal((ChangeOf(played).After, true), RatingOf(desk.Page));
            Assert.Equal(new[] { "StartDuel", "SubmitDuel" }, Calls);
        }

        [Fact]
        public void A_result_is_new_until_the_player_has_been_shown_it()
        {
            DuelDesk desk = Desk();
            DuelId first = EndedWith(desk, rivalSolves: false);
            DuelId second = EndedWith(desk, rivalSolves: true);
            Assert.Equal(2, desk.Page.NewResults);

            desk.ResultShown(second);
            desk.PageShown();

            Assert.Equal(new[] { (second, false), (first, true) }, desk.Page.Results.Select(result => (result.Duel, result.IsNew)));
            Assert.Equal(1, Desk().Page.NewResults);
            desk.PageLeft();
            Assert.Equal(0, desk.Page.NewResults);
            desk.PageShown();
            Assert.Equal(0, desk.Page.NewResults);
            Assert.Equal(0, Desk().Page.NewResults);
        }

        [Fact]
        public void A_try_that_was_left_goes_on_from_the_phone_with_no_server_also_after_a_new_start()
        {
            DuelDesk desk = Desk();
            DuelGame game = Begun(desk);
            LotPlays.PlayTheFirst(2, game.Session);
            desk.Leave();
            _server.Line.IsOffline = true;

            DuelDesk started = Desk();
            Assert.Equal(game.Lot.Duel, Some(started.Page.Open).Duel);
            DuelGame later = Some(started.Begin());

            Assert.Equal(2, later.Session.MovesMade.Value);
            Assert.Equal(new[] { "StartDuel" }, Calls);
            Assert.True(started.IsKnown);
        }

        [Fact]
        public void An_open_try_says_until_when_it_can_be_sent_and_a_waiting_result_since_when_by_the_player_s_own_clock()
        {
            // Noon in UTC is 21:00 in Tokyo and 02:00 in Honolulu, on the same day.
            DuelDesk tokyo = Desk(moment => new LocalMoment(moment, 9 * 3600));
            DuelDesk honolulu = Desk(moment => new LocalMoment(moment, -10 * 3600));
            tokyo.AskForADuel(_asked.Add);
            honolulu.PageShown();

            Assert.Equal((1, 21, 0), TimeOf(Some(tokyo.Page.Open).Due));
            Assert.Equal((1, 2, 0), TimeOf(Some(honolulu.Page.Open).Due));

            LotPlays.WinAtPar(Some(tokyo.Begin()).Session);
            honolulu.PageShown();
            _server.Now = _phone = Noon.AddHours(12);
            Assert.Equal((-1, 21, 0), TimeOf(Some(Assert.Single(tokyo.Page.Waiting).Since)));
            Assert.Equal((0, 2, 0), TimeOf(Some(Assert.Single(honolulu.Page.Waiting).Since)));
        }

        [Fact]
        public void A_record_that_waits_on_the_phone_says_until_when_it_can_be_sent_until_its_day_is_over()
        {
            DuelDesk desk = Desk();
            DuelGame game = Begun(desk);
            _server.Line.IsOffline = true;
            LotPlays.WinAtPar(game.Session);
            NearMoment due = Some(Assert.IsType<DuelStanding.Unsent>(desk.StandingOf(game.Lot.Duel)).Due);

            _phone = Noon.AddDays(1);
            Option<NearMoment> after = Assert.IsType<DuelStanding.Unsent>(desk.StandingOf(game.Lot.Duel)).Due;

            Assert.Equal((1, 12, 0), TimeOf(due));
            Assert.False(after.HasValue);
        }

        [Fact]
        public void A_try_given_up_ends_not_solved_and_one_that_has_ended_has_nothing_to_give_up()
        {
            DuelDesk desk = Desk();
            Assert.False(desk.GiveUp());
            DuelGame game = Begun(desk);

            Assert.True(desk.GiveUp());
            Assert.False(desk.GiveUp());

            DuelPlay mine = Assert.IsType<DuelStanding.Waiting>(desk.StandingOf(game.Lot.Duel)).Result.Mine;
            Assert.Equal(DailyEnd.Conceded, Assert.IsType<DuelPlay.Counted>(mine).Result.End);
        }

        [Fact]
        public void A_record_without_a_connection_waits_on_the_phone_and_goes_when_the_player_comes_by()
        {
            DuelDesk desk = Desk();
            DuelGame game = Begun(desk);
            _server.Line.IsOffline = true;
            LotPlays.WinAtPar(game.Session);

            DuelStanding.Unsent unsent = Assert.IsType<DuelStanding.Unsent>(desk.StandingOf(game.Lot.Duel));
            Assert.Equal(DailyEnd.Won, unsent.Result.End);
            Assert.True(desk.Page.Unsent.HasValue);
            Assert.False(desk.Page.Open.HasValue);
            Assert.False(desk.Begin().HasValue);

            _server.Line.IsOffline = false;
            DuelDesk started = Desk();
            started.ComesBy();

            Assert.IsType<DuelStanding.Waiting>(started.StandingOf(game.Lot.Duel));
            Assert.False(started.Page.Unsent.HasValue);
        }

        [Fact]
        public void The_last_record_goes_before_the_next_duel_is_asked_for()
        {
            DuelDesk desk = Desk();
            DuelGame game = Begun(desk);
            _server.Line.IsOffline = true;
            LotPlays.WinAtPar(game.Session);

            ForgetTheCalls();
            desk.AskForADuel(_asked.Add);
            Assert.IsType<DuelAsk.NoAnswer>(_asked[^1]);
            Assert.Equal(new[] { "SubmitDuel" }, Calls);
            _server.Line.IsOffline = false;
            ForgetTheCalls();
            desk.AskForADuel(_asked.Add);

            Assert.IsType<DuelAsk.Open>(_asked[^1]);
            Assert.Equal(new[] { "SubmitDuel", "StartDuel" }, Calls);
            Assert.NotEqual(game.Lot.Duel, Some(desk.Begin()).Lot.Duel);
            Assert.Equal(new[] { game.Lot.Duel }, desk.Page.Waiting.Select(result => result.Duel));
        }

        [Fact]
        public void A_record_whose_answer_was_lost_is_found_among_the_results_that_wait()
        {
            DuelDesk desk = Desk();
            DuelGame game = Begun(desk);
            _server.Line.LosesAnswers = true;
            LotPlays.WinAtPar(game.Session);
            Assert.IsType<DuelStanding.Unsent>(desk.StandingOf(game.Lot.Duel));

            _server.Line.LosesAnswers = false;
            ForgetTheCalls();
            desk.ComesBy();

            Assert.IsType<DuelStanding.Waiting>(desk.StandingOf(game.Lot.Duel));
            Assert.Equal(new[] { "SubmitDuel", "GetDuels" }, Calls);
            Assert.False(desk.Page.Unsent.HasValue);
        }

        [Fact]
        public void A_duel_that_ended_in_an_answer_that_was_lost_is_found_among_the_results_and_new()
        {
            DuelId duel = _server.PlaysRated(Rival, solves: false);
            DuelDesk desk = Desk();
            DuelGame game = Begun(desk);
            _server.Line.LosesAnswers = true;
            LotPlays.WinAtPar(game.Session);

            _server.Line.LosesAnswers = false;
            desk.ComesBy();

            Assert.Equal(DuelOutcome.Won, Assert.IsType<DuelResult.Played>(Assert.IsType<DuelStanding.Over>(desk.StandingOf(duel)).Result).Outcome);
            Assert.Equal(1, desk.Page.NewResults);
        }

        [Fact]
        public void A_refused_record_waits_again_when_the_list_that_would_tell_of_it_has_no_answer()
        {
            DuelDesk desk = Desk();
            DuelGame game = Begun(desk);
            _server.Line.LosesAnswers = true;
            LotPlays.WinAtPar(game.Session);
            _server.Line.LosesAnswers = false;
            _server.Line.HoldsAnswers = true;

            desk.ComesBy();
            _server.Line.IsOffline = true;
            _server.Line.LetOneAnswerCome();
            Assert.IsType<DuelStanding.Sending>(desk.StandingOf(game.Lot.Duel));
            _server.Line.LetOneAnswerCome();

            Assert.IsType<DuelStanding.Unsent>(desk.StandingOf(game.Lot.Duel));
            _server.Line.IsOffline = false;
            _server.Line.HoldsAnswers = false;
            desk.PageShown();
            Assert.IsType<DuelStanding.Waiting>(desk.StandingOf(game.Lot.Duel));
        }

        [Fact]
        public void After_its_day_a_try_counts_as_given_up_and_cannot_be_gone_on_with()
        {
            DuelId duel = _server.PlaysRated(Rival, solves: true);
            DuelDesk desk = Desk();
            _ = Begun(desk);
            desk.Leave();
            Assert.True(desk.Page.Open.HasValue);

            _server.Now = _phone = Noon.AddDays(1).AddMinutes(5);
            Assert.False(desk.Page.Open.HasValue);
            Assert.False(desk.Begin().HasValue);
            _server.CleansUp();
            desk.PageShown();

            DuelResult.Played played = Assert.IsType<DuelResult.Played>(Assert.IsType<DuelStanding.Over>(desk.StandingOf(duel)).Result);
            Assert.IsType<DuelPlay.Unsent>(played.Mine);
            Assert.Equal(DuelOutcome.Lost, played.Outcome);
        }

        [Fact]
        public void A_try_can_be_gone_on_with_until_the_second_its_day_is_over()
        {
            DuelDesk desk = Desk();
            _ = Begun(desk);
            desk.Leave();

            _phone = Noon.AddDays(1).AddSeconds(-1);
            bool inTheLastSecond = desk.Begin().HasValue;
            desk.Leave();
            _phone = Noon.AddDays(1);

            Assert.True(inTheLastSecond);
            Assert.False(desk.Begin().HasValue);
        }

        [Fact]
        public void A_record_that_comes_after_its_day_shows_what_became_of_the_duel()
        {
            DuelId duel = _server.PlaysRated(Rival, solves: false);
            DuelDesk desk = Desk();
            DuelGame game = Begun(desk);
            _server.Now = _phone = Noon.AddDays(1).AddMinutes(5);
            _server.CleansUp();

            LotPlays.WinAtPar(game.Session);

            DuelResult.Played played = Assert.IsType<DuelResult.Played>(Assert.IsType<DuelStanding.Over>(desk.StandingOf(duel)).Result);
            Assert.IsType<DuelPlay.Unsent>(played.Mine);
            Assert.False(desk.Page.Unsent.HasValue);
        }

        [Fact]
        public void A_duel_whose_rival_deletes_their_data_while_the_player_plays_is_called_off()
        {
            DuelId duel = _server.PlaysRated(Rival, solves: true);
            DuelDesk desk = Desk();
            DuelGame game = Begun(desk);
            _server.DeletesTheirData(Rival);

            LotPlays.WinAtPar(game.Session);

            Assert.IsType<DuelResult.Withdrawn>(Assert.IsType<DuelStanding.Over>(desk.StandingOf(duel)).Result);
        }

        [Fact]
        public void A_try_opened_on_another_phone_comes_to_this_one_with_the_list()
        {
            DuelDesk other = Desk();
            DuelGame there = Begun(other);
            LotPlays.PlayTheFirst(1, there.Session);
            other.Leave();
            _books.Kept = Option.None<string>();

            DuelDesk desk = Desk();
            desk.PageShown();

            Assert.Equal(there.Lot.Duel, Some(desk.Page.Open).Duel);
            Assert.Equal(0, Some(desk.Begin()).Session.MovesMade.Value);
        }

        [Fact]
        public void The_list_leaves_the_try_in_play_and_what_the_phone_has_of_the_same_try()
        {
            DuelDesk desk = Desk();
            DuelGame game = Begun(desk);
            LotPlays.PlayTheFirst(1, game.Session);
            desk.PageShown();
            Assert.Equal(1, game.Session.MovesMade.Value);
            desk.Leave();

            desk.PageShown();

            Assert.Equal(1, Some(desk.Begin()).Session.MovesMade.Value);
        }

        [Fact]
        public void Three_results_that_wait_leave_no_room_for_a_new_duel_until_a_rival_takes_one()
        {
            DuelDesk desk = Desk();
            for (int duel = 1; duel <= DuelRules.MostWaiting; duel++)
            {
                LotPlays.WinAtPar(Begun(desk).Session);
            }

            DuelId oldest = desk.Page.Waiting[0].Duel;
            desk.AskForADuel(_asked.Add);
            Assert.IsType<DuelAsk.Full>(_asked[^1]);

            Assert.Equal(oldest, _server.PlaysRated(Rival, solves: true));
            LotPlays.WinAtPar(Begun(desk).Session);

            Assert.Equal(DuelRules.MostWaiting, desk.Page.Waiting.Count);
            Assert.DoesNotContain(desk.Page.Waiting, waiting => waiting.Duel.Equals(oldest));
        }

        [Fact]
        public void With_no_lot_left_the_player_hears_so_and_without_a_connection_that_none_answered()
        {
            var empty = new ModuleDuelServer(Noon, Enumerable.Empty<PoolBoard>());
            var desk = new DuelDesk(_books, empty, () => new UtcInstant(Noon.ToUnixTimeSeconds()), InUtc, new ManualClock(0));

            desk.AskForADuel(_asked.Add);
            empty.Line.IsOffline = true;
            desk.AskForAFriendDuel(_asked.Add);

            Assert.IsType<DuelAsk.NoLot>(_asked[0]);
            Assert.IsType<DuelAsk.NoAnswer>(_asked[1]);
            Assert.False(desk.Begin().HasValue);
        }

        [Fact]
        public void A_friend_duel_waits_with_its_code_and_changes_no_rating()
        {
            DuelDesk desk = Desk();
            desk.PageShown();
            desk.AskForAFriendDuel(_asked.Add);
            Assert.IsType<DuelAsk.Open>(Assert.Single(_asked));
            DuelGame game = Some(desk.Begin());
            Assert.Equal(DuelKind.Friend, game.Lot.Attempt.Kind);
            LotPlays.WinAtPar(game.Session);

            DuelWaiting waiting = Assert.IsType<DuelStanding.Waiting>(desk.StandingOf(game.Lot.Duel)).Result;
            _ = _server.PlaysWith(Friend, Some(waiting.Code), solves: false);
            desk.PageShown();

            DuelResult.Played played = Assert.IsType<DuelResult.Played>(Assert.IsType<DuelStanding.Over>(desk.StandingOf(game.Lot.Duel)).Result);
            Assert.Equal((DuelKind.Friend, DuelOutcome.Won, false), (played.Kind, played.Outcome, played.Rating.HasValue));
            Assert.Equal((1500, true), RatingOf(desk.Page));
        }

        [Fact]
        public void A_friend_s_code_opens_their_duel_and_a_code_of_no_duel_says_why_not()
        {
            FriendCode code = _server.Invites(Friend, solves: true);
            FriendCode unknown = Some(FriendCode.Parse("ZZZZZZZZ"));
            DuelDesk desk = Desk();

            desk.AskFor(unknown, _asked.Add);
            desk.AskFor(code, _asked.Add);

            Assert.Equal(DuelJoinRefusal.UnknownCode, Assert.IsType<DuelAsk.CodeRefused>(_asked[0]).Reason);
            Assert.IsType<DuelAsk.Open>(_asked[1]);
            DuelGame game = Some(desk.Begin());
            Assert.Equal((DuelKind.Friend, DuelSeat.Second), (game.Lot.Attempt.Kind, game.Lot.Attempt.Seat));
            LotPlays.Lose(game.Session);
            Assert.Equal(DuelOutcome.Lost, Assert.IsType<DuelResult.Played>(Assert.IsType<DuelStanding.Over>(desk.StandingOf(game.Lot.Duel)).Result).Outcome);
        }

        [Fact]
        public void A_code_refused_for_a_try_that_is_open_elsewhere_brings_that_try()
        {
            FriendCode code = _server.Invites(Friend, solves: true);
            DuelDesk other = Desk();
            DuelId open = Begun(other).Lot.Duel;
            other.Leave();
            _books.Kept = Option.None<string>();
            DuelDesk desk = Desk();

            desk.AskFor(code, _asked.Add);

            Assert.Equal(DuelJoinRefusal.AttemptOpen, Assert.IsType<DuelAsk.CodeRefused>(_asked[^1]).Reason);
            Assert.Equal(open, Some(desk.Page.Open).Duel);
        }

        [Fact]
        public void One_call_goes_at_a_time_and_the_duel_the_player_asks_for_before_the_list()
        {
            DuelDesk desk = Desk();
            _server.Line.HoldsAnswers = true;
            desk.PageShown();
            desk.PageShown();
            desk.AskForADuel(_asked.Add);
            Assert.Equal(new[] { "GetDuels" }, Calls);

            _server.Line.LetOneAnswerCome();
            Assert.Equal(new[] { "GetDuels", "StartDuel" }, Calls);
            Assert.Empty(_asked);
            _server.Line.LetOneAnswerCome();

            Assert.IsType<DuelAsk.Open>(Assert.Single(_asked));
            Assert.Equal(2, Calls.Count);
        }

        [Fact]
        public void A_try_that_ends_while_the_list_is_on_its_way_is_sent_after_it()
        {
            DuelDesk desk = Desk();
            DuelGame game = Begun(desk);
            _server.Line.HoldsAnswers = true;
            desk.PageShown();
            LotPlays.WinAtPar(game.Session);
            Assert.IsType<DuelStanding.Sending>(desk.StandingOf(game.Lot.Duel));

            _server.Line.LetOneAnswerCome();
            _server.Line.LetOneAnswerCome();

            Assert.Equal(new[] { "StartDuel", "GetDuels", "SubmitDuel" }, Calls);
            Assert.IsType<DuelStanding.Waiting>(desk.StandingOf(game.Lot.Duel));
        }

        [Fact]
        public void While_results_wait_the_server_is_asked_again_ten_minutes_after_the_last_list()
        {
            DuelDesk desk = Desk();
            desk.ComesBy();
            Assert.Empty(Calls);
            DuelId duel = Begun(desk).Lot.Duel;
            Assert.True(desk.GiveUp());
            ForgetTheCalls();

            desk.ComesBy();
            Assert.Equal(new[] { "GetDuels" }, Calls);
            _ = _server.PlaysRated(Rival, solves: true);
            _phone = Noon.AddSeconds(DuelDesk.LooksAgainAfterSeconds - 1);
            desk.ComesBy();
            Assert.Single(Calls);
            _phone = Noon.AddSeconds(DuelDesk.LooksAgainAfterSeconds);
            desk.ComesBy();

            Assert.Equal(new[] { "GetDuels", "GetDuels" }, Calls);
            Assert.IsType<DuelStanding.Over>(desk.StandingOf(duel));
            Assert.Equal(1, desk.Page.NewResults);
        }

        [Fact]
        public void An_opponent_is_blocked_when_the_server_keeps_it()
        {
            DuelDesk desk = Desk();
            DuelId duel = EndedWith(desk, rivalSolves: true);
            var answers = new List<bool>();

            desk.Block(duel, answers.Add);
            _server.Line.IsOffline = true;
            desk.Block(duel, answers.Add);

            Assert.Equal(new[] { true, false }, answers);
            Assert.All(new[] { desk, Desk() }, now => Assert.True(TalkIn(now, duel).IsBlocked));
        }

        [Fact]
        public void A_list_the_server_wrote_before_a_line_was_said_or_an_opponent_blocked_takes_neither_back()
        {
            DuelDesk desk = Desk();
            DuelId duel = EndedWith(desk, rivalSolves: true);
            _server.Line.HoldsAnswers = true;
            desk.PageShown();
            _server.Line.HoldsAnswers = false;
            desk.Say(duel, DuelLine.GoodDuel, _ => { });
            desk.Block(duel, _ => { });

            _server.Line.LetOneAnswerCome();

            Assert.Equal((Option.Some(DuelLine.GoodDuel), true), (TalkIn(desk, duel).Said, TalkIn(desk, duel).IsBlocked));
        }

        [Fact]
        public void A_line_that_comes_with_a_result_the_player_has_not_seen_is_shown_with_it_and_is_no_news_of_its_own()
        {
            DuelDesk desk = Desk();
            DuelGame game = Begun(desk);
            LotPlays.WinAtPar(game.Session);
            DuelId duel = _server.PlaysRated(Rival, solves: false);
            _server.Says(Rival, duel, DuelLine.ToughLot);

            desk.PageShown();

            Assert.Equal((1, false), (desk.Page.NewResults, desk.Page.HasNewLine(duel)));
            Assert.Equal(Option.Some(DuelLine.ToughLot), TalkIn(desk, duel).Heard);
        }

        [Fact]
        public void Seeing_the_list_of_the_results_leaves_an_opponent_s_line_new_which_the_list_does_not_tell()
        {
            DuelDesk desk = Desk();
            DuelId duel = EndedWith(desk, rivalSolves: true);
            _server.Says(Rival + "0", duel, DuelLine.ThatWasTight);
            desk.PageShown();

            desk.PageLeft();
            (int Results, bool Line) left = (desk.Page.NewResults, Desk().Page.HasNewLine(duel));
            desk.ResultShown(duel);

            Assert.Equal((0, true), left);
            Assert.All(new[] { desk, Desk() }, now => Assert.False(now.Page.HasNewLine(duel)));
        }

        [Fact]
        public void A_page_that_does_not_show_the_opponent_s_line_leaves_it_new_for_when_the_lines_are_switched_on()
        {
            DuelDesk desk = Desk();
            DuelId duel = EndedWith(desk, rivalSolves: true);
            desk.SwitchLines(LinesSwitch.Off);
            _server.Says(Rival + "0", duel, DuelLine.WellPlayed);
            desk.PageShown();

            desk.ResultShown(duel);
            bool whenOff = desk.Page.HasNewLine(duel);
            desk.SwitchLines(LinesSwitch.On);

            Assert.False(whenOff);
            Assert.True(desk.Page.HasNewLine(duel));
        }

        [Fact]
        public void The_rating_board_comes_as_the_server_gives_it()
        {
            DuelDesk desk = Desk();
            var boards = new List<Option<RatingBoardAnswer>>();

            desk.AskForTheBoard(boards.Add);
            _server.Line.IsOffline = true;
            desk.AskForTheBoard(boards.Add);

            Assert.IsType<RatingBoardStanding.Unsettled>(Some(boards[0]).Standing);
            Assert.False(boards[1].HasValue);
        }

        [Fact]
        public void A_duel_the_server_knows_nothing_of_leaves_the_phone()
        {
            DuelDesk desk = Desk();
            DuelGame game = Begun(desk);
            _server.DeletesTheirData(ModuleDuelServer.Player);

            LotPlays.WinAtPar(game.Session);

            Assert.IsType<DuelStanding.Unknown>(desk.StandingOf(game.Lot.Duel));
            Assert.False(desk.Page.Unsent.HasValue);
            Assert.False(desk.Page.Open.HasValue);
        }

        /// <summary>The Client asks each frame that the lot lies still.</summary>
        [Fact]
        public void The_try_in_play_is_kept_once_after_each_move()
        {
            DuelDesk desk = Desk();
            GameSession session = Begun(desk).Session;
            Option<string> opened = _books.Kept;

            desk.KeepTheMoves();
            Option<string> beforeAMove = _books.Kept;
            LotPlays.PlayTheFirst(1, session);
            desk.KeepTheMoves();
            int movesKept = Some(Desk().Begin()).Session.MovesMade.Value;
            _books.Kept = opened;
            desk.KeepTheMoves();

            Assert.Equal(opened, beforeAMove);
            Assert.Equal(1, movesKept);
            Assert.Equal(opened, _books.Kept);
        }

        [Fact]
        public void Once_the_online_data_is_deleted_the_duels_begin_anew_on_the_page_the_player_knows()
        {
            DuelDesk desk = Desk();
            desk.PageShown();
            desk.SwitchLines(LinesSwitch.Off);
            DuelId ended = EndedWith(desk, rivalSolves: false);
            DuelGame open = Begun(desk);
            bool hadReplays = false;
            desk.AskForTheReplays(ended, replays => hadReplays = replays.HasValue);
            ForgetTheCalls();

            desk.OnlineDataDeleted();
            LotPlays.WinAtPar(open.Session);
            desk.KeepTheTry();
            desk.ComesBy();
            string[] unasked = Calls.ToArray();

            Assert.True(hadReplays);
            Assert.Empty(unasked);
            Assert.All(new[] { desk, Desk() }, now =>
            {
                Assert.True(now.IsKnown && !now.Page.IsNew);
                Assert.Equal(LinesSwitch.Off, now.Lines);
                Assert.False(now.Page.Rating.HasValue || now.Page.Open.HasValue || now.Page.Unsent.HasValue);
                Assert.True(now.Page.Waiting.IsEmpty && now.Page.Results.IsEmpty);
                Assert.IsType<DuelStanding.Unknown>(now.StandingOf(ended));
                Assert.False(now.Begin().HasValue);
            });
            desk.AskForTheReplays(ended, _ => { });
            Assert.Equal(new[] { "GetDuel" }, Calls);
        }

        [Fact]
        public void A_record_that_waits_and_what_was_wanted_after_it_go_with_the_online_data()
        {
            DuelDesk desk = Desk();
            DuelGame game = Begun(desk);
            _server.Line.IsOffline = true;
            LotPlays.WinAtPar(game.Session);
            desk.PageShown();
            _server.Line.IsOffline = false;
            bool waited = desk.Page.Unsent.HasValue;
            ForgetTheCalls();

            desk.OnlineDataDeleted();
            desk.SendAgain();
            Desk().ComesBy();

            Assert.True(waited);
            Assert.Empty(Calls);
            Assert.False(desk.Page.Unsent.HasValue);
        }

        [Fact]
        public void A_player_who_never_saw_the_duels_page_still_finds_it_new_without_the_online_data()
        {
            DuelDesk desk = Desk();

            desk.OnlineDataDeleted();

            Assert.True(desk.Page.IsNew && !desk.IsKnown);
        }

        /// <summary>The desk of the game just started on the phone.</summary>
        private DuelDesk Desk() => Desk(InUtc);

        private DuelDesk Desk(Func<UtcInstant, LocalMoment> localOf) =>
            new(_books, _server, () => new UtcInstant(_phone.ToUnixTimeSeconds()), localOf, new ManualClock(0)) { Changed = () => _changes++ };

        private static LocalMoment InUtc(UtcInstant moment) => new(moment, secondsAheadOfUtc: 0);

        /// <summary>The rated duel the player asks for, in play.</summary>
        private DuelGame Begun(DuelDesk desk)
        {
            desk.AskForADuel(_asked.Add);
            Assert.IsType<DuelAsk.Open>(_asked[^1]);
            return Some(desk.Begin());
        }

        /// <summary>
        /// A rated duel that a rival plays first and the player's win at par ends, five hours later: the longer a result waits,
        /// the further the ratings may lie apart, and a first win moves the player's far.
        /// </summary>
        private DuelId EndedWith(DuelDesk desk, bool rivalSolves)
        {
            DuelId duel = _server.PlaysRated(Rival + desk.Page.Results.Count, rivalSolves);
            _server.Now = _phone = _phone.AddHours(5);
            DuelGame game = Begun(desk);
            Assert.Equal(duel, game.Lot.Duel);
            LotPlays.WinAtPar(game.Session);
            return duel;
        }

        /// <summary>What the two have said in the duel, one that both have played.</summary>
        private static DuelTalk TalkIn(DuelDesk desk, DuelId duel) =>
            Assert.IsType<DuelResult.Played>(Assert.IsType<DuelStanding.Over>(desk.StandingOf(duel)).Result).Talk;

        private void ForgetTheCalls() => _server.Line.Calls.Clear();

        /// <summary>How many midnights the moment is away, and its time.</summary>
        private static (long Days, int Hour, int Minute) TimeOf(NearMoment moment) => (moment.DaysFromToday, moment.Moment.Hour, moment.Moment.Minute);

        private static (int Points, bool IsProvisional) RatingOf(DuelsPage page)
        {
            ShownRating rating = Some(page.Rating);
            return (rating.Points, rating.IsProvisional);
        }

        private static DuelRatingChange ChangeOf(DuelResult.Played played) => Some(played.Rating);

        private static T Some<T>(Option<T> value) => value.TryGet(out T? some) ? some : throw new XunitException("Nothing where something was expected.");
    }
}
