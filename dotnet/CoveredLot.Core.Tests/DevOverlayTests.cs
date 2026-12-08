using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Development;
using CoveredLot.Core.Session;
using CoveredLot.Core.Tests.Support;
using PuzzleCore;
using PuzzleCore.Json;
using PuzzleCore.Play;
using PuzzleCore.Search;
using Xunit;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The debug overlay's lines (P12 item 10). The level's line names its grade, then its PeakPar and its slack: the
    /// Example, with no grade, reads "no grade | peak par 3 | slack 1", and each listed level its kind, a Think level's
    /// rung, its par in moves, its dead ends in percent with one decimal, its spare need and its least free capacity. A
    /// fail's reading adds two lines: the near miss and the rewind reach, then the fail cause, in the analytics schema's
    /// words, a yes with the moves to the win and a cause with how far back the losing move was, each part with its
    /// solves and nodes. Every line keeps the text rules, and the lines are the same under tr-TR and sv-SE.
    /// </summary>
    public sealed class DevOverlayTests
    {
        private static readonly string PositionsPath = Path.Combine(RepositoryLayout.Root, "Assets", "CoveredLot", "Resources", "FailTiming", "fail-positions.json");

        [Fact]
        public void The_Example_s_line_has_no_grade_and_names_its_PeakPar_and_slack()
        {
            Assert.Equal(new[] { "no grade | peak par 3 | slack 1" }, Copy.DevOverlay(ShippedCatalogue.Example(), Option.None<FailReading>()));
        }

        [Fact]
        public void A_listed_level_s_line_names_its_grade_then_its_PeakPar_and_slack()
        {
            var kinds = new HashSet<LevelKind>();
            foreach (CatalogueEntry entry in ShippedCatalogue.EntriesInEveryForm().Skip(1))
            {
                LevelGrade grade = entry.Listing.TryGet(out LevelListing? listing) ? listing.Grade : throw new XunitException("A listed level has no listing.");
                PlanGrade plan = grade.Plan;
                string kind = grade.Deduction.TryGet(out DeductionGrade.Graded? deduction) ? "think D" + N((int)deduction.Rung + 1) : "plan";
                string expected = kind
                    + " | move par " + N(plan.Par.Value)
                    + " | dead end " + N(plan.DeadEnd.Value / 10) + "." + N(plan.DeadEnd.Value % 10) + "%"
                    + " | spare need " + N(plan.SpareNeed.Value)
                    + " | min free " + N(plan.MinFreeCapacity.Value)
                    + " | peak par " + N(entry.PeakPar.Bays.Value)
                    + " | slack " + N(entry.Level.Bays.Value - entry.PeakPar.Bays.Value);

                Assert.Equal(new[] { expected }, Copy.DevOverlay(entry, Option.None<FailReading>()));
                kinds.Add(grade.Kind);
            }

            Assert.Equal(new[] { LevelKind.Plan, LevelKind.Think }, kinds.OrderBy(kind => kind));
        }

        [Fact]
        public void A_fail_s_reading_adds_the_near_miss_and_the_rewind_reach_then_the_cause_with_their_solves_and_nodes()
        {
            CatalogueEntry example = ShippedCatalogue.Example();
            var session = new GameSession(example);
            LosingOrders.Play(session, LosingOrders.For(example));
            FailReading reading = session.FailToAnalyse().TryGet(out FailedAttempt? failed) ? failed.Read() : throw new XunitException("The Example was not lost.");

            ReadOnlyArray<string> lines = Copy.DevOverlay(example, Option.Some(reading));

            Assert.Equal(
                new[]
                {
                    "no grade | peak par 3 | slack 1",
                    "near miss " + NearMissWords(reading.NearMiss.Answer) + Cost(reading.NearMiss.Cost) + " | rewind reach " + RewindWord(reading.RewindReach.Answer) + Cost(reading.RewindReach.Cost),
                    "fail cause " + CauseWords(reading.Cause.Answer) + Cost(reading.Cause.Cost),
                },
                lines);
        }

        [Fact]
        public void Each_answer_of_the_staged_fails_reads_in_the_schema_s_words()
        {
            CatalogueEntry example = ShippedCatalogue.Example();
            var seen = new HashSet<string>();
            foreach (FailPosition position in StagedPositions())
            {
                FailReading reading = Replayed(position).Read();

                ReadOnlyArray<string> lines = Copy.DevOverlay(example, Option.Some(reading));

                Assert.Equal("near miss " + NearMissWords(reading.NearMiss.Answer) + Cost(reading.NearMiss.Cost) + " | rewind reach " + RewindWord(reading.RewindReach.Answer) + Cost(reading.RewindReach.Cost), lines[1]);
                Assert.Equal("fail cause " + CauseWords(reading.Cause.Answer) + Cost(reading.Cause.Cost), lines[2]);
                seen.Add(reading.NearMiss.Answer.GetType().Name);
                seen.Add(reading.Cause.Answer.GetType().Name);
                seen.Add(RewindWord(reading.RewindReach.Answer));
            }

            Assert.Superset(new HashSet<string> { "Yes", "No", "Capacity", "Deduction", "winnable", "not_winnable" }, seen);
        }

        [Fact]
        public void Every_line_keeps_the_text_rules()
        {
            CatalogueEntry example = ShippedCatalogue.Example();
            IEnumerable<string> lines = ShippedCatalogue.EntriesInEveryForm().SelectMany(entry => Copy.DevOverlay(entry, Option.None<FailReading>()))
                .Concat(StagedPositions().SelectMany(position => Copy.DevOverlay(example, Option.Some(Replayed(position).Read()))));

            Assert.All(lines, line =>
            {
                Assert.True(TextRules.IsPrintableAscii(line), line);
                Assert.Empty(TextRules.BannedWordsIn(line));
            });
        }

        private static string NearMissWords(NearMiss nearMiss) => nearMiss switch
        {
            NearMiss.Yes yes => "yes, " + N(yes.MovesFromWin.Value) + " to win",
            NearMiss.No => "no",
            NearMiss.SpareUnavailable => "spare_unavailable",
            NearMiss.Unknown => "unknown",
            _ => throw new XunitException("Unknown near miss."),
        };

        private static string RewindWord(RewindReach reach) => reach switch
        {
            RewindReach.Winnable => "winnable",
            RewindReach.NotWinnable => "not_winnable",
            RewindReach.Unknown => "unknown",
            _ => throw new XunitException("Unknown rewind reach."),
        };

        private static string CauseWords(FailCause cause) => cause switch
        {
            FailCause.Capacity capacity => "capacity, losing move " + N(capacity.LosingMoveBack.Value) + " back",
            FailCause.Deduction deduction => "deduction, losing move " + N(deduction.LosingMoveBack.Value) + " back",
            FailCause.Unknown => "unknown",
            _ => throw new XunitException("Unknown fail cause."),
        };

        private static string Cost(SolveCost cost) => " (solves " + N(cost.Solves) + ", nodes " + N(cost.Nodes.Value) + ")";

        private static string N(int value) => value.ToString(CultureInfo.InvariantCulture);

        private static FailedAttempt Replayed(FailPosition position) =>
            FailedAttempt.Replayed(position.Level, position.Record.Mode, position.Record.Actions).TryGet(out FailedAttempt? failed)
                ? failed
                : throw new XunitException(position.Id + " does not replay to a fail.");

        private static ReadOnlyArray<FailPosition> StagedPositions() =>
            FailPositions.Read(File.ReadAllText(PositionsPath), new DiskLevelTexts()) is FileLoadResult<ReadOnlyArray<FailPosition>>.Loaded loaded
                ? loaded.Value
                : throw new XunitException("The staged positions do not read.");
    }
}
