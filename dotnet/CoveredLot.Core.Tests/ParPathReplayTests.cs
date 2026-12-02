using System.Linq;
using System.Text.RegularExpressions;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Development;
using CoveredLot.Core.Tests.Support;
using PuzzleCore;
using PuzzleCore.Jam;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The par-path replay (P12's gate) over the shipped forms: each of the 91 listed levels of both forms is won at its
    /// par along the path the peak-par search finds, form A's levels first and each form's in list order, and the line
    /// says so. Form A's Level 1 is not won along its path cut short of the last exit, is won with other than its par
    /// against a par one bay lower or one bay higher, and gets no path from a search of one node. A form whose levels do
    /// not load is named, and none of its levels is checked; a replay of no level does not pass. The line names each
    /// failed level by its form and title, in the failure's words, and the first line names the replay.
    /// </summary>
    public sealed class ParPathReplayTests
    {
        [Fact]
        public void Every_listed_level_of_both_shipped_forms_is_won_at_its_par_along_its_par_path()
        {
            ParPathReport report = ParPathReplay.Run(new DiskLevelTexts());

            int listed = ShippedCatalogue.ListedLevelCount;
            Assert.Empty(report.UnloadedForms);
            Assert.Equal(Enumerable.Repeat(TestForm.A, listed).Concat(Enumerable.Repeat(TestForm.B, listed)), report.Checks.Select(check => check.Form));
            Assert.Equal(Enumerable.Range(1, listed).Concat(Enumerable.Range(1, listed)), report.Checks.Select(check => check.Level.Value));
            Assert.Empty(report.Checks.Where(check => !check.Passed).Select(check => "form " + check.Form + " Level " + check.Level.Value));
            Assert.True(report.AllPassed);
            Assert.Equal("ParPathReplay: 182 of 182 levels won at their par along their par paths", Copy.ParPathLine(report));
        }

        [Fact]
        public void Level_1_is_not_won_along_its_par_path_cut_short_of_the_last_exit()
        {
            CatalogueEntry levelOne = LevelOneOfFormA();
            ReadOnlyArray<Exit> path = ParPathOf(levelOne);

            ReadOnlyArray<Exit> cut = ReadOnlyArray.CopyOf(path.Take(path.Count - 1));

            Assert.Equal(Option.None<ParPathFailure>(), ParPathReplay.FailureAlong(levelOne, path));
            Assert.Equal(Option.Some(ParPathFailure.NotWon), ParPathReplay.FailureAlong(levelOne, cut));
        }

        [Fact]
        public void Level_1_against_a_par_one_bay_lower_is_won_with_other_than_its_par()
        {
            CatalogueEntry levelOne = LevelOneOfFormA();
            CatalogueEntry misPinned = CatalogueDescriptions.EntriesOf(LevelCatalogue.Load(new TextsWithLevelOnePar(-1), TestForm.A))[1];

            Assert.Equal(levelOne.PeakPar.Bays.Value - 1, misPinned.PeakPar.Bays.Value);
            Assert.Equal(Option.Some(ParPathFailure.PeakDiffers), ParPathReplay.FailureAlong(misPinned, ParPathOf(levelOne)));
            Assert.Equal(Option.Some(ParPathFailure.PeakDiffers), ParPathReplay.FailureOf(misPinned, LotBudgets.PeakPar));
        }

        [Fact]
        public void Level_1_against_a_par_one_bay_higher_is_won_with_other_than_its_par()
        {
            CatalogueEntry levelOne = LevelOneOfFormA();
            CatalogueEntry misPinned = CatalogueDescriptions.EntriesOf(LevelCatalogue.Load(new TextsWithLevelOnePar(+1), TestForm.A))[1];

            Assert.Equal(levelOne.PeakPar.Bays.Value + 1, misPinned.PeakPar.Bays.Value);
            Assert.Equal(Option.Some(ParPathFailure.PeakDiffers), ParPathReplay.FailureAlong(misPinned, ParPathOf(levelOne)));
        }

        [Fact]
        public void A_replay_of_no_level_does_not_pass()
        {
            var report = new ParPathReport(ReadOnlyArray.Empty<ParPathCheck>(), ReadOnlyArray.Empty<TestForm>());

            Assert.False(report.AllPassed);
            Assert.Equal("ParPathReplay: 0 of 0 levels won at their par along their par paths", Copy.ParPathLine(report));
        }

        [Fact]
        public void The_first_line_names_the_replay()
        {
            Assert.Equal("ParPathReplay: replaying every listed level of both forms along its par path", Copy.ParPathStarting);
        }

        [Fact]
        public void A_search_of_one_node_finds_no_par_path_for_Level_1()
        {
            Assert.Equal(Option.Some(ParPathFailure.NoParPath), ParPathReplay.FailureOf(LevelOneOfFormA(), new NodeBudget(1)));
        }

        [Fact]
        public void A_form_whose_levels_do_not_load_is_named_and_none_of_its_levels_is_checked()
        {
            ParPathReport report = ParPathReplay.Run(new TextsWithoutFormB());

            Assert.Equal(new[] { TestForm.B }, report.UnloadedForms);
            Assert.Equal(ShippedCatalogue.ListedLevelCount, report.Checks.Count);
            Assert.All(report.Checks, check => Assert.Equal(TestForm.A, check.Form));
            Assert.False(report.AllPassed);
            Assert.Equal("ParPathReplay: 91 of 91 levels won at their par along their par paths; form B: the levels did not load", Copy.ParPathLine(report));
        }

        [Fact]
        public void The_line_names_each_failed_level_by_its_form_and_title_in_the_failure_s_words()
        {
            var report = new ParPathReport(
                ReadOnlyArray.Of(
                    new ParPathCheck(TestForm.A, new LevelNumber(40), Option.Some(ParPathFailure.NotWon)),
                    new ParPathCheck(TestForm.A, new LevelNumber(41), Option.None<ParPathFailure>()),
                    new ParPathCheck(TestForm.B, new LevelNumber(2), Option.Some(ParPathFailure.NoParPath)),
                    new ParPathCheck(TestForm.B, new LevelNumber(3), Option.Some(ParPathFailure.PeakDiffers))),
                ReadOnlyArray.Empty<TestForm>());

            Assert.False(report.AllPassed);
            Assert.Equal(
                "ParPathReplay: 1 of 4 levels won at their par along their par paths; form A Level 40: not won; "
                + "form B Level 2: no par path: unwinnable, or the search ran out of its budget; form B Level 3: won with other than its par of bays at once",
                Copy.ParPathLine(report));
        }

        private static CatalogueEntry LevelOneOfFormA() => ShippedCatalogue.Entries(TestForm.A)[1];

        private static ReadOnlyArray<Exit> ParPathOf(CatalogueEntry entry) =>
            Assert.IsType<PeakParResult.Found>(LotSolver.PeakPar(entry.Level, entry.Level.Bays.AsCapacity, LotBudgets.PeakPar)).Path;

        /// <summary>The shipped texts, except that form A's presentation moves its first listed level's par by so many bays.</summary>
        private sealed class TextsWithLevelOnePar : ILevelTexts
        {
            private static readonly Regex FirstPar = new Regex("\"peakPar\":(?<bays>[0-9]+)");

            private readonly DiskLevelTexts _disk = new DiskLevelTexts();
            private readonly int _bays;

            public TextsWithLevelOnePar(int bays) => _bays = bays;

            public Option<string> Read(LevelTextName name)
            {
                Option<string> text = _disk.Read(name);
                bool isFormAsPresentation = name is LevelTextName.Presentation presentation && presentation.Pack == TestForms.PackOf(TestForm.A);
                return isFormAsPresentation && text.TryGet(out string? json)
                    ? Option.Some(FirstPar.Replace(json, match => "\"peakPar\":" + (int.Parse(match.Groups["bays"].Value, System.Globalization.CultureInfo.InvariantCulture) + _bays).ToString(System.Globalization.CultureInfo.InvariantCulture), 1))
                    : text;
            }
        }

        /// <summary>The shipped texts, except form B's presentation, which reads as missing, so form B's levels do not load.</summary>
        private sealed class TextsWithoutFormB : ILevelTexts
        {
            private readonly DiskLevelTexts _disk = new DiskLevelTexts();

            public Option<string> Read(LevelTextName name) =>
                name is LevelTextName.Presentation presentation && presentation.Pack == TestForms.PackOf(TestForm.B)
                    ? Option.None<string>()
                    : _disk.Read(name);
        }
    }
}
