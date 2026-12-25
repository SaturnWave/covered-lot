using System;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Online;
using CoveredLot.Core.Session;
using CoveredLot.Core.Tests.Support;
using CoveredLotCloud;
using Newtonsoft.Json;
using PuzzleCore;
using PuzzleCore.Jam;
using PuzzleCore.Randomness;
using PuzzleCore.Records;
using PuzzleCore.Rules;
using PuzzleCore.Validation;
using Xunit;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The Daily Lot's server side (Q182), on a Cloud Save kept in memory. GetDaily serves the pool's board of the server's
    /// UTC day, or says the pool has none, and a player's first call of the day opens their counted attempt, which the day's
    /// figures count once; a call that only looks opens none. SubmitDaily counts that attempt's record, won, failed or
    /// conceded, at the peak its replay reaches, with the board's par, in the player's record and then in the day's figures,
    /// and GetDaily then answers with the result and the figures. A record is refused at the first check it fails, in
    /// DailyRefusal's order, and a refused record changes nothing; a day after today is refused before the pool is read. A day's attempt is taken until the
    /// next UTC day ends. A call adds to one part of the day's figures and answers with every part added up (Q185); when
    /// another call writes that part first, it waits and tries another part, up to a set number of tries. A record another
    /// call writes first is read again and redone, and a wrong par in the pool fails the call.
    /// </summary>
    public sealed class DailyLotTests
    {
        private const string Player = "player-of-the-test";
        private const string OtherPlayer = "other-player-of-the-test";

        /// <summary>Noon of the test's today, in UTC.</summary>
        private static readonly DateTimeOffset Noon = new(2026, 12, 17, 12, 0, 0, TimeSpan.Zero);

        /// <summary>The first instant of the test's tomorrow, in UTC.</summary>
        private static readonly DateTimeOffset Midnight = new(2026, 12, 18, 0, 0, 0, TimeSpan.Zero);

        private static readonly DailyDay TwoDaysAgo = Day("2026-12-15");
        private static readonly DailyDay Yesterday = Day("2026-12-16");
        private static readonly DailyDay Today = Day("2026-12-17");
        private static readonly DailyDay Tomorrow = Day("2026-12-18");

        /// <summary>Form A's Level 1, which the sessions play and whose board the pool serves.</summary>
        private static readonly Lazy<ListedLevel> LevelOne = new(() => ShippedCatalogue.Listed()[0]);

        private static readonly Lazy<PoolBoard> LevelOneBoard = new(() => PoolBoard.Of(
            ShippedLevels.Text(LevelOne.Value.Presentation.Level.Value), PoolBoards.ParOf(LevelOne.Value.Presentation)));

        private static readonly Lazy<ReadOnlyArray<Exit>> LevelOneParPath = new(() =>
            LotSolver.PeakPar(LevelOne.Value.Entry.Level, LevelOne.Value.Entry.Level.Bays.AsCapacity, LotBudgets.PeakPar) is PeakParResult.Found found
                ? found.Path
                : throw new XunitException("No par path through " + CatalogueDescriptions.Entry(LevelOne.Value.Entry) + "."));

        private readonly MemoryDailyCloud _cloud = new();

        /// <summary>The spread of the calls' writes of the figures: every call starts at part 3, unless a test sets others.</summary>
        private ScriptedPartSpread _spread = new(Part(3));

        private static PoolBoard BoardOne => LevelOneBoard.Value;

        private static int Par => BoardOne.Par.Bays.Value;

        [Fact]
        public async Task With_no_board_today_GetDaily_says_so_and_opens_nothing()
        {
            _cloud.Pool(Yesterday, BoardOne);

            GetDailyAnswer answer = await OpenAsync(Noon);

            Assert.Equal("{\"state\":\"no-board\"}", AnswerText(answer));
            Assert.Equal(StoredText(PlayerDaily.None), StoredText(_cloud.RecordOf(Player)));
            Assert.Equal(0, _cloud.FiguresOn(Yesterday).Opened);
        }

        [Fact]
        public async Task The_first_GetDaily_of_the_day_opens_the_counted_attempt_and_the_figures_count_it_once()
        {
            _cloud.Pool(Today, BoardOne);

            GetDailyAnswer first = await OpenAsync(Noon);
            GetDailyAnswer second = await OpenAsync(Noon.AddHours(1));

            Assert.Equal(OpenText(Today), AnswerText(first));
            Assert.Equal(OpenText(Today), AnswerText(second));
            Assert.Equal(1, _cloud.FiguresOn(Today).Opened);
            Assert.Equal("{\"v\":1,\"days\":{\"2026-12-17\":{\"state\":\"opened\"}}}", StoredText(_cloud.RecordOf(Player)));
        }

        [Fact]
        public async Task A_look_at_a_counted_day_answers_as_GetDaily_does_and_writes_nothing()
        {
            _cloud.Pool(Today, BoardOne);
            _ = await OpenAsync(Noon);
            _ = await SubmitAsync(Noon.AddMinutes(3), DailyRecord(WonAlongTheParPath(), Today));
            string before = _cloud.Contents();

            GetDailyAnswer look = await LotOf(Noon.AddMinutes(4), Player).LookAsync();

            Assert.Equal(AnswerText(await OpenAsync(Noon.AddMinutes(4))), AnswerText(look));
            Assert.StartsWith("{\"state\":\"counted\"", AnswerText(look), StringComparison.Ordinal);
            Assert.Equal(before, _cloud.Contents());
        }

        [Fact]
        public async Task A_look_at_a_day_without_a_counted_attempt_holds_no_board_and_opens_nothing()
        {
            _cloud.Pool(Today, BoardOne);
            _cloud.Pool(Tomorrow, BoardOne);

            string before = _cloud.Contents();
            GetDailyAnswer unopened = await LotOf(Noon, Player).LookAsync();
            string afterTheLook = _cloud.Contents();
            _ = await OpenAsync(Noon);
            GetDailyAnswer opened = await LotOf(Noon, Player).LookAsync();
            _ = await SubmitAsync(Noon, DailyRecord(WonAlongTheParPath(), Today));
            GetDailyAnswer theDayAfter = await LotOf(Midnight, Player).LookAsync();

            Assert.All(new[] { unopened, opened, theDayAfter }, answer => Assert.Equal("{\"state\":\"no-board\"}", AnswerText(answer)));
            Assert.Equal(before, afterTheLook);
            Assert.Equal(0, _cloud.FiguresOn(Tomorrow).Opened);
            Assert.Equal(1, _cloud.FiguresOn(Today).Opened);
        }

        [Fact]
        public async Task The_day_turns_at_midnight_UTC_whatever_offset_the_clock_reads_in()
        {
            _cloud.Pool(Today, BoardOne);
            _cloud.Pool(Tomorrow, BoardOne);

            GetDailyAnswer lastOfToday = await OpenAsync(Midnight.AddTicks(-1));
            GetDailyAnswer pastMidnightInUtcPlusThree = await OpenAsync(new DateTimeOffset(2026, 12, 18, 2, 59, 59, TimeSpan.FromHours(3)));
            GetDailyAnswer firstOfTomorrow = await OpenAsync(Midnight.ToOffset(TimeSpan.FromHours(3)));

            Assert.Equal(OpenText(Today), AnswerText(lastOfToday));
            Assert.Equal(OpenText(Today), AnswerText(pastMidnightInUtcPlusThree));
            Assert.Equal(OpenText(Tomorrow), AnswerText(firstOfTomorrow));
            Assert.Equal(1, _cloud.FiguresOn(Today).Opened);
            Assert.Equal(1, _cloud.FiguresOn(Tomorrow).Opened);
        }

        [Fact]
        public async Task A_par_path_s_record_is_counted_as_won_at_the_par_and_GetDaily_then_answers_with_the_result_and_the_figures()
        {
            _cloud.Pool(Today, BoardOne);
            _ = await OpenAsync(Noon);
            GameSession won = WonAlongTheParPath();

            SubmitDailyAnswer counted = await SubmitAsync(Noon.AddMinutes(3), DailyRecord(won, Today));
            GetDailyAnswer afterwards = await OpenAsync(Noon.AddMinutes(4));

            string figures = FiguresText(opened: 1, won: 1, failed: 0, conceded: 0, "{\"" + N(Par) + "\":1}");
            Assert.Equal(Par, won.Peak.Bays.Value);
            Assert.Equal(CountedText("won", Par, figures), AnswerText(counted));
            Assert.Equal(CountedDailyText(Today, "won", Par, figures), AnswerText(afterwards));
            Assert.Equal("{\"v\":1,\"days\":{\"2026-12-17\":{\"state\":\"won\",\"peak\":" + N(Par) + ",\"par\":" + N(Par) + "}}}",
                StoredText(_cloud.RecordOf(Player)));
        }

        [Fact]
        public async Task A_lost_attempt_is_counted_as_failed_and_a_given_up_one_as_conceded_each_at_its_session_s_peak()
        {
            _cloud.Pool(Today, BoardOne);
            _ = await OpenAsync(Noon);
            _ = await OpenAsync(Noon, OtherPlayer);
            GameSession failed = FailedAlongALosingOrder();
            GameSession conceded = ConcededAfterOneMove();

            SubmitDailyAnswer failedAnswer = await SubmitAsync(Noon, DailyRecord(failed, Today));
            SubmitDailyAnswer concededAnswer = await SubmitAsync(Noon, DailyRecord(conceded, Today), OtherPlayer);

            Assert.Equal(CountedText("failed", failed.Peak.Bays.Value, FiguresText(2, 0, 1, 0, "{}")), AnswerText(failedAnswer));
            Assert.Equal(CountedText("conceded", conceded.Peak.Bays.Value, FiguresText(2, 0, 1, 1, "{}")), AnswerText(concededAnswer));
        }

        [Fact]
        public async Task A_second_record_of_the_day_is_refused_as_already_counted_and_changes_nothing()
        {
            _cloud.Pool(Today, BoardOne);
            _ = await OpenAsync(Noon);
            _ = await SubmitAsync(Noon, DailyRecord(FailedAlongALosingOrder(), Today));

            await AssertRefusedAsync(Noon, DailyRecord(WonAlongTheParPath(), Today), DailyRefusal.AlreadyCounted);
        }

        [Fact]
        public async Task A_day_s_attempt_is_taken_until_the_next_UTC_day_ends_in_that_day_s_figures()
        {
            _cloud.Pool(Yesterday, BoardOne);
            _ = await OpenAsync(Noon.AddDays(-1));
            string record = DailyRecord(WonAlongTheParPath(), Yesterday);

            await AssertRefusedAsync(Midnight, record, DailyRefusal.TooLate);
            SubmitDailyAnswer lastMoment = await SubmitAsync(Midnight.AddTicks(-1), record);

            Assert.Equal(CountedText("won", Par, FiguresText(1, 1, 0, 0, "{\"" + N(Par) + "\":1}")), AnswerText(lastMoment));
        }

        [Fact]
        public async Task Text_that_is_no_record_or_is_longer_than_the_validator_reads_is_refused_as_malformed()
        {
            _cloud.Pool(Today, BoardOne);
            _ = await OpenAsync(Noon);
            string won = DailyRecord(WonAlongTheParPath(), Today);
            string padded = won + new string(' ', LotReplayValidator.MaxRecordLength + 1 - won.Length);

            await AssertRefusedAsync(Noon, "not a record", DailyRefusal.Malformed);
            await AssertRefusedAsync(Noon, "{}", DailyRefusal.Malformed);
            await AssertRefusedAsync(Noon, padded, DailyRefusal.Malformed);
            Assert.Contains("\"verdict\":\"counted\"", AnswerText(await SubmitAsync(Noon, won)), StringComparison.Ordinal);
        }

        [Fact]
        public async Task A_record_under_another_rules_version_is_refused_as_an_unsupported_version()
        {
            _cloud.Pool(Today, BoardOne);
            _ = await OpenAsync(Noon);
            ActionRecord<Exit> won = DailyRecordOf(WonAlongTheParPath(), Today);

            await AssertRefusedAsync(Noon, Json(won with { RulesVersion = won.RulesVersion + 1 }), DailyRefusal.UnsupportedVersion);
        }

        [Fact]
        public async Task A_record_in_another_mode_or_of_a_level_that_is_not_a_day_s_is_refused_as_not_daily()
        {
            _cloud.Pool(Today, BoardOne);
            _ = await OpenAsync(Noon);
            ActionRecord<Exit> won = DailyRecordOf(WonAlongTheParPath(), Today);
            LevelRef shipped = LevelOne.Value.Entry.Listing.TryGet(out LevelListing? listing)
                ? listing.Reference
                : throw new XunitException(CatalogueDescriptions.Entry(LevelOne.Value.Entry) + " is not listed.");
            LevelId slotOne = LevelId.For(won.Level.Pack, new LevelIndex(1)).TryGet(out LevelId id) ? id : throw new XunitException("No slot 1.");

            await AssertRefusedAsync(Noon, Json(won with { Mode = PlayMode.Campaign }), DailyRefusal.NotDaily);
            await AssertRefusedAsync(Noon, Json(won with { Mode = PlayMode.Competitive }), DailyRefusal.NotDaily);
            await AssertRefusedAsync(Noon, Json(won with { Level = shipped }), DailyRefusal.NotDaily);
            await AssertRefusedAsync(Noon, Json(won with { Level = won.Level with { Level = slotOne } }), DailyRefusal.NotDaily);
        }

        [Fact]
        public async Task A_day_after_today_is_refused_as_an_unknown_board_before_the_pool_is_read()
        {
            _cloud.Pool(Today, BoardOne);
            _cloud.Pool(Tomorrow, BoardOne);
            _ = await OpenAsync(Noon);
            int readsBefore = _cloud.BoardReads.Count;

            await AssertRefusedAsync(Noon, DailyRecord(WonAlongTheParPath(), Tomorrow), DailyRefusal.UnknownBoard);

            Assert.Equal(readsBefore, _cloud.BoardReads.Count);
        }

        [Fact]
        public async Task A_day_the_pool_holds_no_board_for_or_another_level_s_fingerprint_is_refused_as_an_unknown_board()
        {
            _cloud.Pool(Today, BoardOne);
            _ = await OpenAsync(Noon);
            ActionRecord<Exit> won = DailyRecordOf(WonAlongTheParPath(), Today);
            LevelFingerprint levelTwo = PoolBoards.Board(1).Fingerprint;

            Assert.NotEqual(BoardOne.Fingerprint, levelTwo);
            await AssertRefusedAsync(Noon, DailyRecord(WonAlongTheParPath(), Yesterday), DailyRefusal.UnknownBoard);
            await AssertRefusedAsync(Noon, Json(won with { Level = won.Level with { Fingerprint = levelTwo } }), DailyRefusal.UnknownBoard);
        }

        [Fact]
        public async Task A_record_of_a_day_the_player_did_not_open_is_refused_as_not_opened()
        {
            _cloud.Pool(Yesterday, BoardOne);
            _cloud.Pool(Today, BoardOne);
            _ = await OpenAsync(Noon.AddDays(-1));

            await AssertRefusedAsync(Noon, DailyRecord(WonAlongTheParPath(), Today), DailyRefusal.NotOpened);
            await AssertRefusedAsync(Noon, DailyRecord(WonAlongTheParPath(), Today), DailyRefusal.NotOpened, OtherPlayer);
        }

        [Fact]
        public async Task A_rewind_or_a_vehicle_that_leaves_twice_is_refused_as_an_invalid_replay()
        {
            _cloud.Pool(Today, BoardOne);
            _ = await OpenAsync(Noon);
            ActionRecord<Exit> won = DailyRecordOf(WonAlongTheParPath(), Today);
            ActionRecord<Exit> twice = won with { Actions = ReadOnlyArray.CopyOf(won.Actions.Take(1).Concat(won.Actions)) };

            await AssertRefusedAsync(Noon, DailyRecord(WonAfterARewind(), Today), DailyRefusal.InvalidReplay);
            await AssertRefusedAsync(Noon, Json(twice), DailyRefusal.InvalidReplay);
        }

        [Fact]
        public async Task A_par_path_cut_short_of_its_last_exit_is_refused_as_not_finished()
        {
            _cloud.Pool(Today, BoardOne);
            _ = await OpenAsync(Noon);
            GameSession cutShort = PlayedAlong(ReadOnlyArray.CopyOf(LevelOneParPath.Value.Take(LevelOneParPath.Value.Count - 1)));

            Assert.IsType<Outcome.InPlay>(cutShort.Outcome);
            await AssertRefusedAsync(Noon, DailyRecord(cutShort, Today), DailyRefusal.NotFinished);
        }

        [Fact]
        public async Task Each_refusal_is_the_first_check_the_record_fails_in_DailyRefusal_s_order()
        {
            _cloud.Pool(Today, BoardOne);
            _ = await OpenAsync(Noon, OtherPlayer);
            _ = await SubmitAsync(Noon, DailyRecord(FailedAlongALosingOrder(), Today), OtherPlayer);
            ActionRecord<Exit> won = DailyRecordOf(WonAlongTheParPath(), Today);
            ActionRecord<Exit> rewound = DailyRecordOf(WonAfterARewind(), Today);
            ActionRecord<Exit> twoDaysAgo = DailyRecordOf(WonAlongTheParPath(), TwoDaysAgo);
            LevelFingerprint levelTwo = PoolBoards.Board(1).Fingerprint;

            await AssertRefusedAsync(Noon, Json(won with { RulesVersion = won.RulesVersion + 1, Mode = PlayMode.Campaign }), DailyRefusal.UnsupportedVersion);
            await AssertRefusedAsync(Noon, Json(twoDaysAgo with { Mode = PlayMode.Campaign }), DailyRefusal.NotDaily);
            await AssertRefusedAsync(Noon, Json(twoDaysAgo with { Level = twoDaysAgo.Level with { Fingerprint = levelTwo } }), DailyRefusal.TooLate);
            await AssertRefusedAsync(Noon, Json(rewound with { Level = rewound.Level with { Fingerprint = levelTwo } }), DailyRefusal.UnknownBoard);
            await AssertRefusedAsync(Noon, Json(rewound), DailyRefusal.NotOpened);
            await AssertRefusedAsync(Noon, Json(rewound), DailyRefusal.AlreadyCounted, OtherPlayer);
            _ = await OpenAsync(Noon);
            await AssertRefusedAsync(Noon, Json(rewound with { Actions = ReadOnlyArray.CopyOf(rewound.Actions.Take(rewound.Actions.Count - 1)) }), DailyRefusal.InvalidReplay);
        }

        [Fact]
        public async Task Each_call_writes_the_part_it_picks_and_answers_with_every_part_added_up()
        {
            _cloud.Pool(Today, BoardOne);
            _spread = new ScriptedPartSpread(Part(5), Part(2));
            _ = await OpenAsync(Noon, OtherPlayer);
            _ = await OpenAsync(Noon);

            SubmitDailyAnswer counted = await SubmitAsync(Noon, DailyRecord(WonAlongTheParPath(), Today));
            GetDailyAnswer afterwards = await OpenAsync(Noon);

            string figures = FiguresText(2, 1, 0, 0, "{\"" + N(Par) + "\":1}");
            Assert.Equal(CountedText("won", Par, figures), AnswerText(counted));
            Assert.Equal(CountedDailyText(Today, "won", Par, figures), AnswerText(afterwards));
            Assert.Equal(new[] { Part(5), Part(2), Part(2) }, _cloud.PartWrites);
            Assert.Equal(PartText(1, 0, "{}"), StoredText(_cloud.PartOn(Today, Part(5))));
            Assert.Equal(PartText(1, 1, "{\"" + N(Par) + "\":1}"), StoredText(_cloud.PartOn(Today, Part(2))));
            Assert.Empty(_spread.Pauses);
        }

        [Fact]
        public async Task A_result_counts_in_the_part_its_call_picks_whichever_part_holds_its_opening()
        {
            _cloud.Pool(Today, BoardOne);
            _spread = new ScriptedPartSpread(Part(3), Part(6));
            _ = await OpenAsync(Noon);

            SubmitDailyAnswer counted = await SubmitAsync(Noon, DailyRecord(WonAlongTheParPath(), Today));

            Assert.Equal(CountedText("won", Par, FiguresText(1, 1, 0, 0, "{\"" + N(Par) + "\":1}")), AnswerText(counted));
            Assert.Equal(PartText(1, 0, "{}"), StoredText(_cloud.PartOn(Today, Part(3))));
            Assert.Equal(PartText(0, 1, "{\"" + N(Par) + "\":1}"), StoredText(_cloud.PartOn(Today, Part(6))));
        }

        [Theory]
        [InlineData(1)]
        [InlineData(DailyLot.FiguresWriteAttempts - 1)]
        public async Task A_part_another_call_writes_first_sends_the_call_on_to_another_part_after_a_pause(int writtenFirst)
        {
            _cloud.Pool(Today, BoardOne);
            for (int write = 0; write < writtenFirst; write++)
            {
                _cloud.BeforeNextFiguresWrite(part => _cloud.ChangePart(Today, part, other => other.WithOneMoreOpened()));
            }

            Assert.Equal(OpenText(Today), AnswerText(await OpenAsync(Noon)));
            Assert.Equal(writtenFirst + 1, _cloud.FiguresOn(Today).Opened);
            Assert.Equal(Enumerable.Range(3, writtenFirst + 1).Select(part => Part(part % PartNumber.Count)), _cloud.PartWrites);
            Assert.Equal(Enumerable.Range(1, writtenFirst), _spread.Pauses);
        }

        [Fact]
        public async Task A_count_another_call_beats_to_its_part_is_redone_in_another_part_and_answers_every_part_added_up()
        {
            _cloud.Pool(Today, BoardOne);
            _ = await OpenAsync(Noon);
            _cloud.BeforeNextFiguresWrite(part => _cloud.ChangePart(Today, part, other => other.WithOneMoreOpened()));

            SubmitDailyAnswer counted = await SubmitAsync(Noon, DailyRecord(WonAlongTheParPath(), Today));

            Assert.Equal(CountedText("won", Par, FiguresText(2, 1, 0, 0, "{\"" + N(Par) + "\":1}")), AnswerText(counted));
            Assert.Equal(PartText(2, 0, "{}"), StoredText(_cloud.PartOn(Today, Part(3))));
            Assert.Equal(PartText(0, 1, "{\"" + N(Par) + "\":1}"), StoredText(_cloud.PartOn(Today, Part(4))));
        }

        [Fact]
        public async Task Parts_other_calls_write_first_at_every_try_fail_the_call_before_the_player_s_record_is_written()
        {
            _cloud.Pool(Today, BoardOne);
            for (int write = 0; write < DailyLot.FiguresWriteAttempts; write++)
            {
                _cloud.BeforeNextFiguresWrite(part => _cloud.ChangePart(Today, part, other => other.WithOneMoreOpened()));
            }

            _ = await Assert.ThrowsAsync<InvalidOperationException>(() => OpenAsync(Noon));

            Assert.Equal(StoredText(PlayerDaily.None), StoredText(_cloud.RecordOf(Player)));
            Assert.Equal(DailyLot.FiguresWriteAttempts, _cloud.FiguresOn(Today).Opened);
            Assert.Equal(DailyLot.FiguresWriteAttempts - 1, _spread.Pauses.Count);
        }

        [Fact]
        public async Task An_attempt_another_call_of_the_player_opens_between_read_and_write_is_that_call_s_and_the_figures_count_both()
        {
            _cloud.Pool(Yesterday, BoardOne);
            _cloud.Pool(Today, BoardOne);
            _ = await OpenAsync(Noon.AddDays(-1));
            _cloud.BeforeNextRecordWrite(() =>
            {
                _cloud.ChangePart(Today, Part(6), part => part.WithOneMoreOpened());
                _cloud.ChangeRecord(Player, record => record.Opening(Today));
            });

            GetDailyAnswer answer = await OpenAsync(Noon);

            Assert.Equal(OpenText(Today), AnswerText(answer));
            Assert.Equal(2, _cloud.FiguresOn(Today).Opened);
            Assert.Equal("{\"v\":1,\"days\":{\"2026-12-16\":{\"state\":\"opened\"},\"2026-12-17\":{\"state\":\"opened\"}}}", StoredText(_cloud.RecordOf(Player)));
        }

        [Fact]
        public async Task A_player_s_record_other_calls_write_first_at_every_try_fails_the_call_with_the_opening_counted_once()
        {
            _cloud.Pool(Yesterday, BoardOne);
            _cloud.Pool(Today, BoardOne);
            _ = await OpenAsync(Noon.AddDays(-1));
            for (int write = 0; write < DailyLot.PlayerWriteAttempts; write++)
            {
                _cloud.BeforeNextRecordWrite(() => _cloud.ChangeRecord(Player, record => record));
            }

            _ = await Assert.ThrowsAsync<InvalidOperationException>(() => OpenAsync(Noon));

            Assert.Equal(1, _cloud.FiguresOn(Today).Opened);
            Assert.False(_cloud.RecordOf(Player).On(Today).HasValue);
        }

        [Fact]
        public async Task A_record_another_call_of_the_player_counts_between_read_and_write_is_refused_as_already_counted()
        {
            _cloud.Pool(Today, BoardOne);
            _ = await OpenAsync(Noon);
            GameSession failed = FailedAlongALosingOrder();
            var failedThere = new DailyResult(DailyEnd.Failed, failed.Peak, BoardOne.Par);
            _cloud.BeforeNextRecordWrite(() => _cloud.ChangeRecord(Player, record => record.Counting(Today, failedThere)));

            SubmitDailyAnswer answer = await SubmitAsync(Noon, DailyRecord(WonAlongTheParPath(), Today));

            Assert.Equal(RefusedText(DailyRefusal.AlreadyCounted), AnswerText(answer));
            Assert.Equal(FiguresText(1, 0, 0, 0, "{}"), FiguresAnswerText(_cloud.FiguresOn(Today)));
            Assert.Equal("{\"v\":1,\"days\":{\"2026-12-17\":{\"state\":\"failed\",\"peak\":" + N(failed.Peak.Bays.Value) + ",\"par\":" + N(Par) + "}}}",
                StoredText(_cloud.RecordOf(Player)));
        }

        [Fact]
        public async Task A_day_the_pool_holds_a_board_for_but_not_every_part_of_its_figures_fails_the_call()
        {
            _cloud.PoolWithoutPart(Today, BoardOne, Part(7));

            _ = await Assert.ThrowsAsync<InvalidOperationException>(() => OpenAsync(Noon));

            Assert.False(_cloud.RecordOf(Player).On(Today).HasValue);
            Assert.Empty(_cloud.PartWrites);
        }

        [Fact]
        public async Task A_win_below_the_pool_s_par_fails_the_call_and_writes_nothing()
        {
            PoolBoard wrongPar = PoolBoard.Of(BoardOne.Text, PoolBoards.Par(Par + 1));
            _cloud.Pool(Today, wrongPar);
            _ = await OpenAsync(Noon);
            string before = _cloud.Contents();

            _ = await Assert.ThrowsAsync<InvalidOperationException>(() => SubmitAsync(Noon, DailyRecord(WonAlongTheParPath(), Today)));

            Assert.Equal(before, _cloud.Contents());
        }

        /// <summary>Submits the record and checks that it is refused for the reason, with nothing written.</summary>
        private async Task AssertRefusedAsync(DateTimeOffset now, string record, DailyRefusal reason, string player = Player)
        {
            string before = _cloud.Contents();

            SubmitDailyAnswer answer = await SubmitAsync(now, record, player);

            Assert.Equal(RefusedText(reason), AnswerText(answer));
            Assert.Equal(before, _cloud.Contents());
        }

        private Task<GetDailyAnswer> OpenAsync(DateTimeOffset now, string player = Player) => LotOf(now, player).OpenAsync();

        private Task<SubmitDailyAnswer> SubmitAsync(DateTimeOffset now, string record, string player = Player) => LotOf(now, player).SubmitAsync(record);

        private DailyLot LotOf(DateTimeOffset now, string player) => new(_cloud.StoreOf(player), new FixedTimeProvider(now), _spread);

        private static GameSession WonAlongTheParPath()
        {
            GameSession session = PlayedAlong(LevelOneParPath.Value);
            Assert.IsType<Outcome.Won>(session.Outcome);
            return session;
        }

        private static GameSession FailedAlongALosingOrder()
        {
            var session = new GameSession(LevelOne.Value.Entry);
            LosingOrders.Play(session, LosingOrders.For(LevelOne.Value.Entry));
            Assert.IsType<Outcome.Failed>(session.Outcome);
            return session;
        }

        private static GameSession ConcededAfterOneMove()
        {
            GameSession session = PlayedAlong(ReadOnlyArray.CopyOf(LevelOneParPath.Value.Take(1)));
            Assert.True(session.Concede());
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

        /// <summary>The record of the session as the record of the day's counted attempt on Level 1's board.</summary>
        private static string DailyRecord(GameSession session, DailyDay day) => Json(DailyRecordOf(session, day));

        /// <summary>The session's record moved to the day's level, named with Level 1's board's fingerprint, in DailyProof mode.</summary>
        private static ActionRecord<Exit> DailyRecordOf(GameSession session, DailyDay day)
        {
            ActionRecord<Exit> record = session.Record.TryGet(out ActionRecord<Exit>? made)
                ? made
                : throw new XunitException(CatalogueDescriptions.Entry(session.Entry) + " makes no record.");
            PackId pack = DailyLevel.PackOf(day.Key).TryGet(out PackId parsed) ? parsed : throw new XunitException(day.Key + " names no pack.");
            LevelId level = DailyLevel.LevelOf(pack).TryGet(out LevelId slotZero) ? slotZero : throw new XunitException(day.Key + " names no level.");
            return record with { Mode = PlayMode.DailyProof, Level = new LevelRef(pack, level, BoardOne.Fingerprint) };
        }

        private static string Json(ActionRecord<Exit> record) => RecordJson.Write(record, ExitJson.Instance);

        private static DailyDay Day(string key) => DailyDay.Parse(key).TryGet(out DailyDay day) ? day : throw new XunitException(key + " is no day.");

        private static PartNumber Part(int value) => PartNumber.Of(value);

        private static string OpenText(DailyDay day) =>
            "{\"state\":\"open\",\"day\":\"" + day.Key + "\",\"text\":" + JsonConvert.ToString(BoardOne.Text) + ",\"par\":" + N(Par) + "}";

        private static string CountedDailyText(DailyDay day, string end, int peak, string figures) =>
            "{\"state\":\"counted\",\"day\":\"" + day.Key + "\",\"text\":" + JsonConvert.ToString(BoardOne.Text) + ",\"par\":" + N(Par)
            + ",\"end\":\"" + end + "\",\"peak\":" + N(peak) + ",\"figures\":" + figures + "}";

        private static string CountedText(string end, int peak, string figures) =>
            "{\"verdict\":\"counted\",\"end\":\"" + end + "\",\"peak\":" + N(peak) + ",\"par\":" + N(Par) + ",\"figures\":" + figures + "}";

        private static string RefusedText(DailyRefusal reason) => "{\"verdict\":\"refused\",\"refusal\":\"" + DailyAnswerJson.NameOf(reason) + "\"}";

        private static string FiguresText(int opened, int won, int failed, int conceded, string peaks) =>
            "{\"opened\":" + N(opened) + ",\"won\":" + N(won) + ",\"failed\":" + N(failed) + ",\"conceded\":" + N(conceded) + ",\"peaks\":" + peaks + "}";

        /// <summary>A part as stored, with no failed or conceded attempt.</summary>
        private static string PartText(int opened, int won, string peaks) =>
            "{\"v\":1,\"opened\":" + N(opened) + ",\"won\":" + N(won) + ",\"failed\":0,\"conceded\":0,\"peaks\":" + peaks + "}";

        private static string FiguresAnswerText(DailyFigures figures) => AnswerText(FiguresAnswer.Of(figures));

        private static string AnswerText(object answer) => JsonConvert.SerializeObject(answer);

        private static string StoredText(PlayerDaily record) => record.ToJson().ToString(Formatting.None);

        private static string StoredText(FiguresPart part) => part.ToJson().ToString(Formatting.None);

        private static string N(int value) => value.ToString(CultureInfo.InvariantCulture);
    }
}
