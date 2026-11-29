using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CoveredLot.Core.Development;
using CoveredLot.Core.Tests.Support;
using PuzzleCore;
using PuzzleCore.Play;
using PuzzleCore.Records;
using PuzzleCore.Rules;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// EngineSmokeTest's replay (P11) on .NET: the engine's golden records, as the game ships them, replay through the
    /// shipped engine DLLs to the verdict, the number of events and the final state the engine's golden replay tests pin,
    /// and each way a record can go wrong is reported as its first failure, in the order EngineSmoke checks.
    /// </summary>
    public sealed class EngineSmokeTests
    {
        [Fact]
        public void The_golden_records_are_the_three_the_engine_pins_and_ship_unchanged()
        {
            Assert.Equal(new[] { "six-by-six-win", "six-by-six-rescue", "six-by-six-rewind-across-reveal" }, GoldenRecord.All.Select(record => record.Name));
            Assert.Equal(new[] { "Golden/six-by-six-win.pc-record", "Golden/six-by-six-rescue.pc-record", "Golden/six-by-six-rewind-across-reveal.pc-record" },
                GoldenRecord.All.Select(record => record.ResourcesPath));
            IEnumerable<string> shipped = Directory.EnumerateFiles(RepositoryLayout.FullPath(GoldenTexts.Folder), "*.json").Select(path => Path.GetFileName(path));
            Assert.Equal(GoldenRecord.All.Select(record => record.FileName).OrderBy(name => name, StringComparer.Ordinal), shipped.OrderBy(name => name, StringComparer.Ordinal));
        }

        [Fact]
        public void Each_record_lists_the_verdict_the_engines_golden_replay_tests_pin()
        {
            var won = new ReplayVerdict.Valid(new Outcome.Won(), new MoveCount(9), SpareUsed: false);

            Assert.Equal(won, GoldenRecord.Win.Verdict);
            Assert.Equal(won, GoldenRecord.Rescue.Verdict);
            Assert.Equal(new ReplayVerdict.Invalid(new ActionIndex(4), InvalidReason.RewindOutOfRange), GoldenRecord.RewindAcrossReveal.Verdict);
            Assert.Equal(GoldenRecord.Win.Final, GoldenRecord.Rescue.Final);
            Assert.Equal("6cf70ba6bc5ff853107035c6c85e2801", GoldenRecord.Win.Final.ToString());
            Assert.Equal("13e6a3b90b11a2d6436c574f9239799a", GoldenRecord.RewindAcrossReveal.Final.ToString());
        }

        [Fact]
        public void Every_shipped_golden_record_replays_as_the_engine_pins_it()
        {
            ReadOnlyArray<EngineSmokeCheck> checks = EngineSmoke.Run(new DiskLevelTexts(), GoldenTexts.Shipped);

            Assert.Equal(GoldenRecord.All, checks.Select(check => check.Record));
            Assert.All(checks, check => Assert.Equal(Option.None<SmokeFailure>(), check.Failure));
            Assert.True(EngineSmoke.AllPassed(checks));
            Assert.Equal("EngineSmokeTest: 3 of 3 golden records replay as the engine pins them", Copy.EngineSmokeLine(checks));
        }

        [Fact]
        public void An_example_that_does_not_load_fails_every_record()
        {
            ReadOnlyArray<EngineSmokeCheck> missing = EngineSmoke.Run(FakeLevelTexts.Nothing, GoldenTexts.Shipped);
            ReadOnlyArray<EngineSmokeCheck> broken = EngineSmoke.Run(FakeLevelTexts.Shipped().WithExample("not a level"), GoldenTexts.Shipped);

            Assert.All(missing.Concat(broken), check => Assert.Equal(Option.Some(SmokeFailure.ExampleNotLoaded), check.Failure));
            Assert.False(EngineSmoke.AllPassed(missing));
            Assert.Equal(
                "EngineSmokeTest: 0 of 3 golden records replay as the engine pins them; six-by-six-win: the example did not load; "
                + "six-by-six-rescue: the example did not load; six-by-six-rewind-across-reveal: the example did not load",
                Copy.EngineSmokeLine(missing));
        }

        [Fact]
        public void A_missing_or_unreadable_record_fails_alone()
        {
            ReadOnlyArray<EngineSmokeCheck> checks = EngineSmoke.Run(new DiskLevelTexts(),
                GoldenTexts.Shipped.Without(GoldenRecord.Win).With(GoldenRecord.Rescue, "{ \"format\": \"pc-record\" }"));

            Assert.Equal(new[] { Option.Some(SmokeFailure.RecordMissing), Option.Some(SmokeFailure.RecordUnreadable), Option.None<SmokeFailure>() },
                checks.Select(check => check.Failure));
            Assert.Equal(
                "EngineSmokeTest: 1 of 3 golden records replay as the engine pins them; six-by-six-win: no text for the record; "
                + "six-by-six-rescue: the record does not read",
                Copy.EngineSmokeLine(checks));
        }

        [Theory]
        [InlineData("\"packId\": \"golden-jam\"", "\"packId\": \"golden-lot\"")]
        [InlineData("\"levelId\": \"six-by-six\"", "\"levelId\": \"six-by-seven\"")]
        [InlineData("\"fingerprint\": \"de8ba3a9", "\"fingerprint\": \"ee8ba3a9")]
        public void A_record_of_another_level_fails_as_another_level(string named, string other)
        {
            string text = GoldenTexts.ShippedText(GoldenRecord.Win);
            Assert.Contains(named, text, StringComparison.Ordinal);

            ReadOnlyArray<EngineSmokeCheck> checks = EngineSmoke.Run(new DiskLevelTexts(), GoldenTexts.Shipped.With(GoldenRecord.Win, text.Replace(named, other, StringComparison.Ordinal)));

            Assert.Equal(Option.Some(SmokeFailure.OtherLevel), checks[0].Failure);
        }

        [Fact]
        public void A_record_of_another_text_of_the_level_fails_as_another_level()
        {
            string variant = SixBySixVariants.Text(new CoversLine("covers=3,7"), new CluesLine("clues=Not(3,R);Not(3,Y)"));

            ReadOnlyArray<EngineSmokeCheck> checks = EngineSmoke.Run(FakeLevelTexts.Shipped().WithExample(variant), GoldenTexts.Shipped);

            Assert.All(checks, check => Assert.Equal(Option.Some(SmokeFailure.OtherLevel), check.Failure));
        }

        [Fact]
        public void A_record_kept_for_another_verdict_fails_on_the_verdict()
        {
            ReadOnlyArray<EngineSmokeCheck> checks = EngineSmoke.Run(new DiskLevelTexts(),
                GoldenTexts.Shipped.With(GoldenRecord.Win, GoldenTexts.ShippedText(GoldenRecord.RewindAcrossReveal)));

            Assert.Equal(Option.Some(SmokeFailure.VerdictDiffers), checks[0].Failure);
        }

        [Fact]
        public void A_record_with_the_verdict_but_other_events_fails_on_the_events()
        {
            ReadOnlyArray<EngineSmokeCheck> checks = EngineSmoke.Run(new DiskLevelTexts(),
                GoldenTexts.Shipped.With(GoldenRecord.Rescue, GoldenTexts.ShippedText(GoldenRecord.Win)));

            Assert.Equal(Option.Some(SmokeFailure.EventsDiffer), checks[1].Failure);
            Assert.Equal(
                "EngineSmokeTest: 2 of 3 golden records replay as the engine pins them; six-by-six-rescue: the number of events differs",
                Copy.EngineSmokeLine(checks));
        }

        [Fact]
        public void A_replay_is_compared_on_its_verdict_then_its_events_then_its_final_state()
        {
            GoldenRecord win = GoldenRecord.Win;
            ReadOnlyArray<PuzzleEvent> fifteen = ReadOnlyArray.CopyOf(Enumerable.Repeat<PuzzleEvent>(new PuzzleEvent.Won(), 15));
            ReadOnlyArray<PuzzleEvent> fourteen = ReadOnlyArray.CopyOf(Enumerable.Repeat<PuzzleEvent>(new PuzzleEvent.Won(), 14));
            var other = new ExactKey(1, 2);

            Assert.Equal(Option.None<SmokeFailure>(), EngineSmoke.Compare(win, new ReplayReport(win.Verdict, fifteen, win.Final)));
            Assert.Equal(Option.Some(SmokeFailure.FinalStateDiffers), EngineSmoke.Compare(win, new ReplayReport(win.Verdict, fifteen, other)));
            Assert.Equal(Option.Some(SmokeFailure.EventsDiffer), EngineSmoke.Compare(win, new ReplayReport(win.Verdict, fourteen, other)));
            Assert.Equal(Option.Some(SmokeFailure.VerdictDiffers),
                EngineSmoke.Compare(win, new ReplayReport(new ReplayVerdict.Valid(new Outcome.Won(), new MoveCount(10), SpareUsed: false), fourteen, other)));
        }

        [Fact]
        public void Every_smoke_failure_has_its_own_words_in_the_copy_rules()
        {
            IReadOnlyList<string> words = Enum.GetValues<SmokeFailure>().Select(failure => Copy.Of(failure)).ToList();

            Assert.Equal(7, words.Count);
            Assert.Equal(words.Count, words.Distinct(StringComparer.Ordinal).Count());
            Assert.All(words, line => Assert.Empty(CopyRules.BrokenBy(line)));
            Assert.Throws<ArgumentOutOfRangeException>(() => Copy.Of((SmokeFailure)7));
        }

        [Fact]
        public void The_smoke_lines_keep_the_text_rules_whatever_fails()
        {
            IReadOnlyList<string> lines = new[]
            {
                Copy.EngineSmokeStarting,
                Copy.EngineSmokeLine(EngineSmoke.Run(new DiskLevelTexts(), GoldenTexts.Shipped)),
                Copy.EngineSmokeLine(EngineSmoke.Run(FakeLevelTexts.Nothing, GoldenTexts.Shipped)),
                Copy.EngineSmokeLine(EngineSmoke.Run(new DiskLevelTexts(), GoldenTexts.Shipped.Without(GoldenRecord.Win).With(GoldenRecord.Rescue, "{}"))),
            };

            Assert.All(lines, line => Assert.Empty(CopyRules.BrokenBy(line)));
            Assert.Equal("EngineSmokeTest: replaying the engine's golden records", Copy.EngineSmokeStarting);
        }
    }
}
