using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Online;
using CoveredLot.Core.Session;
using CoveredLot.Core.Tests.Support;
using CoveredLotCloud;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using PuzzleCore;
using PuzzleCore.Jam;
using PuzzleCore.Json;
using PuzzleCore.Records;
using PuzzleCore.Rules;
using PuzzleCore.Validation;
using Xunit;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The rated duels' server side (docs/duel-server.md), on a Cloud Save kept in memory that gives whole numbers back
    /// without their ".0". StartDuel resumes the player's open attempt, takes the oldest waiting result that fits them
    /// (Q191), or opens a new duel on a board from the pool, which they play first; it says full with 3 of their results
    /// waiting and none of the others' fitting, and no board when the pool has none. SubmitDuel counts the open attempt's
    /// record, refusing it at the first check it fails, in DuelRefusal's order: the first result then waits, searched from
    /// the moment it was sent, and the second ends the duel (Q192), changing both ratings at its end (Q194). Deadlines count
    /// at the moment a call reads a duel (Q193): an attempt not sent in 24 hours is a concession, and a result no one takes
    /// in 7 days leaves the duel void. GetDuels answers the rating, open attempt, waiting results and results, each result
    /// new once; GetDuel answers a closed duel's replays to its players; BlockOpponent keeps two players apart either way.
    /// A claim another call beats moves on, and an attempt another call of the player opens first is the one answered,
    /// with the duel this call took put back. Every answer reads with the phone's reader.
    /// </summary>
    public sealed class DuelsTests
    {
        private const string One = "player-one-of-the-test";
        private const string Two = "player-two-of-the-test";
        private const string Three = "player-three-of-the-test";

        private const string Unknown = "{\"state\":\"unknown\"}";
        private const string Blocked = "{\"state\":\"blocked\"}";

        /// <summary>Noon of the test's day, in UTC.</summary>
        private static readonly DateTimeOffset Noon = new(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);

        private static readonly TimeSpan Minute = TimeSpan.FromMinutes(1);
        private static readonly TimeSpan Hour = TimeSpan.FromHours(1);
        private static readonly TimeSpan Day = TimeSpan.FromDays(1);
        private static readonly TimeSpan Week = TimeSpan.FromDays(7);

        /// <summary>Form A's Level 1, which the sessions play and whose board the pool serves.</summary>
        private static readonly Lazy<ListedLevel> LevelOne = new(() => ShippedCatalogue.Listed()[0]);

        private static readonly Lazy<PoolBoard> LevelOneBoard = new(() => PoolBoard.Of(
            ShippedLevels.Text(LevelOne.Value.Presentation.Level.Value), PoolBoards.ParOf(LevelOne.Value.Presentation)));

        private static readonly Lazy<ReadOnlyArray<Exit>> LevelOneParPath = new(() =>
            LotSolver.PeakPar(LevelOne.Value.Entry.Level, LevelOne.Value.Entry.Level.Bays.AsCapacity, LotBudgets.PeakPar) is PeakParResult.Found found
                ? found.Path
                : throw new XunitException("No par path through " + CatalogueDescriptions.Entry(LevelOne.Value.Entry) + "."));

        private readonly MemoryDuelCloud _cloud = new();
        private readonly ScriptedPartSpread _spread = new(PartNumber.Of(0));
        private readonly LeagueNames _names;
        private MemoryDuelPool _pool = new();
        private int _idsGiven;
        private int _numbersDrawn;

        public DuelsTests()
        {
            _pool.Fill(Enumerable.Repeat(BoardOne, 16));
            _names = new LeagueNames(count => _numbersDrawn++ % count);
        }

        private static PoolBoard BoardOne => LevelOneBoard.Value;

        private static int Par => BoardOne.Par.Bays.Value;

        private static string WonPlay => PlayText("won", Par);

        [Fact]
        public async Task With_an_empty_pool_and_no_waiting_result_StartDuel_says_no_board_and_opens_no_duel()
        {
            _pool = new MemoryDuelPool();

            string answer = await StartAsync(One, Noon);

            Assert.Equal("{\"state\":\"no-board\"}", answer);
            Assert.Empty(_cloud.Duels);
            Assert.False(_cloud.RecordOf(One).Open.HasValue);
        }

        [Fact]
        public async Task The_first_StartDuel_opens_a_rated_duel_on_a_pool_board_which_the_player_plays_first_for_24_hours()
        {
            string answer = await StartAsync(One, Noon);

            Assert.Equal(PlayingText(Id(1), "first", Noon + Day), answer);
            DuelState state = _cloud.StateOf(Id(1));
            Assert.Equal(DuelStage.FirstPlaying, state.Progress.Stage);
            Assert.Equal(DuelKind.Rated, state.Progress.Kind);
            Assert.Equal(new DuelSide(One, NameOf(One), DuelRatings.Start), state.First);
            Assert.False(state.Second.HasValue);
            Assert.Equal(0, _cloud.WaitingKeyOf(Id(1)));
            Assert.Equal(BoardOne.Fingerprint.Hex, _cloud.BoardOf(Id(1)).Fingerprint.Hex);
            Assert.Equal(new OpenAttempt(Id(1), DuelSeat.First), OpenOf(One));
            Assert.Equal(15, _pool.Slots.Count);
        }

        [Fact]
        public async Task StartDuel_resumes_the_open_attempt_with_its_deadline_and_takes_no_second_board()
        {
            string first = await StartAsync(One, Noon);
            string again = await StartAsync(One, Noon + Hour);

            Assert.Equal(first, again);
            Assert.Equal(new[] { Id(1) }, _cloud.Duels);
            Assert.Equal(15, _pool.Slots.Count);
        }

        [Fact]
        public async Task A_player_duels_under_the_name_their_league_record_holds_and_one_with_none_gets_one_drawn_and_kept()
        {
            _cloud.WriteLeagueRecord(One, LeagueRecord.None.Named(new LeagueName(12, 345)));

            _ = await StartAsync(One, Noon);
            _ = await StartAsync(Two, Noon);

            Assert.Equal(new LeagueName(12, 345), _cloud.StateOf(Id(1)).First.Name);
            Assert.Equal(new LeagueName(0, 1), NameOf(Two));
            Assert.Equal(new LeagueName(0, 1), _cloud.StateOf(Id(2)).First.Name);
        }

        [Fact]
        public async Task The_first_player_s_counted_result_waits_from_the_moment_it_is_sent_and_the_duel_keeps_their_record()
        {
            _ = await StartAsync(One, Noon);
            string record = DuelRecordJson(WonAlongTheParPath(), Id(1));

            string answer = await SubmitAsync(One, Noon + Hour, record);

            Assert.Equal(WaitedText(Id(1), WonPlay, Noon + Hour), answer);
            Assert.Equal(DuelStage.Waiting, _cloud.StateOf(Id(1)).Progress.Stage);
            Assert.Equal((Noon + Hour).ToUnixTimeSeconds(), _cloud.WaitingKeyOf(Id(1)));
            Assert.Equal(record, Sent(Id(1), DuelSeat.First));
            Assert.False(_cloud.RecordOf(One).Open.HasValue);
            Assert.Equal(new[] { Id(1) }, _cloud.RecordOf(One).Waiting);
        }

        [Fact]
        public async Task A_second_player_s_StartDuel_takes_the_result_waiting_longest_that_fits_them_and_plays_its_board_for_24_hours()
        {
            _ = await StartAsync(One, Noon);
            _ = await StartAsync(Three, Noon);
            _ = await SubmitAsync(Three, Noon + Minute, DuelRecordJson(WonAlongTheParPath(), Id(2)));
            _ = await SubmitAsync(One, Noon + 2 * Minute, DuelRecordJson(WonAlongTheParPath(), Id(1)));

            string answer = await StartAsync(Two, Noon + Hour);

            Assert.Equal(PlayingText(Id(2), "second", Noon + Hour + Day), answer);
            Assert.Equal(DuelStage.SecondPlaying, _cloud.StateOf(Id(2)).Progress.Stage);
            Assert.Equal(Two, SecondOf(Id(2)).Player);
            Assert.Equal(0, _cloud.WaitingKeyOf(Id(2)));
            Assert.Equal(new OpenAttempt(Id(2), DuelSeat.Second), OpenOf(Two));
            Assert.Equal(DuelStage.Waiting, _cloud.StateOf(Id(1)).Progress.Stage);
            Assert.Equal(14, _pool.Slots.Count);
        }

        [Fact]
        public async Task The_second_result_ends_the_duel_and_both_records_keep_it_with_each_rating_changed_at_its_end()
        {
            string firstRecord = await WaitWithAWinAsync(One, Noon, Id(1));
            _ = await StartAsync(Two, Noon + Hour);
            GameSession failed = FailedAlongALosingOrder();
            DateTimeOffset end = Noon + 2 * Hour;

            string answer = await SubmitAsync(Two, end, DuelRecordJson(failed, Id(1)));

            string failedPlay = PlayText("failed", failed.Peak.Bays.Value);
            int lost = DuelRatings.Shown(After(DuelOutcome.Lost, end).Value);
            Assert.Equal(EndedText(ResultText(Id(1), "lost", failedPlay, WonPlay, NameOf(One), (1500, lost), end, isNew: false), firstRecord), answer);
            Assert.Equal(DuelStage.Ended, _cloud.StateOf(Id(1)).Progress.Stage);
            DuelRecord first = _cloud.RecordOf(One);
            Assert.Empty(first.Waiting);
            KeptDuel won = Assert.Single(first.Results);
            Assert.Equal((1500, DuelRatings.Shown(After(DuelOutcome.Won, end).Value)), ChangeOf(won));
            Assert.False(won.Seen);
            Assert.Equal(After(DuelOutcome.Won, end), first.Rating);
            Assert.Equal(end, ChangedOf(first));
            DuelRecord second = _cloud.RecordOf(Two);
            Assert.False(second.Open.HasValue);
            Assert.True(Assert.Single(second.Results).Seen);
            Assert.Equal(After(DuelOutcome.Lost, end), second.Rating);
        }

        [Fact]
        public async Task A_player_who_never_duelled_has_the_start_rating_shown_provisional_and_GetDuels_writes_nothing()
        {
            string answer = await GetAsync(One, Noon);

            Assert.Equal("{\"rating\":1500,\"provisional\":true,\"waiting\":[],\"results\":[]}", answer);
            Assert.False(_cloud.HasRecord(One));
        }

        [Fact]
        public async Task GetDuels_answers_the_open_attempt_the_waiting_results_and_the_results_each_new_once()
        {
            _ = await WaitWithAWinAsync(One, Noon, Id(1));
            _ = await StartAsync(Two, Noon + Hour);
            GameSession failed = FailedAlongALosingOrder();
            _ = await SubmitAsync(Two, Noon + 2 * Hour, DuelRecordJson(failed, Id(1)));
            _ = await WaitWithAWinAsync(One, Noon + 3 * Hour, Id(2));
            _ = await StartAsync(One, Noon + 4 * Hour);

            string first = await GetAsync(One, Noon + 5 * Hour);
            string again = await GetAsync(One, Noon + 6 * Hour);

            DuelRating rating = After(DuelOutcome.Won, Noon + 2 * Hour);
            string result = ResultText(
                Id(1), "won", WonPlay, PlayText("failed", failed.Peak.Bays.Value), NameOf(Two), (1500, DuelRatings.Shown(rating.Value)), Noon + 2 * Hour, isNew: true);
            string attempt = AttemptText(Id(3), "first", Noon + 4 * Hour + Day);
            string waiting = WaitingText(Id(2), WonPlay, Noon + 3 * Hour);
            Assert.Equal(DuelsText(rating, Noon + 2 * Hour, Noon + 5 * Hour, attempt, waiting, result), first);
            Assert.Equal(DuelsText(rating, Noon + 2 * Hour, Noon + 6 * Hour, attempt, waiting, result.Replace(",\"new\":true", string.Empty, StringComparison.Ordinal)), again);
        }

        [Fact]
        public async Task An_attempt_not_sent_in_24_hours_counts_as_a_concession_which_waits_like_any_first_result()
        {
            _ = await StartAsync(One, Noon);
            string record = DuelRecordJson(WonAlongTheParPath(), Id(1));

            await AssertRefusedAsync(One, Noon + Day, record, DuelRefusal.TooLate);
            string answer = await GetAsync(One, Noon + Day);
            _ = await StartAsync(Two, Noon + Day + Hour);
            string ended = await SubmitAsync(Two, Noon + Day + 2 * Hour, DuelRecordJson(WonAlongTheParPath(), Id(1)));

            Assert.Equal(
                "{\"rating\":1500,\"provisional\":true,\"waiting\":[" + WaitingText(Id(1), UnsentPlay, Noon + Day) + "],\"results\":[]}", answer);
            int won = DuelRatings.Shown(After(DuelOutcome.Won, Noon + Day + 2 * Hour).Value);
            Assert.Equal(
                EndedText(ResultText(Id(1), "won", WonPlay, UnsentPlay, NameOf(One), (1500, won), Noon + Day + 2 * Hour, isNew: false), Option.None<string>()),
                ended);
        }

        [Fact]
        public async Task A_result_no_one_takes_in_7_days_leaves_the_duel_void_with_no_rating_change()
        {
            _ = await WaitWithAWinAsync(One, Noon, Id(1));

            string answer = await GetAsync(One, Noon + Week);

            string result = "{\"duel\":\"" + Id(1).Hex + "\",\"outcome\":\"void\",\"mine\":" + WonPlay + ",\"at\":\"" + Time(Noon + Week) + "\",\"new\":true}";
            Assert.Equal("{\"rating\":1500,\"provisional\":true,\"waiting\":[],\"results\":[" + result + "]}", answer);
            Assert.Equal(DuelStage.Unanswered, _cloud.StateOf(Id(1)).Progress.Stage);
            Assert.Equal(0, _cloud.WaitingKeyOf(Id(1)));
            Assert.False(_cloud.RecordOf(One).Changed.HasValue);
        }

        [Fact]
        public async Task A_second_attempt_not_sent_in_24_hours_ends_the_duel_as_a_concession_at_its_deadline_for_both_players()
        {
            _ = await WaitWithAWinAsync(One, Noon, Id(1));
            _ = await StartAsync(Two, Noon + Hour);
            DateTimeOffset deadline = Noon + Hour + Day;

            string first = await GetAsync(One, deadline);
            string second = await GetAsync(Two, deadline + Minute);

            DuelRating won = After(DuelOutcome.Won, deadline);
            DuelRating lost = After(DuelOutcome.Lost, deadline);
            Assert.Equal(
                DuelsText(won, deadline, deadline, null, null, ResultText(Id(1), "won", WonPlay, UnsentPlay, NameOf(Two), (1500, DuelRatings.Shown(won.Value)), deadline, isNew: true)),
                first);
            Assert.Equal(
                DuelsText(lost, deadline, deadline + Minute, null, null, ResultText(Id(1), "lost", UnsentPlay, WonPlay, NameOf(One), (1500, DuelRatings.Shown(lost.Value)), deadline, isNew: true)),
                second);
        }

        [Fact]
        public async Task StartDuel_never_takes_the_player_s_own_waiting_result_and_opens_a_new_duel_instead()
        {
            _ = await WaitWithAWinAsync(One, Noon, Id(1));

            string answer = await StartAsync(One, Noon + Hour);

            Assert.Equal(PlayingText(Id(2), "first", Noon + Hour + Day), answer);
            Assert.Equal(DuelStage.Waiting, _cloud.StateOf(Id(1)).Progress.Stage);
        }

        [Fact]
        public async Task Two_players_either_of_whom_blocked_the_other_are_never_paired_and_a_third_takes_both_results()
        {
            await PlayToAnEndAsync(One, Two, Noon);
            Assert.Equal(Blocked, await BlockAsync(Two, Noon + 3 * Hour, Id(1).Hex));
            DateTimeOffset later = Noon + 2 * Day;
            _ = await WaitWithAWinAsync(One, later, Id(2));

            string twoStarts = await StartAsync(Two, later + 6 * Hour);
            _ = await SubmitAsync(Two, later + 6 * Hour, DuelRecordJson(WonAlongTheParPath(), Id(3)));
            string oneStarts = await StartAsync(One, later + 12 * Hour);
            string threeTakesOne = await StartAsync(Three, later + 13 * Hour);
            _ = await SubmitAsync(Three, later + 13 * Hour, DuelRecordJson(WonAlongTheParPath(), Id(2)));
            string threeTakesTwo = await StartAsync(Three, later + 14 * Hour);

            Assert.True(DuelPairing.InWindow(RatingOf(One), RatingOf(Two), 6 * Hour));
            Assert.Equal(PlayingText(Id(3), "first", later + 6 * Hour + Day), twoStarts);
            Assert.Equal(PlayingText(Id(4), "first", later + 12 * Hour + Day), oneStarts);
            Assert.Equal(PlayingText(Id(2), "second", later + 13 * Hour + Day), threeTakesOne);
            Assert.Equal(PlayingText(Id(3), "second", later + 14 * Hour + Day), threeTakesTwo);
        }

        [Fact]
        public async Task Two_players_paired_are_not_paired_again_until_a_day_after_their_duel_ended()
        {
            await PlayToAnEndAsync(One, Two, Noon);
            DateTimeOffset end = Noon + 2 * Hour;
            _ = await WaitWithAWinAsync(One, Noon + 3 * Hour, Id(2));

            string withinADay = await StartAsync(Two, end + Day);
            _ = await SubmitAsync(Two, end + Day, DuelRecordJson(WonAlongTheParPath(), Id(3)));
            string afterADay = await StartAsync(Two, end + Day + TimeSpan.FromSeconds(1));

            Assert.Equal(PlayingText(Id(3), "first", end + Day + Day), withinADay);
            Assert.Equal(PlayingText(Id(2), "second", end + Day + TimeSpan.FromSeconds(1) + Day), afterADay);
        }

        [Fact]
        public async Task A_player_taking_one_s_waiting_result_is_not_paired_with_one_again_while_that_duel_is_in_play()
        {
            _ = await StartAsync(One, Noon);
            _ = await WaitWithAWinAsync(Two, Noon, Id(2));
            _ = await SubmitAsync(One, Noon, DuelRecordJson(WonAlongTheParPath(), Id(1)));
            Assert.Equal(PlayingText(Id(1), "second", Noon + Minute + Day), await StartAsync(Two, Noon + Minute));

            string oneStarts = await StartAsync(One, Noon + 2 * Minute);
            string threeStarts = await StartAsync(Three, Noon + 3 * Minute);

            Assert.Equal(PlayingText(Id(3), "first", Noon + 2 * Minute + Day), oneStarts);
            Assert.Equal(PlayingText(Id(2), "second", Noon + 3 * Minute + Day), threeStarts);
        }

        [Fact]
        public async Task A_result_outside_the_rating_window_is_passed_over_until_it_has_waited_long_enough_for_the_window_to_reach_it()
        {
            _cloud.ChangeRecord(One, _ => Rated(1900, Noon - Day));
            _ = await WaitWithAWinAsync(One, Noon, Id(1));

            string oneHourLater = await StartAsync(Two, Noon + Hour);
            string twoHoursLater = await StartAsync(Three, Noon + 2 * Hour);

            Assert.Equal(PlayingText(Id(2), "first", Noon + Hour + Day), oneHourLater);
            Assert.Equal(PlayingText(Id(1), "second", Noon + 2 * Hour + Day), twoHoursLater);
        }

        [Fact]
        public async Task With_three_results_waiting_and_no_other_result_fitting_StartDuel_says_full_and_a_fitting_one_is_still_taken()
        {
            _ = await WaitWithAWinAsync(One, Noon, Id(1));
            _ = await WaitWithAWinAsync(One, Noon + Minute, Id(2));
            _ = await WaitWithAWinAsync(One, Noon + 2 * Minute, Id(3));
            _cloud.ChangeRecord(Two, _ => Rated(1900, Noon - Day));

            string full = await StartAsync(One, Noon + 3 * Minute);
            _ = await WaitWithAWinAsync(Two, Noon + 4 * Minute, Id(4));
            string taken = await StartAsync(One, Noon + 4 * Minute + 2 * Hour);

            Assert.Equal("{\"state\":\"full\"}", full);
            Assert.Equal(PlayingText(Id(4), "second", Noon + 4 * Minute + 2 * Hour + Day), taken);
        }

        [Fact]
        public async Task A_waiting_result_another_player_takes_between_the_search_and_the_claim_is_passed_over_for_the_next()
        {
            _ = await StartAsync(One, Noon);
            _ = await StartAsync(Three, Noon);
            _ = await SubmitAsync(One, Noon + Minute, DuelRecordJson(WonAlongTheParPath(), Id(1)));
            _ = await SubmitAsync(Three, Noon + 2 * Minute, DuelRecordJson(WonAlongTheParPath(), Id(2)));
            var other = new DuelSide("player-four-of-the-test", new LeagueName(9, 9), DuelRatings.Start);
            _cloud.BeforeNextDuelWrite(() => _cloud.ChangeDuel(Id(1), state => Some(state.TakenBy(other, Noon + Hour))));

            string answer = await StartAsync(Two, Noon + Hour);

            Assert.Equal(PlayingText(Id(2), "second", Noon + Hour + Day), answer);
            Assert.Equal(other.Player, SecondOf(Id(1)).Player);
        }

        [Fact]
        public async Task When_another_call_of_the_player_opens_an_attempt_first_the_taken_result_waits_again_and_that_attempt_is_answered()
        {
            _ = await WaitWithAWinAsync(One, Noon, Id(1));
            DuelId elsewhere = Id(99);
            _cloud.BeforeNextRecordWrite(() => { });
            _cloud.BeforeNextRecordWrite(() => OpenElsewhere(Two, elsewhere, Noon + Hour));

            string answer = await StartAsync(Two, Noon + Hour);

            Assert.Equal(PlayingText(elsewhere, "first", Noon + Hour + Day), answer);
            DuelState waiting = _cloud.StateOf(Id(1));
            Assert.Equal(DuelStage.Waiting, waiting.Progress.Stage);
            Assert.False(waiting.Second.HasValue);
            Assert.Equal(Noon.ToUnixTimeSeconds(), _cloud.WaitingKeyOf(Id(1)));
            Assert.Equal(new OpenAttempt(elsewhere, DuelSeat.First), OpenOf(Two));
        }

        [Fact]
        public async Task When_another_call_of_the_player_opens_an_attempt_first_a_duel_this_call_opened_is_withdrawn()
        {
            DuelId elsewhere = Id(99);
            _cloud.BeforeNextRecordWrite(() => { });
            _cloud.BeforeNextRecordWrite(() => OpenElsewhere(One, elsewhere, Noon));

            string answer = await StartAsync(One, Noon);

            Assert.Equal(PlayingText(elsewhere, "first", Noon + Day), answer);
            Assert.Equal(DuelStage.Withdrawn, _cloud.StateOf(Id(1)).Progress.Stage);
            Assert.Equal(new OpenAttempt(elsewhere, DuelSeat.First), OpenOf(One));
        }

        [Fact]
        public async Task A_player_s_first_StartDuel_writes_their_record_before_the_write_that_opens_the_attempt()
        {
            _ = await StartAsync(One, Noon);

            Assert.Equal(
                new[] { "read record " + One, "write record " + One, "read league " + One, "write league " + One },
                _cloud.Calls.Take(4));
            Assert.Equal(2, _cloud.Calls.Count(call => call == "write record " + One));
        }

        [Fact]
        public async Task A_first_player_s_record_other_calls_change_before_every_write_of_the_end_is_brought_in_line_at_their_next_call()
        {
            _ = await WaitWithAWinAsync(One, Noon, Id(1));
            _ = await StartAsync(Two, Noon + Hour);
            _cloud.BeforeNextRecordWrite(() => { });
            for (int write = 0; write < Duels.RecordWriteAttempts; write++)
            {
                _cloud.BeforeNextRecordWrite(() => _cloud.ChangeRecord(One, record => record));
            }

            GameSession failed = FailedAlongALosingOrder();
            string answer = await SubmitAsync(Two, Noon + 2 * Hour, DuelRecordJson(failed, Id(1)));
            IReadOnlyList<DuelId> stillWaiting = _cloud.RecordOf(One).Waiting.ToList();
            string shown = await GetAsync(One, Noon + 3 * Hour);

            Assert.Contains("\"verdict\":\"ended\"", answer, StringComparison.Ordinal);
            Assert.Equal(new[] { Id(1) }, stillWaiting);
            DuelRating won = After(DuelOutcome.Won, Noon + 2 * Hour);
            string result = ResultText(
                Id(1), "won", WonPlay, PlayText("failed", failed.Peak.Bays.Value), NameOf(Two), (1500, DuelRatings.Shown(won.Value)), Noon + 2 * Hour, isNew: true);
            Assert.Equal(DuelsText(won, Noon + 2 * Hour, Noon + 3 * Hour, null, null, result), shown);
        }

        [Fact]
        public async Task Text_that_is_no_record_or_a_record_under_another_rules_version_or_of_no_duel_is_refused_before_any_duel_is_read()
        {
            ActionRecord<Exit> won = DuelRecordOf(WonAlongTheParPath(), Id(1));
            string text = Json(won);
            string padded = text + new string(' ', LotReplayValidator.MaxRecordLength + 1 - text.Length);
            LevelRef shipped = LevelOne.Value.Entry.Listing.TryGet(out LevelListing? listing)
                ? listing.Reference
                : throw new XunitException(CatalogueDescriptions.Entry(LevelOne.Value.Entry) + " is not listed.");

            await AssertRefusedAsync(One, Noon, "not a record", DuelRefusal.Malformed);
            await AssertRefusedAsync(One, Noon, "{}", DuelRefusal.Malformed);
            await AssertRefusedAsync(One, Noon, padded, DuelRefusal.Malformed);
            await AssertRefusedAsync(One, Noon, Json(won with { RulesVersion = won.RulesVersion + 1 }), DuelRefusal.UnsupportedVersion);
            await AssertRefusedAsync(One, Noon, Json(won with { Mode = PlayMode.Campaign }), DuelRefusal.NotDuel);
            await AssertRefusedAsync(One, Noon, Json(won with { Mode = PlayMode.DailyProof }), DuelRefusal.NotDuel);
            await AssertRefusedAsync(One, Noon, Json(won with { Level = shipped }), DuelRefusal.NotDuel);

            Assert.Empty(_cloud.Calls);
        }

        [Fact]
        public async Task A_duel_with_no_item_or_of_other_players_or_not_the_player_s_open_attempt_is_refused_as_an_unknown_duel()
        {
            _ = await StartAsync(One, Noon);
            string won = DuelRecordJson(WonAlongTheParPath(), Id(1));

            await AssertRefusedAsync(Two, Noon, won, DuelRefusal.UnknownDuel);
            await AssertRefusedAsync(One, Noon, DuelRecordJson(WonAlongTheParPath(), Id(7)), DuelRefusal.UnknownDuel);
            _cloud.ChangeRecord(One, record => record.Dropping(Id(1)));
            await AssertRefusedAsync(One, Noon, won, DuelRefusal.UnknownDuel);

            Assert.Equal(DuelStage.FirstPlaying, _cloud.StateOf(Id(1)).Progress.Stage);
        }

        [Fact]
        public async Task Another_board_s_fingerprint_is_refused_as_an_unknown_board()
        {
            _ = await StartAsync(One, Noon);
            ActionRecord<Exit> won = DuelRecordOf(WonAlongTheParPath(), Id(1));

            await AssertRefusedAsync(One, Noon, Json(won with { Level = won.Level with { Fingerprint = PoolBoards.Board(1).Fingerprint } }), DuelRefusal.UnknownBoard);
        }

        [Fact]
        public async Task A_second_record_of_an_attempt_is_refused_as_already_sent_and_one_at_its_deadline_as_too_late()
        {
            _ = await WaitWithAWinAsync(One, Noon, Id(1));
            _ = await StartAsync(Two, Noon + Hour);
            string record = DuelRecordJson(WonAlongTheParPath(), Id(1));

            await AssertRefusedAsync(One, Noon + Hour, DuelRecordJson(FailedAlongALosingOrder(), Id(1)), DuelRefusal.AlreadySent);
            await AssertRefusedAsync(Two, Noon + Hour + Day, record, DuelRefusal.TooLate);
            string lastSecond = await SubmitAsync(Two, Noon + Hour + Day - TimeSpan.FromSeconds(1), record);

            Assert.Contains("\"verdict\":\"ended\"", lastSecond, StringComparison.Ordinal);
        }

        [Fact]
        public async Task A_rewind_is_refused_as_an_invalid_replay_and_a_par_path_cut_short_as_not_finished_and_neither_changes_the_duel()
        {
            _ = await StartAsync(One, Noon);
            GameSession cutShort = PlayedAlong(ReadOnlyArray.CopyOf(LevelOneParPath.Value.Take(LevelOneParPath.Value.Count - 1)));

            await AssertRefusedAsync(One, Noon, DuelRecordJson(WonAfterARewind(), Id(1)), DuelRefusal.InvalidReplay);
            await AssertRefusedAsync(One, Noon, DuelRecordJson(cutShort, Id(1)), DuelRefusal.NotFinished);

            Assert.Equal(DuelStage.FirstPlaying, _cloud.StateOf(Id(1)).Progress.Stage);
            Assert.Equal(new OpenAttempt(Id(1), DuelSeat.First), OpenOf(One));
        }

        [Fact]
        public async Task GetDuel_answers_a_closed_duel_s_replays_to_its_two_players_and_unknown_to_anyone_else()
        {
            string firstRecord = await WaitWithAWinAsync(One, Noon, Id(1));
            string whileOpen = await ReplaysAsync(One, Noon, Id(1).Hex);
            _ = await StartAsync(Two, Noon + Hour);
            string secondRecord = DuelRecordJson(FailedAlongALosingOrder(), Id(1));
            _ = await SubmitAsync(Two, Noon + 2 * Hour, secondRecord);

            Assert.Equal(Unknown, whileOpen);
            Assert.Equal(ReplaysText(firstRecord, secondRecord), await ReplaysAsync(One, Noon + 3 * Hour, Id(1).Hex));
            Assert.Equal(ReplaysText(secondRecord, firstRecord), await ReplaysAsync(Two, Noon + 3 * Hour, Id(1).Hex));
            Assert.Equal(Unknown, await ReplaysAsync(Three, Noon + 3 * Hour, Id(1).Hex));
            Assert.Equal(Unknown, await ReplaysAsync(One, Noon + 3 * Hour, Id(7).Hex));
            Assert.Equal(Unknown, await ReplaysAsync(One, Noon + 3 * Hour, "not a duel"));
        }

        [Fact]
        public async Task A_void_duel_s_replays_hold_the_player_s_own_record_alone()
        {
            string record = await WaitWithAWinAsync(One, Noon, Id(1));

            string answer = await ReplaysAsync(One, Noon + Week, Id(1).Hex);

            Assert.Equal("{\"state\":\"replays\",\"mine\":" + JsonConvert.ToString(record) + "}", answer);
        }

        [Fact]
        public async Task BlockOpponent_blocks_a_result_s_opponent_once_and_answers_unknown_for_a_void_result_or_any_other_duel()
        {
            await PlayToAnEndAsync(One, Two, Noon);
            _ = await WaitWithAWinAsync(One, Noon + 3 * Hour, Id(2));
            _ = await GetAsync(One, Noon + 3 * Hour + Week);

            Assert.Equal(Unknown, await BlockAsync(One, Noon + 4 * Hour + Week, "not a duel"));
            Assert.Equal(Unknown, await BlockAsync(One, Noon + 4 * Hour + Week, Id(7).Hex));
            Assert.Equal(Unknown, await BlockAsync(Three, Noon + 4 * Hour + Week, Id(1).Hex));
            Assert.Equal(Unknown, await BlockAsync(One, Noon + 4 * Hour + Week, Id(2).Hex));
            Assert.Equal(Blocked, await BlockAsync(One, Noon + 4 * Hour + Week, Id(1).Hex));
            Assert.Equal(Blocked, await BlockAsync(One, Noon + 5 * Hour + Week, Id(1).Hex));

            Assert.Equal(new[] { Two }, _cloud.RecordOf(One).Blocked);
            Assert.Empty(_cloud.RecordOf(Two).Blocked);
        }

        /// <summary>The first player opens a duel at the moment and sends a win along the par path, which then waits; the record sent.</summary>
        private async Task<string> WaitWithAWinAsync(string player, DateTimeOffset at, DuelId expected, bool takes = false)
        {
            string started = await StartAsync(player, at);
            Assert.Equal(PlayingText(expected, takes ? "second" : "first", at + Day), started);
            if (takes)
            {
                return string.Empty;
            }

            string record = DuelRecordJson(WonAlongTheParPath(), expected);
            Assert.Equal(WaitedText(expected, WonPlay, at), await SubmitAsync(player, at, record));
            return record;
        }

        /// <summary>Duel 1: the first player wins at noon, the second takes it an hour later and fails an hour after that.</summary>
        private async Task PlayToAnEndAsync(string first, string second, DateTimeOffset noon)
        {
            _ = await WaitWithAWinAsync(first, noon, Id(1));
            Assert.Equal(PlayingText(Id(1), "second", noon + Hour + Day), await StartAsync(second, noon + Hour));
            Assert.Contains(
                "\"verdict\":\"ended\"", await SubmitAsync(second, noon + 2 * Hour, DuelRecordJson(FailedAlongALosingOrder(), Id(1))), StringComparison.Ordinal);
        }

        /// <summary>Another call of the player opening an attempt of theirs first: its duel's item, and the record that holds it open.</summary>
        private void OpenElsewhere(string player, DuelId duel, DateTimeOffset at)
        {
            _cloud.WriteDuel(duel, DuelState.Opened(DuelKind.Rated, new DuelSide(player, NameOf(player), DuelRatings.Start), at), BoardOne);
            _cloud.ChangeRecord(player, record => record.Opening(new OpenAttempt(duel, DuelSeat.First)));
        }

        private async Task<string> StartAsync(string player, DateTimeOffset now) =>
            Read(AnswerText(await DuelsOf(player, now).StartAsync()), DuelAnswerJson.ReadStart);

        private async Task<string> SubmitAsync(string player, DateTimeOffset now, string record) =>
            Read(AnswerText(await DuelsOf(player, now).SubmitAsync(record)), DuelAnswerJson.ReadRecordAnswer);

        private async Task<string> GetAsync(string player, DateTimeOffset now) =>
            Read(AnswerText(await DuelsOf(player, now).GetAsync()), DuelAnswerJson.ReadDuels);

        private async Task<string> ReplaysAsync(string player, DateTimeOffset now, string duel) =>
            Read(AnswerText(await DuelsOf(player, now).ReplaysAsync(duel)), DuelAnswerJson.ReadReplays);

        private async Task<string> BlockAsync(string player, DateTimeOffset now, string duel) =>
            Read(AnswerText(await DuelsOf(player, now).BlockAsync(duel)), DuelAnswerJson.ReadBlock);

        private async Task AssertRefusedAsync(string player, DateTimeOffset now, string record, DuelRefusal reason) =>
            Assert.Equal("{\"verdict\":\"refused\",\"refusal\":\"" + DuelAnswerJson.NameOf(reason) + "\"}", await SubmitAsync(player, now, record));

        private Duels DuelsOf(string player, DateTimeOffset now)
        {
            var clock = new FixedTimeProvider(now);
            return new Duels(_cloud, new DuelPool(_pool, _spread, clock), player, clock, _names, () => Id(++_idsGiven));
        }

        private LeagueName NameOf(string player) =>
            _cloud.LeagueRecordOf(player).Name.TryGet(out LeagueName name) ? name : throw new XunitException(player + " has no name.");

        private OpenAttempt OpenOf(string player) =>
            _cloud.RecordOf(player).Open.TryGet(out OpenAttempt? open) ? open : throw new XunitException(player + " has no open attempt.");

        private DuelSide SecondOf(DuelId duel) =>
            _cloud.StateOf(duel).Second.TryGet(out DuelSide? second) ? second : throw new XunitException(duel + " has no second player.");

        private string Sent(DuelId duel, DuelSeat seat) =>
            _cloud.SentRecordOf(duel, seat).TryGet(out string? record) ? record : throw new XunitException(duel + " keeps no record of that seat.");

        /// <summary>The phone's reader of the answer reads it: the answer, as text.</summary>
        private static string Read<T>(string answer, Func<string, FileLoadResult<T>> read)
            where T : class =>
            read("{\"output\":" + answer + "}") switch
            {
                FileLoadResult<T>.Loaded => answer,
                FileLoadResult<T>.Invalid invalid => throw new XunitException(
                    answer + " does not read: " + string.Join("; ", invalid.Problems.Select(problem => problem.Path + " " + problem.Message))),
                var other => throw new XunitException(answer + " reads as " + other.GetType().Name + "."),
            };

        /// <summary>A rating that changed once from the start rating at the moment, against a player at the start rating.</summary>
        private static DuelRating After(DuelOutcome outcome, DateTimeOffset at) =>
            DuelRatings.After(DuelRatings.Start, Option.None<DateTimeOffset>(), Glicko2Game.Against(DuelRatings.Start, outcome), at);

        /// <summary>A record of a player rated so, settled, whose rating last changed at the moment.</summary>
        private static DuelRecord Rated(int value, DateTimeOffset changed) => DuelRecord.FromJson(JObject.Parse(
            "{\"v\":1,\"rating\":{\"value\":" + N(value) + ".0,\"deviation\":60.0,\"volatility\":0.06},\"changed\":"
            + changed.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture) + ",\"waiting\":[],\"results\":[],\"blocked\":[]}"));

        private static (int Before, int After) ChangeOf(KeptDuel kept) =>
            kept.Rating.TryGet(out DuelRatingChange change) ? (change.Before, change.After) : throw new XunitException(kept.Duel + " changed no rating.");

        private RatingValue RatingOf(string player) => _cloud.RecordOf(player).Rating.Value;

        private static DateTimeOffset ChangedOf(DuelRecord record) =>
            record.Changed.TryGet(out DateTimeOffset changed) ? changed : throw new XunitException("The rating never changed.");

        private static T Some<T>(Option<T> value) => value.TryGet(out T? some) ? some : throw new XunitException("Nothing where something was expected.");

        private static GameSession WonAlongTheParPath()
        {
            GameSession session = PlayedAlong(LevelOneParPath.Value);
            Assert.IsType<Outcome.Won>(session.Outcome);
            Assert.Equal(Par, session.Peak.Bays.Value);
            return session;
        }

        private static GameSession FailedAlongALosingOrder()
        {
            var session = new GameSession(LevelOne.Value.Entry);
            LosingOrders.Play(session, LosingOrders.For(LevelOne.Value.Entry));
            Assert.IsType<Outcome.Failed>(session.Outcome);
            return session;
        }

        /// <summary>Level 1 lost along a losing order, every move of it taken back, then won along its par path.</summary>
        private static GameSession WonAfterARewind()
        {
            GameSession session = FailedAlongALosingOrder();
            Assert.True(session.Rewind(new MoveCount(LosingOrders.For(LevelOne.Value.Entry).Count)));
            foreach (Exit exit in LevelOneParPath.Value)
            {
                _ = session.Tap(exit.Piece);
            }

            Assert.IsType<Outcome.Won>(session.Outcome);
            return session;
        }

        private static GameSession PlayedAlong(ReadOnlyArray<Exit> path)
        {
            var session = new GameSession(LevelOne.Value.Entry);
            foreach (Exit exit in path)
            {
                _ = session.Tap(exit.Piece);
            }

            return session;
        }

        /// <summary>The record of the session as the record of an attempt at the duel, on Level 1's board.</summary>
        private static string DuelRecordJson(GameSession session, DuelId duel) => Json(DuelRecordOf(session, duel));

        /// <summary>The session's record moved to the duel's level, named with Level 1's board's fingerprint, in Competitive mode.</summary>
        private static ActionRecord<Exit> DuelRecordOf(GameSession session, DuelId duel)
        {
            ActionRecord<Exit> record = session.Record.TryGet(out ActionRecord<Exit>? made)
                ? made
                : throw new XunitException(CatalogueDescriptions.Entry(session.Entry) + " makes no record.");
            return record with { Mode = PlayMode.Competitive, Level = new LevelRef(DuelLevel.PackOf(duel), DuelLevel.LevelOf(duel), BoardOne.Fingerprint) };
        }

        private static string Json(ActionRecord<Exit> record) => RecordJson.Write(record, ExitJson.Instance);

        private static DuelId Id(int number) =>
            DuelId.Parse(number.ToString("x32", CultureInfo.InvariantCulture)).TryGet(out DuelId? duel) ? duel : throw new XunitException(number + " gives no id.");

        private static string PlayingText(DuelId duel, string seat, DateTimeOffset due) =>
            "{\"state\":\"playing\",\"attempt\":" + AttemptText(duel, seat, due) + "}";

        private static string AttemptText(DuelId duel, string seat, DateTimeOffset due) =>
            "{\"duel\":\"" + duel.Hex + "\",\"seat\":\"" + seat + "\",\"text\":" + JsonConvert.ToString(BoardOne.Text) + ",\"par\":" + N(Par)
            + ",\"due\":\"" + Time(due) + "\"}";

        private static string WaitedText(DuelId duel, string mine, DateTimeOffset since) =>
            "{\"verdict\":\"waiting\",\"waiting\":" + WaitingText(duel, mine, since) + "}";

        private static string WaitingText(DuelId duel, string mine, DateTimeOffset since) =>
            "{\"duel\":\"" + duel.Hex + "\",\"mine\":" + mine + ",\"since\":\"" + Time(since) + "\"}";

        private static string EndedText(string result, Option<string> replay) =>
            "{\"verdict\":\"ended\",\"result\":" + result + (replay.TryGet(out string? record) ? ",\"replay\":" + JsonConvert.ToString(record) : string.Empty) + "}";

        private static string EndedText(string result, string replay) => EndedText(result, Option.Some(replay));

        private static string ResultText(
            DuelId duel, string outcome, string mine, string theirs, LeagueName opponent, (int Before, int After) rating, DateTimeOffset at, bool isNew) =>
            "{\"duel\":\"" + duel.Hex + "\",\"outcome\":\"" + outcome + "\",\"mine\":" + mine + ",\"theirs\":" + theirs
            + ",\"opponent\":[" + N(opponent.First) + "," + N(opponent.Second) + "],\"rating\":{\"before\":" + N(rating.Before) + ",\"after\":" + N(rating.After)
            + "},\"at\":\"" + Time(at) + "\"" + (isNew ? ",\"new\":true" : string.Empty) + "}";

        /// <summary>GetDuels' answer at the moment, for a player rated so whose rating last changed at the moment given.</summary>
        private static string DuelsText(DuelRating rating, DateTimeOffset changed, DateTimeOffset now, string? attempt, string? waiting, string result)
        {
            bool provisional = DuelRatings.IsProvisional(DuelRatings.DeviationAt(rating, Option.Some(changed), now));
            return "{\"rating\":" + N(DuelRatings.Shown(rating.Value)) + ",\"provisional\":" + (provisional ? "true" : "false")
                + (attempt is null ? string.Empty : ",\"open\":" + attempt)
                + ",\"waiting\":[" + (waiting ?? string.Empty) + "],\"results\":[" + result + "]}";
        }

        private static string ReplaysText(string mine, string theirs) =>
            "{\"state\":\"replays\",\"mine\":" + JsonConvert.ToString(mine) + ",\"theirs\":" + JsonConvert.ToString(theirs) + "}";

        private static string PlayText(string end, int peak) => "{\"end\":\"" + end + "\",\"peak\":" + N(peak) + ",\"par\":" + N(Par) + "}";

        private static string UnsentPlay => "{\"end\":\"unsent\"}";

        private static string AnswerText(object answer) => JsonConvert.SerializeObject(answer);

        private static string Time(DateTimeOffset moment) => DuelTimes.Text(moment);

        private static string N(int value) => value.ToString(CultureInfo.InvariantCulture);
    }
}
