using System.Collections.Generic;
using System.IO;
using System.Linq;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Development;
using CoveredLot.Core.Tests.Support;
using PuzzleCore;
using PuzzleCore.Jam;
using PuzzleCore.Json;
using PuzzleCore.Play;
using PuzzleCore.Records;
using PuzzleCore.Rules;
using Xunit;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// P13's timing run (non-design item 15): the staged positions file reads, all 232 positions (182 greybox first fails,
    /// 50 bench fails), each replaying to a fail; the reader refuses another format, an unknown member, a record that does
    /// not read, a level whose fingerprint is not the record's, an id that is not plain or comes twice, and another rules
    /// version; the run times the screen's two solves and the cause with the ticks given, in a cold pass and a warm one,
    /// and counts the collections in each window; and the report's percentiles, milliseconds rounded up, and CSV.
    /// </summary>
    public sealed class FailTimingTests
    {
        private static readonly string PositionsPath = Path.Combine(RepositoryLayout.Root, "Assets", "CoveredLot", "Resources", "FailTiming", "fail-positions.json");

        [Fact]
        public void The_staged_positions_read_and_each_replays_to_a_fail()
        {
            ReadOnlyArray<FailPosition> positions = StagedPositions();

            Assert.Equal(232, positions.Count);
            Assert.Equal(182, positions.Count(position => position.Id.StartsWith("greybox-jam-1-", System.StringComparison.Ordinal)));
            Assert.All(positions, position => Assert.True(FailTiming.Failed(position).HasValue, position.Id + " does not fail"));
        }

        [Fact]
        public void The_run_times_each_position_in_a_cold_pass_then_a_warm_one_with_the_ticks_given()
        {
            ReadOnlyArray<FailPosition> three = ReadOnlyArray.CopyOf(StagedPositions().Take(3).ToList());
            long tick = 0;
            int reads = 0;
            int collections = 0;

            // The nth read of the clock gives 10 more ticks than the one before it gave over its own: 10, 30, 60, 100...
            FailTimingReport report = FailTiming.Run(three, () => tick += 10 * ++reads, ticksPerSecond: 10_000, () => collections += 1);
            IReadOnlyList<FailTimingRow.Timed> timed = report.Timed;

            Assert.Equal(3, timed.Count);
            Assert.Equal(new[] { 2_000L, 3_000L, 11_000L, 12_000L }, new[] { timed[0].Cold.ScreenMicroseconds, timed[0].Cold.CauseMicroseconds, timed[0].Warm.ScreenMicroseconds, timed[0].Warm.CauseMicroseconds });
            Assert.Equal(new[] { 17_000L, 18_000L }, new[] { timed[2].Warm.ScreenMicroseconds, timed[2].Warm.CauseMicroseconds });
            Assert.All(timed, row => Assert.Equal(new[] { 1, 1, 1, 1 }, new[] { row.Cold.ScreenCollections, row.Cold.CauseCollections, row.Warm.ScreenCollections, row.Warm.CauseCollections }));
            Assert.Equal(18, reads);
            Assert.Equal(0, report.NotFailed);
        }

        [Fact]
        public void A_record_that_stops_short_of_its_fail_or_holds_a_refused_move_is_timed_as_not_failed()
        {
            FailPosition staged = StagedPositions()[0];
            IReadOnlyList<RecordAction<Exit>> actions = staged.Record.Actions;
            var rules = new JamRules(staged.Level);
            PieceId blocked = staged.Level.Vehicles.Select(vehicle => vehicle.Id)
                .First(piece => !(new Attempt<LotState, Exit, ExitRejection>(rules, rules.Start, PlayMode.Campaign).Move(new Exit(piece)) is StepResult<ExitRejection>.Done));
            var refusedFirst = new List<RecordAction<Exit>> { new RecordAction<Exit>.Move(new Exit(blocked), new ElapsedMs(0)) };
            refusedFirst.AddRange(actions);
            var shortOfIt = new FailPosition(staged.Id, staged.Level, staged.Record with { Actions = ReadOnlyArray.CopyOf(actions.Take(actions.Count - 1).ToList()) });
            var refused = new FailPosition(staged.Id, staged.Level, staged.Record with { Actions = ReadOnlyArray.CopyOf(refusedFirst) });

            FailTimingReport report = FailTiming.Run(ReadOnlyArray.CopyOf(new List<FailPosition> { shortOfIt, refused }), () => 0, ticksPerSecond: 1, () => 0);

            Assert.True(FailTiming.Failed(staged).HasValue);
            Assert.False(FailTiming.Failed(shortOfIt).HasValue);
            Assert.False(FailTiming.Failed(refused).HasValue);
            Assert.Equal(2, report.NotFailed);
        }

        [Theory]
        [InlineData("{\"format\":\"another\",\"formatVersion\":1,\"positions\":[]}")]
        [InlineData("{\"format\":\"covered-lot-fail-positions\",\"formatVersion\":2,\"positions\":[]}")]
        [InlineData("{\"format\":\"covered-lot-fail-positions\",\"formatVersion\":1,\"positions\":[],\"more\":1}")]
        [InlineData("{\"format\":\"covered-lot-fail-positions\",\"formatVersion\":1,\"positions\":[{\"id\":\"x\",\"record\":\"not a record\"}]}")]
        [InlineData("{\"format\":\"covered-lot-fail-positions\",\"formatVersion\":1,\"positions\":[{\"id\":\"x\"}]}")]
        [InlineData("not json")]
        public void Anything_but_the_staged_form_is_a_problem(string text)
        {
            Assert.IsType<FileLoadResult<ReadOnlyArray<FailPosition>>.Invalid>(FailPositions.Read(text, new DiskLevelTexts()));
        }

        [Fact]
        public void An_id_that_is_not_plain_or_comes_twice_and_another_rules_version_are_problems()
        {
            string staged = File.ReadAllText(PositionsPath);
            string firstId = StagedPositions()[0].Id;
            string withAComma = staged.Replace("\"id\":\"" + firstId + "\"", "\"id\":\"" + firstId + ",x\"", System.StringComparison.Ordinal);
            string twice = staged.Replace("\"id\":\"" + StagedPositions()[1].Id + "\"", "\"id\":\"" + firstId + "\"", System.StringComparison.Ordinal);
            string otherRules = staged.Replace("\\\"rulesVersion\\\":1", "\\\"rulesVersion\\\":2", System.StringComparison.Ordinal);

            Assert.NotEqual(staged, otherRules);
            Assert.All(new[] { withAComma, twice, otherRules }, text => Assert.IsType<FileLoadResult<ReadOnlyArray<FailPosition>>.Invalid>(FailPositions.Read(text, new DiskLevelTexts())));
        }

        [Fact]
        public void A_level_text_with_another_fingerprint_than_the_records_is_a_problem()
        {
            string staged = File.ReadAllText(PositionsPath);
            string changed = staged.Replace("bays=5\\n", "bays=6\\n", System.StringComparison.Ordinal);

            Assert.NotEqual(staged, changed);
            var invalid = Assert.IsType<FileLoadResult<ReadOnlyArray<FailPosition>>.Invalid>(FailPositions.Read(changed, new DiskLevelTexts()));
            Assert.Contains(invalid.Problems, problem => problem.Message.Contains("fingerprint", System.StringComparison.Ordinal));
        }

        [Theory]
        [InlineData(50, 3)]
        [InlineData(95, 5)]
        [InlineData(99, 5)]
        [InlineData(1, 1)]
        public void A_percentile_is_the_value_at_its_nearest_rank(int percent, long expected)
        {
            Assert.Equal(expected, FailTimingReport.Percentile(new long[] { 5, 1, 4, 2, 3 }, percent));
        }

        [Fact]
        public void The_report_writes_milliseconds_rounded_up_and_a_csv_with_a_line_per_row()
        {
            var cold = new FailMeasure(12_345, 678, 1, 0, new NearMiss.No(), RewindReach.NotWinnable, new FailCause.Capacity(new MoveCount(1)));
            var warm = new FailMeasure(250_001, 0, 0, 2, new NearMiss.No(), RewindReach.NotWinnable, new FailCause.Capacity(new MoveCount(1)));
            var timed = new FailTimingRow.Timed("a.planner3-001", cold, warm);
            var report = new FailTimingReport(ReadOnlyArray.CopyOf(new List<FailTimingRow> { timed, new FailTimingRow.NotFailed("b.planner3-002") }));

            Assert.Equal(new[] { "12.4 ms", "0.1 ms", "0.0 ms", "250.1 ms" }, new[] { 12_345L, 99L, 0L, 250_001L }.Select(FailTimingReport.Milliseconds));
            Assert.Equal(
                "id,cold_screen_us,cold_cause_us,cold_screen_gc,cold_cause_gc,warm_screen_us,warm_cause_us,warm_screen_gc,warm_cause_gc,near_miss,rewind_reach,fail_cause\n"
                + "a.planner3-001,12345,678,1,0,250001,0,0,2,no,not_winnable,capacity\n"
                + "b.planner3-002,not failed,,,,,,,,,,\n",
                report.Csv);
            Assert.Equal(
                "fail timing: 1 positions timed, 1 not failed; cold screen p50 12.4 ms, p95 12.4 ms, p99 12.4 ms, max 12.4 ms; with the cause p50 13.1 ms, p95 13.1 ms, p99 13.1 ms, max 13.1 ms; 1 garbage collections in the screens, 0 in the causes; "
                + "warm screen p50 250.1 ms, p95 250.1 ms, p99 250.1 ms, max 250.1 ms; with the cause p50 250.1 ms, p95 250.1 ms, p99 250.1 ms, max 250.1 ms; 0 garbage collections in the screens, 2 in the causes",
                report.Line);
        }

        private static ReadOnlyArray<FailPosition> StagedPositions() =>
            FailPositions.Read(File.ReadAllText(PositionsPath), new DiskLevelTexts()) is FileLoadResult<ReadOnlyArray<FailPosition>>.Loaded loaded
                ? loaded.Value
                : throw new XunitException("The staged positions do not read.");
    }
}
