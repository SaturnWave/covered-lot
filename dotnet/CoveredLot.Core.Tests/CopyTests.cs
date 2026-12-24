using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Settings;
using CoveredLot.Core.Tests.Support;
using PuzzleCore;
using PuzzleCore.Jam;
using SharedClient.Analytics;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The catalogue's copy and the screens' own words (design section 9): the problem screen's one sentence for players,
    /// and the development-only line of each catalogue problem, exact for every kind of problem and both kinds of level
    /// source, with the slot in four digits or more. The words for the engine's LotTextProblem and LoadProblem values come
    /// from explicit maps, never an enum's name, which cover every value the engine declares, found by reflection, so a
    /// new value fails here (and in the pins) at the next sync. The buttons and the headings read exactly as the design
    /// gives them, and each entry of the shipped catalogue is titled "Example" or "Level n" by its place. The rules read
    /// exactly their eight lines. Every line of the catalogue's copy, every public string constant of Copy and every line
    /// of the rules is printable ASCII and holds none of the banned words; the text rules (TextRules) ban exactly jam,
    /// parking, bus and tray, and are shown to catch each planted break. The tests run under tr-TR and under sv-SE, and the
    /// exact lines are the same under both.
    /// </summary>
    public sealed class CopyTests
    {
        /// <summary>
        /// Copy's public string constants: the game's title, the problem screen's sentence, thirteen buttons, five headings, the
        /// smoke test's first line, the par-path replay's first line, the first launch's prompt and wrong-code line, the home
        /// screen's line once the test is done and once the campaign is, and the status line while a cover is picked for Insight; and the design's
        /// fourteen words (Covered Lot v2): the title's two words, the ticket's heading and number, the levels' heading, the
        /// plate's kicker, the ledger's caption, the three booster captions, the Mark button's name, the PAR flag, the drag
        /// hint and the prompt while Mark is on, the bump's toast (once internal) and the tag of the rules' picture; and the
        /// play data's screens' eight (P12 item 8): the blanks' mark, the notice's version, two headings and four answers; the
        /// simulated ad's heading and line (P12 item 5); the leave card's heading, its two lines (the second on the last
        /// level) and Give up (P12 item 6); the fail survey's question, its three answers and its Skip (P12 item 8, Q98);
        /// and the settings screen's ten (P12 item 11): its heading, the three settings' headings, and their four choices
        /// and two steps; and the CAMPAIGN ticket's three (Q180): its heading and the small words over its two counts; and the
        /// Daily Lot's fifty-two (Q182, Q115, DailyCopy) with the settings' three for its streak's switch (Q103); and the league's thirty (Q184 to Q190, LeagueCopy) with the settings' three
        /// for its switch; and the duels' 116 (Q168, DuelCopy); and the shop's thirty-six (Q107 to Q110, ShopCopy) with the
        /// names of the Daily Lot's four grounds and the three words said of them (Q103); and the
        /// privacy notice's plate under the settings in a release build (Q200); and the lives' ten (Q102, LivesCopy); and
        /// Insight's five (Q105, InsightCopy); and the stats' thirteen (Q101, StatsCopy); and the settings' three for the switch of
        /// the duels' ready-made lines (Q232). The four blanks are properties, as a release build fills them (P12-8).
        /// </summary>
        private const int PublicStringConstants = 366;

        private static readonly IReadOnlyDictionary<string, Func<LineCase>> LineCases = new Dictionary<string, Func<LineCase>>(StringComparer.Ordinal)
        {
            ["an unreadable presentation"] = () => Case(FakeLevelTexts.Shipped().WithPresentation("{\"format\":"), "presentation: missing or unreadable"),
            ["no presentation"] = () => Case(FakeLevelTexts.Shipped().WithoutPresentation(), "presentation: missing or unreadable"),
            ["a pack of another game"] = () => Case(FakeLevelTexts.Shipped().WithPresentation(FakePresentations.EmptySortPack), "presentation: a pack of another game"),
            ["another form's pack"] = () => Case(FakeLevelTexts.Shipped().WithPresentation(FakePresentations.EmptyJamPackOfFormB), "presentation: another form's pack"),
            ["no Example"] = () => Case(FakeLevelTexts.Shipped().WithoutExample(), "example: text missing"),
            ["no text for slot 3"] = () => Case(FakeLevelTexts.Shipped().WithoutLevel(FakeLevelTexts.Id("greybox-jam-1-a-0003")), "slot 0003: text missing"),
            ["no text for slot 71"] = () => Case(FakeLevelTexts.Shipped().WithoutLevel(FakeLevelTexts.Id("greybox-jam-1-a-0071")), "slot 0071: text missing"),
            ["slots of four and five digits"] = () => Case(
                FakeLevelTexts.Shipped().WithPresentation(FakePresentations.SortPackOfLongSlots),
                "presentation: a pack of another game", "slot 1234: text missing", "slot 12345: text missing"),
            ["carriage returns in slot 3"] = () => Case(WithLevel3(text => text.Replace("\n", "\r\n", StringComparison.Ordinal)), "slot 0003: line 1, wrong header"),
            ["a trailing newline after the Example"] = () => Case(WithExample(text => text + "\n"), "example: line 9, trailing text"),
            ["a colour total of the Example"] = () => Case(
                WithExample(text => text.Replace("vehicles=B:1:2:N", "vehicles=R:1:2:N", StringComparison.Ordinal)), "example: colour total not a multiple of three"),
            ["overlapping pieces in slot 3"] = () => Case(
                FakeLevelTexts.Shipped().WithLevel(FakeLevelTexts.Id("greybox-jam-1-a-0003"), BrokenLevelTexts.ByCase["overlapping vehicles"].Text),
                "slot 0003: pieces overlap (piece 8)"),
            ["a level of another game without a par"] = () => Case(
                FakeLevelTexts.Shipped()
                    .WithPresentation(FakePresentations.SortPackOfOneLevel)
                    .WithLevel(FakeLevelTexts.Id("campaign-sort-0000"), ShippedLevels.Text(ShippedLevels.ExampleName)),
                "presentation: a pack of another game", "slot 0000: no par in the presentation"),
            ["an Example that no order wins"] = () => Case(FakeLevelTexts.Shipped().WithExample(FakeLevels.Unwinnable), "example: no par found"),
            ["no index of the campaign"] = () => OfTheCampaign(
                FakeLevelTexts.Shipped().WithoutCampaignFile("campaign-jam/index.json"), "index: missing, unreadable or another pack's"),
        };

        public static TheoryData<string> LineCaseNames => new(LineCases.Keys.OrderBy(name => name, StringComparer.Ordinal));

        [Fact]
        public void The_problem_screen_tells_players_exactly_that_some_levels_could_not_be_loaded()
        {
            Assert.Equal("Some levels could not be loaded.", Copy.LevelsNotLoaded);
        }

        [Fact]
        public void The_home_s_note_after_the_last_level_is_the_pack_s()
        {
            Assert.Equal("You have played every level. Thank you for testing!", Copy.AllPlayedNote(ShippedPack.FormA));
            Assert.Equal(Copy.AllPlayedNote(ShippedPack.FormA), Copy.AllPlayedNote(ShippedPack.FormB));
            Assert.Equal("You have played every level. An update may bring more.", Copy.AllPlayedNote(ShippedPack.Campaign));
        }

        [Fact]
        public void The_buttons_and_the_headings_read_exactly_as_the_design_gives_them()
        {
            Assert.Equal(
                new[] { "Levels", "Restart", "Play again", "Next level", "Retry", "Rules", "Back", "Cleared!", "Still covered:", "Tags:", "How to play" },
                new[]
                {
                    Copy.Levels, Copy.Restart, Copy.PlayAgain, Copy.NextLevel, Copy.Retry, Copy.RulesButton, Copy.Back,
                    Copy.ClearedHeading, Copy.StillCoveredHeading, Copy.TagsHeading, Copy.RulesHeading,
                });
        }

        /// <summary>
        /// The rules' words are the user's design's (Covered Lot v2, U19): a piece leaves by a slide toward its nose, or by a
        /// tap for a player who set it so (Q211), and the covers are tarps; the seventh line tells the tags that the sixth
        /// does not (Q210), and the eighth how to mark a tarp and what the ledger's tap does.
        /// </summary>
        [Theory]
        [InlineData(SlideBy.Drag, "Drag a piece out the way its nose points. It goes only if nothing is in its way.")]
        [InlineData(SlideBy.Tap, "Tap a piece to send it out the way its nose points. It goes only if nothing is in its way.")]
        public void The_rules_read_exactly_their_nine_lines_and_each_keeps_the_text_rules(SlideBy slideBy, string leaving)
        {
            var expected = new[]
            {
                "Get every piece out to win.",
                leaving,
                "Each piece that leaves waits in one of the bays below.",
                "Three of one colour in the bays leave together and free their bays.",
                "If every bay is full, the level is lost.",
                "Pieces under a tarp hide their colour until they leave. \"Still covered\" counts them by colour. A tag gives a clue: \"not R\" means not red.",
                "Other tags: \"same as ahead\" means the same colour as the first piece in its way at the start, \"differs from ahead\" a different one, and \"touches 2 Y\" that exactly 2 yellow pieces touch it at the start.",
                "Press and hold a tarp to mark the colours it could be. Tap a colour under \"Still covered\" to outline the tarps with no marks or marked with that colour.",
                "\"Most bays used\" counts the most bays full at once. Match the par for 3 stars.",
            };

            ReadOnlyArray<string> lines = Copy.RulesLines(slideBy);
            IReadOnlyList<string> broken = lines.SelectMany(line => CopyRules.BrokenBy(line).Select(rule => "'" + line + "' " + rule)).ToList();

            Assert.Equal(expected, lines);
            Assert.Equal(new[] { "1", "2", "3", "4", "5", "6", "7", "8", "9" }, Copy.RuleNumbers(lines));
            Assert.True(broken.Count == 0, string.Join("\n", broken));
        }

        [Fact]
        public void Each_entry_of_the_shipped_catalogue_is_titled_Example_or_Level_n_by_its_place()
        {
            ReadOnlyArray<CatalogueEntry> entries = ShippedCatalogue.Entries();

            var expected = new List<string> { "Example" };
            var titles = new List<string>();
            for (int position = 0; position < entries.Count; position++)
            {
                titles.Add(Copy.TitleOf(entries[position].Title));
                if (position > 0)
                {
                    expected.Add("Level " + position.ToString(CultureInfo.InvariantCulture));
                }
            }

            Assert.Equal(ShippedCatalogue.ListedLevelCount + 1, entries.Count);
            Assert.Equal(expected, titles);
        }

        [Fact]
        public void Every_public_string_constant_of_Copy_is_printable_ascii_and_holds_no_banned_word()
        {
            IReadOnlyList<FieldInfo> constants = typeof(Copy).GetFields(BindingFlags.Public | BindingFlags.Static)
                .Where(field => field.IsLiteral && field.FieldType == typeof(string))
                .ToList();

            var broken = new List<string>();
            foreach (FieldInfo constant in constants)
            {
                string line = (string?)constant.GetRawConstantValue() ?? string.Empty;
                broken.AddRange(CopyRules.BrokenBy(line).Select(rule => constant.Name + " '" + line + "' " + rule));
            }

            Assert.Equal(PublicStringConstants, constants.Count);
            Assert.True(broken.Count == 0, string.Join("\n", broken));
        }

        [Fact]
        public void The_text_rules_ban_exactly_jam_parking_bus_and_tray()
        {
            Assert.Equal(new[] { "jam", "parking", "bus", "tray" }, TextRules.BannedWords);
        }

        [Fact]
        public void The_fail_survey_offers_every_self_blame_answer_once_each_with_words_of_its_own()
        {
            SelfBlameAnswer[] every = Enum.GetValues<SelfBlameAnswer>();

            Assert.Equal(every.OrderBy(answer => answer), Copy.SurveyAnswers.OrderBy(answer => answer));
            Assert.Equal(every.Length, Copy.SurveyAnswers.Select(Copy.SurveyAnswer).Distinct(StringComparer.Ordinal).Count());
        }

        [Theory]
        [MemberData(nameof(LineCaseNames))]
        public void Each_problem_gives_its_exact_development_line(string lineCase)
        {
            LineCase expected = LineCases[lineCase]();

            IEnumerable<string> lines = ProblemsOf(LevelCatalogue.Load(expected.Texts, expected.Pack)).Select(Copy.ProblemLine);

            Assert.Equal(expected.Lines, lines);
        }

        [Fact]
        public void The_development_line_cases_reach_every_kind_of_catalogue_problem()
        {
            var kinds = new SortedSet<string>(StringComparer.Ordinal);
            foreach (Func<LineCase> lineCase in LineCases.Values)
            {
                LineCase broken = lineCase();
                foreach (CatalogueProblem problem in ProblemsOf(LevelCatalogue.Load(broken.Texts, broken.Pack)))
                {
                    kinds.Add(problem.GetType().Name);
                }
            }

            Assert.Equal(CaseNamesOf(typeof(CatalogueProblem)), kinds);
        }

        [Theory]
        [InlineData(LotTextProblem.WrongHeader, "wrong header")]
        [InlineData(LotTextProblem.UnsupportedRulesVersion, "unsupported rules version")]
        [InlineData(LotTextProblem.MissingOrMisplacedLine, "missing or misplaced line")]
        [InlineData(LotTextProblem.BadNumber, "bad number")]
        [InlineData(LotTextProblem.BadSize, "bad size")]
        [InlineData(LotTextProblem.BadVehicle, "bad piece")]
        [InlineData(LotTextProblem.BadColour, "bad colour")]
        [InlineData(LotTextProblem.BadCover, "bad cover")]
        [InlineData(LotTextProblem.BadClue, "bad clue")]
        [InlineData(LotTextProblem.TrailingText, "trailing text")]
        public void Each_LotTextProblem_has_these_words(LotTextProblem problem, string words)
        {
            Assert.Equal(words, Copy.Of(problem));
        }

        [Theory]
        [InlineData(LoadProblem.BlockingCycle, "pieces wait on each other in a cycle")]
        [InlineData(LoadProblem.PillarBlocksPath, "pillar on a path")]
        [InlineData(LoadProblem.AheadWithoutBlocker, "ahead clue on a clear path")]
        [InlineData(LoadProblem.ColourTotalNotMultipleOfThree, "colour total not a multiple of three")]
        [InlineData(LoadProblem.BayCountOutOfRange, "bay count out of range")]
        [InlineData(LoadProblem.PieceOutOfLot, "piece outside the lot")]
        [InlineData(LoadProblem.PiecesOverlap, "pieces overlap")]
        [InlineData(LoadProblem.SizeOutOfRange, "size out of range")]
        [InlineData(LoadProblem.VehicleCountOutOfRange, "piece count out of range")]
        [InlineData(LoadProblem.PiecesNotInAnchorOrder, "pieces not in anchor order")]
        [InlineData(LoadProblem.PillarOutOfLot, "pillar outside the lot")]
        [InlineData(LoadProblem.UnknownPiece, "no such piece")]
        [InlineData(LoadProblem.ClueOnOpenVehicle, "clue on an open piece")]
        public void Each_LoadProblem_has_these_words(LoadProblem problem, string words)
        {
            Assert.Equal(words, Copy.Of(problem));
        }

        /// <summary>A value the engine adds reaches the map's discard arm, which throws UnknownEngineCaseException, and fails this test.</summary>
        [Fact]
        public void The_LotTextProblem_map_gives_every_value_the_engine_declares_words_of_its_own()
        {
            LotTextProblem[] values = Enum.GetValues<LotTextProblem>();

            var words = new HashSet<string>(StringComparer.Ordinal);
            foreach (LotTextProblem value in values)
            {
                words.Add(Copy.Of(value));
            }

            Assert.NotEmpty(values);
            Assert.Equal(values.Length, words.Count);
        }

        /// <summary>A value the engine adds reaches the map's discard arm, which throws UnknownEngineCaseException, and fails this test.</summary>
        [Fact]
        public void The_LoadProblem_map_gives_every_value_the_engine_declares_words_of_its_own()
        {
            LoadProblem[] values = Enum.GetValues<LoadProblem>();

            var words = new HashSet<string>(StringComparer.Ordinal);
            foreach (LoadProblem value in values)
            {
                words.Add(Copy.Of(value));
            }

            Assert.NotEmpty(values);
            Assert.Equal(values.Length, words.Count);
        }

        [Fact]
        public void Every_line_of_the_catalogue_copy_is_printable_ascii_and_holds_no_banned_word()
        {
            IReadOnlyList<string> lines = CatalogueCopy();

            IReadOnlyList<string> broken = lines
                .SelectMany(line => CopyRules.BrokenBy(line).Select(rule => "'" + line + "' " + rule))
                .ToList();

            // The title, the sentence, 10 + 13 map words, and a line per problem of every case above and every broken text.
            Assert.True(lines.Count > 2 + 10 + 13 + LineCases.Count + (2 * BrokenLevelTexts.ByCase.Count),
                "Only " + lines.Count.ToString(CultureInfo.InvariantCulture) + " lines were checked.");
            Assert.True(broken.Count == 0, string.Join("\n", broken));
        }

        [Theory]
        [InlineData("Jam session", "holds the word jam")]
        [InlineData("PARKING", "holds the word parking")]
        [InlineData("a robust run", "holds the word bus")]
        [InlineData("betray", "holds the word tray")]
        [InlineData("Trays", "holds the word tray")]
        [InlineData("caf\u00E9", "holds a character that is not printable ASCII")]
        [InlineData("tab\there", "holds a character that is not printable ASCII")]
        [InlineData("line\n", "holds a character that is not printable ASCII")]
        [InlineData("delete\u007F", "holds a character that is not printable ASCII")]
        public void The_copy_rules_report_each_planted_break(string line, string rule)
        {
            Assert.Equal(new[] { rule }, CopyRules.BrokenBy(line));
        }

        [Theory]
        [InlineData("Covered Lot")]
        [InlineData("slot 0003: line 1, wrong header")]
        [InlineData("~ !\"#$%&'()*+,-./0123456789:;<=>?@[\\]^_`{|}")]
        public void The_copy_rules_pass_printable_ascii_without_a_banned_word(string line)
        {
            Assert.Empty(CopyRules.BrokenBy(line));
        }

        /// <summary>Every string of the catalogue's copy: the title, the problem screen's sentence, the words of both maps, and the development line of every problem the cases and the broken texts give.</summary>
        private static IReadOnlyList<string> CatalogueCopy()
        {
            var lines = new List<string> { Copy.GameTitle, Copy.LevelsNotLoaded };
            foreach (LotTextProblem value in Enum.GetValues<LotTextProblem>())
            {
                lines.Add(Copy.Of(value));
            }

            foreach (LoadProblem value in Enum.GetValues<LoadProblem>())
            {
                lines.Add(Copy.Of(value));
            }

            foreach (Func<LineCase> lineCase in LineCases.Values)
            {
                lines.AddRange(lineCase().Lines);
            }

            foreach (FakeLevelTexts fake in BrokenFakes())
            {
                foreach (CatalogueProblem problem in ProblemsOf(LevelCatalogue.Load(fake, ShippedLevels.Form)))
                {
                    lines.Add(Copy.ProblemLine(problem));
                }
            }

            return lines;
        }

        /// <summary>The shipped texts with each broken level text as slot 3 and as the Example, and with each broken presentation file.</summary>
        private static IReadOnlyList<FakeLevelTexts> BrokenFakes()
        {
            var fakes = new List<FakeLevelTexts>();
            FakeLevelTexts shipped = FakeLevelTexts.Shipped();
            foreach (BrokenLevelText broken in BrokenLevelTexts.ByCase.Values)
            {
                fakes.Add(shipped.WithLevel(FakeLevelTexts.Id("greybox-jam-1-a-0003"), broken.Text));
                fakes.Add(shipped.WithExample(broken.Text));
            }

            foreach (string presentation in BrokenPresentations.ByCase.Values)
            {
                fakes.Add(shipped.WithPresentation(presentation));
            }

            return fakes;
        }

        private static IEnumerable<CatalogueProblem> ProblemsOf(CatalogueResult result) => Assert.IsType<CatalogueResult.Broken>(result).Problems;

        /// <summary>The names of the cases nested in a closed set, in ordinal order.</summary>
        private static IEnumerable<string> CaseNamesOf(Type closedSet) => closedSet.GetNestedTypes()
            .Where(type => type.IsSubclassOf(closedSet))
            .Select(type => type.Name)
            .Order(StringComparer.Ordinal);

        private static FakeLevelTexts WithLevel3(Func<string, string> change)
        {
            FakeLevelTexts shipped = FakeLevelTexts.Shipped();
            PuzzleCore.Records.LevelId level = FakeLevelTexts.Id("greybox-jam-1-a-0003");
            return shipped.WithLevel(level, change(shipped.LevelText(level)));
        }

        private static FakeLevelTexts WithExample(Func<string, string> change) =>
            FakeLevelTexts.Shipped().WithExample(change(ShippedLevels.Text(ShippedLevels.ExampleName)));

        private static LineCase Case(FakeLevelTexts texts, params string[] lines) => new() { Texts = texts, Pack = ShippedPacks.Of(ShippedLevels.Form), Lines = lines };

        private static LineCase OfTheCampaign(FakeLevelTexts texts, params string[] lines) => new() { Texts = texts, Pack = ShippedPack.Campaign, Lines = lines };

        /// <summary>Texts the catalogue loads, and the development lines of the problems it gives, in order.</summary>
        private sealed record LineCase
        {
            public required FakeLevelTexts Texts { get; init; }

            /// <summary>The pack loaded from them.</summary>
            public required ShippedPack Pack { get; init; }

            public required IReadOnlyList<string> Lines { get; init; }
        }
    }
}
