using System;
using System.Collections.Generic;
using System.Globalization;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Development;
using CoveredLot.Core.Languages;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Session;
using CoveredLot.Core.Settings;
using PuzzleCore;
using PuzzleCore.Jam;
using PuzzleCore.Rules;

namespace CoveredLot.Core
{
    /// <summary>
    /// Every string the game shows lives here, so a change of wording is a one-line edit (design section 9). The copy keeps
    /// the text rules (<see cref="TextRules"/>): it is printable ASCII and holds none of the banned words, development lines
    /// included. It writes numbers with the invariant culture only, so a line reads the same on every device. It holds the
    /// game's title, the entries' titles, the buttons and the headings, the rules, the HUD's lines, the status lines, the
    /// end card's lines, the board's and the tags list's words and glyphs, the problem screen's lines, and the development
    /// line and its culture button. The pictures hold every string they show, so the members that only the pictures use are
    /// internal, and the public ones are what the screens show by themselves. What a player can meet says its English here
    /// and is translated by its name (CopyWords.cs).
    /// </summary>
    public static partial class Copy
    {
        /// <summary>The game's name: the title the first screen shows, and the product name of the builds.</summary>
        public const string GameTitle = "Covered Lot";

        /// <summary>The problem screen's one sentence for players, whatever the catalogue's problems are.</summary>
        public static string LevelsNotLoaded => Say("Some levels could not be loaded.");

        /// <summary>
        /// The button that goes to the level list: on the top bar, and on the win card, the fail card and the leave card;
        /// and the owner's plate on the home's bar (Q179).
        /// </summary>
        public static string Levels => Say("Levels");

        /// <summary>The top bar's button that starts the level again.</summary>
        public static string Restart => Say("Restart");

        /// <summary>The heading of the ledger, before its pills.</summary>
        public static string StillCoveredHeading => Say("Still covered:");

        /// <summary>The heading of the tags list, above its rows.</summary>
        public static string TagsHeading => Say("Tags:");

        /// <summary>The win card's heading.</summary>
        public static string ClearedHeading => Say("Cleared!");

        /// <summary>The win card's button that plays the level again.</summary>
        public static string PlayAgain => Say("Play again");

        /// <summary>The win card's button that opens the next entry of the list; the card has none after the last entry.</summary>
        public static string NextLevel => Say("Next level");

        /// <summary>The fail card's button that starts the level again.</summary>
        public static string Retry => Say("Retry");

        /// <summary>The heading of the pencil-mark wheel, which a long press on a covered tile opens (P12 item 4).</summary>
        public static string PencilWheelHeading => Say("Mark the colours it could be.");

        /// <summary>The pencil-mark wheel's button that closes it.</summary>
        public static string Done => Say("Done");

        /// <summary>The Insight button while a cover is being picked, which stops picking; and the withdrawal's confirmation's way back.</summary>
        public static string Cancel => Say("Cancel");

        /// <summary>What the status line says while a cover is being picked for Insight.</summary>
        public static string PickACover => Say("Pick a cover to lift.");

        /// <summary>The button that opens the rules: on the level list, and on the play screen's top bar.</summary>
        public static string RulesButton => Say("Rules");

        /// <summary>The heading of the rules.</summary>
        public static string RulesHeading => Say("How to play");

        /// <summary>The rules' button that closes them and shows again the screen they cover; and the leave card's, which takes it away (P12 item 6).</summary>
        public static string Back => Say("Back");

        /// <summary>The first launch's prompt over the tester code's field (P12).</summary>
        public const string TesterCodePrompt = "Type the tester code from your invitation.";

        /// <summary>The first launch's button that takes the typed code.</summary>
        public const string Start = "Start";

        /// <summary>The first launch's line after a code that is not one.</summary>
        public const string NotATesterCode = "That is not a tester code. Check it and try again.";

        /// <summary>A tester's button that leaves a level for the home screen, where the owner's reads Levels (P12).</summary>
        public static string Home => Say("Home");

        /// <summary>The home screen's button that plays the next level.</summary>
        public static string Play => Say("Play");

        /// <summary>The home screen's line once every level of a form of the greybox test is done.</summary>
        public const string TestDone = "You have played every level. Thank you for testing!";

        /// <summary>The home screen's line once every level of the campaign is won (Q118).</summary>
        public static string CampaignDone => Say("You have played every level. An update may bring more.");

        /// <summary>The home screen's line once every level of the pack is done.</summary>
        public static string AllPlayedNote(ShippedPack pack) => pack == ShippedPack.Campaign ? CampaignDone : TestDone;

        /// <summary>What a covered vehicle's label shows in place of its colour's letter, as in "?v".</summary>
        internal const string HiddenColourGlyph = "?";

        /// <summary>What a pillar's cell shows.</summary>
        internal const string PillarGlyph = "#";

        /// <summary>The status line after a bump, whatever stands first on the vehicle's path.</summary>
        public static string SomethingInTheWay => Say("Something is in its way.");

        /// <summary>The fail card's sentence when every bay is full, Failed(SlotsFull).</summary>
        internal static string AllBaysFull => Say("All bays are full.");

        /// <summary>The fail card's sentence when no vehicle can leave, Failed(NoLegalMove), which no loaded level reaches (BRIEF:47).</summary>
        internal static string NoMovePossible => Say("No move is possible.");

        /// <summary>The fail card's line under "All bays are full.": the rule that frees bays, as the bays left in view show it broken.</summary>
        internal static string ThreeOfOneColourLeave => Say("Three of one colour leave the bays together.");

        private const string PresentationLabel = "presentation";
        private const string IndexLabel = "index";
        private const string ExampleLabel = "example";

        /// <summary>What the development lines call a day's Daily Lot, which has no slot either.</summary>
        private const string DailyLabel = "daily";

        /// <summary>What they call a duel's lot, which has none either.</summary>
        private const string DuelLabel = "duel";

        /// <summary>What stands between the tags of one row of the tags list, as in "not R, not Y".</summary>
        private const string TagSeparator = ", ";

        /// <summary>What stands between the parts of the development line, as in "slot 0024 | par 4".</summary>
        private const string DevLineSeparator = " | ";

        /// <summary>What stands between the parts of the smoke line, as in "...pins them; six-by-six-win: the verdict differs".</summary>
        private const string SmokeSeparator = "; ";

        /// <summary>
        /// The rules, one line each, in the words of the user's design (Covered Lot v2, U19): the goal, how a piece leaves, as
        /// the player's setting has it (Q211), the bays, the set of three, the fail, the tarps with the ledger and the first
        /// tag, the other tags (Q210), marking a tarp and the ledger's tap, and the stars.
        /// </summary>
        public static ReadOnlyArray<string> RulesLines(SlideBy slideBy) => ReadOnlyArray.Of(
            RuleOfTheGoal,
            RuleOfLeaving(slideBy),
            RuleOfTheBays,
            RuleOfThree,
            RuleOfLosing,
            RuleOfTarps,
            RuleOfOtherTags,
            RuleOfMarking,
            RuleOfTheStars);

        private static string RuleOfTheGoal => Say("Get every piece out to win.");

        /// <summary>How a piece leaves, for a player who slides it out.</summary>
        private static string RuleOfDragging => Say("Drag a piece out the way its nose points. It goes only if nothing is in its way.");

        /// <summary>The same for a player who taps it.</summary>
        private static string RuleOfTapping => Say("Tap a piece to send it out the way its nose points. It goes only if nothing is in its way.");

        private static string RuleOfTheBays => Say("Each piece that leaves waits in one of the bays below.");

        private static string RuleOfThree => Say("Three of one colour in the bays leave together and free their bays.");

        private static string RuleOfLosing => Say("If every bay is full, the level is lost.");

        /// <summary>It quotes <see cref="StillCoveredHeading"/> and <see cref="NotTag"/> with the letter for red.</summary>
        private static string RuleOfTarps => Say(
            "Pieces under a tarp hide their colour until they leave. \"Still covered\" counts them by colour. A tag gives a clue: \"not R\" means not red.");

        /// <summary>It quotes <see cref="SameAsAhead"/>, <see cref="DiffersFromAhead"/> and <see cref="TouchesTag"/> with a 2 and the letter for yellow.</summary>
        private static string RuleOfOtherTags => Say(
            "Other tags: \"same as ahead\" means the same colour as the first piece in its way at the start, \"differs from ahead\" a different one, and \"touches 2 Y\" that exactly 2 yellow pieces touch it at the start.");

        /// <summary>It quotes <see cref="StillCoveredHeading"/>.</summary>
        private static string RuleOfMarking => Say(
            "Press and hold a tarp to mark the colours it could be. Tap a colour under \"Still covered\" to outline the tarps with no marks or marked with that colour.");

        /// <summary>It quotes the first words of <see cref="MostBaysUsed"/>.</summary>
        private static string RuleOfTheStars => Say("\"Most bays used\" counts the most bays full at once. Match the par for 3 stars.");

        /// <summary>The rule of how a piece leaves the lot: by a slide of the finger, or by a tap (SETTINGS' Slide by).</summary>
        private static string RuleOfLeaving(SlideBy slideBy) => slideBy switch
        {
            SlideBy.Drag => RuleOfDragging,
            SlideBy.Tap => RuleOfTapping,
            _ => throw new ArgumentOutOfRangeException(nameof(slideBy), slideBy, "Copy has no rule for this way out."),
        };

        /// <summary>What the level list and the top bar call an entry: "Example", "Level 12" for the twelfth listed level, or "Daily Lot".</summary>
        public static string TitleOf(EntryTitle title) => title switch
        {
            EntryTitle.Example => ExampleEntry,
            EntryTitle.Numbered numbered => Filled(LevelEntry, Number(numbered.Number.Value)),
            EntryTitle.Daily => DailyEntry,
            EntryTitle.Duel => DuelEntry,
            _ => throw new ArgumentOutOfRangeException(nameof(title), "Copy has no title for this kind of entry."),
        };

        /// <summary>The name of the small lot on which the game shows how it is played.</summary>
        private static string ExampleEntry => Say("Example");

        /// <summary>A level's name, with its number.</summary>
        private static string LevelEntry => Say("Level {0}");

        /// <summary>The name of the day's lot: <see cref="DailyTitle"/> as a sentence has it.</summary>
        private static string DailyEntry => Say("Daily Lot");

        /// <summary>The name of a duel's lot.</summary>
        private static string DuelEntry => Say("Duel");

        /// <summary>A tester's home screen line (P12): "Level 12 of 91".</summary>
        public static string HomeLine(LevelNumber next, int levels) => Filled(LevelOfAll, Number(next.Value), Number(levels));

        /// <summary>The next level's number, and how many there are.</summary>
        private static string LevelOfAll => Say("Level {0} of {1}");

        /// <summary>The owner's pack button on the level list (P12), naming the pack played now: "Form: A", "Form: B" or "Campaign".</summary>
        public static string PackButton(ShippedPack pack) => pack switch
        {
            ShippedPack.FormA => "Form: A",
            ShippedPack.FormB => "Form: B",
            ShippedPack.Campaign => "Campaign",
            _ => throw new ArgumentOutOfRangeException(nameof(pack), pack, "Copy has no name for this pack."),
        };

        /// <summary>The HUD's line of the bays that are free now (BRIEF:408): "4 bays free", and "1 bay free" for one.</summary>
        public static string BaysFreeLine(int freeBays) => BaysFree.For(freeBays, Number(freeBays));

        /// <summary>How many of the bays are free, over them.</summary>
        private static CountedText BaysFree => SayCounted("1 bay free", "{0} bays free");

        /// <summary>The peak against the par, on the HUD and on the win card (BRIEF:74): "Most bays used: 3 (par 3)".</summary>
        internal static string PeakLine(Peak peak, PeakPar par) => Filled(MostBaysUsed, Number(peak.Bays.Value), Number(par.Bays.Value));

        /// <summary>The most bays the player had full at once, and the lot's par, the fewest that can do.</summary>
        private static string MostBaysUsed => Say("Most bays used: {0} (par {1})");

        /// <summary>The win card's stars: "3 stars", "2 stars" or "1 star".</summary>
        internal static string StarsLine(StarRating rating) => StarsWon.For((int)rating, Number((int)rating));

        /// <summary>How many stars a win has earned, one to three.</summary>
        private static CountedText StarsWon => SayCounted("1 star", "{0} stars");

        /// <summary>A pill of the ledger: the colour's letter, then how many vehicles of it are still covered, "R 1".</summary>
        internal static string PillText(ColourId colour, int covered) => Palette.LetterOf(colour) + " " + Number(covered);

        /// <summary>
        /// The status line after the last tap (design section 9). It is empty before the first tap and after an ignored one,
        /// and reads "Something is in its way." after a bump. After a move it says what the move's events say, in the
        /// engine's order and joined by a space: "Cover lifted: blue." when a covered vehicle left, "Three blue cleared."
        /// when a set left the bays, both when one move did both, and nothing when it did neither. A lift that confirms the
        /// pencil marks shows as a tick on the ghost, not here, so the longest line still fits on one line.
        /// </summary>
        internal static string StatusLine(TapFeedback lastTap) => lastTap switch
        {
            TapFeedback.None or TapFeedback.Ignored => string.Empty,
            TapFeedback.Moved moved => StatusOf(moved.Events),
            TapFeedback.Bumped => SomethingInTheWay,
            _ => throw new ArgumentOutOfRangeException(nameof(lastTap), "Copy has no status line for this kind of tap feedback."),
        };

        /// <summary>The pencil marks on a cover, by their letters in ascending order of the colours' ids, joined by a space: "R B"; empty for none.</summary>
        internal static string PencilMarksText(MarkedColours marks)
        {
            var letters = new List<string>();
            foreach (ColourId colour in marks.Colours)
            {
                letters.Add(Palette.LetterOf(colour));
            }

            return string.Join(" ", letters);
        }

        /// <summary>
        /// What the tags list says for one tag (design section 9): "not R" for a Not tag, "same as ahead" or "differs from
        /// ahead" for an Ahead tag, and "touches 2 Y" for a Touch tag, each colour by its letter.
        /// </summary>
        internal static string TagText(LotClue clue) => clue switch
        {
            LotClue.Not not => Filled(NotTag, Palette.LetterOf(not.Colour)),
            LotClue.Ahead ahead => Of(ahead.Relation),
            LotClue.Touch touch => Filled(TouchesTag, Palette.LetterOf(touch.Colour), Number(touch.Count)),
            _ => throw new UnknownEngineCaseException(clue),
        };

        /// <summary>The letters of the lot's colours, in the order red, blue, yellow, green, pink, orange: one for each, and each another.</summary>
        internal static string ColourLetters => Say("RBYGPO");

        /// <summary>A tag that says which colour the covered piece does not have, by its letter.</summary>
        private static string NotTag => Say("not {0}");

        /// <summary>A tag that says how many pieces of a colour touch the covered one at the start: {0} is the colour's letter and {1} the count.</summary>
        private static string TouchesTag => Say("touches {1} {0}");

        /// <summary>A tag that says the covered piece has the colour of the first piece in its way at the start.</summary>
        private static string SameAsAhead => Say("same as ahead");

        /// <summary>A tag that says it has another.</summary>
        private static string DiffersFromAhead => Say("differs from ahead");

        /// <summary>
        /// The development-only line for one catalogue problem: its source, a colon, and what is wrong, as in
        /// "slot 0003: line 1, wrong header". A listed level is named by its slot in four digits or more, never by its id,
        /// which names the game's pack; the Example and the presentation file name themselves.
        /// </summary>
        public static string ProblemLine(CatalogueProblem problem) => problem switch
        {
            CatalogueProblem.PresentationUnreadable => PresentationLabel + ": missing or unreadable",
            CatalogueProblem.NotAJamPack => PresentationLabel + ": a pack of another game",
            CatalogueProblem.AnotherPack => PresentationLabel + ": another form's pack",
            CatalogueProblem.IndexUnreadable => IndexLabel + ": missing, unreadable or another pack's",
            CatalogueProblem.LevelTextMissing missing => LabelOf(missing.Source) + ": text missing",
            CatalogueProblem.LevelTextMalformed malformed =>
                LabelOf(malformed.Source) + ": line " + Number(malformed.Line) + ", " + Of(malformed.Problem),
            CatalogueProblem.LevelRejected rejected => LabelOf(rejected.Source) + ": " + Of(rejected.Problem) + PieceNote(rejected.Piece),
            CatalogueProblem.PeakParMissing missing => LabelOf(missing.Source) + ": no par in the presentation",
            CatalogueProblem.ExamplePeakParNotFound => ExampleLabel + ": no par found",
            _ => throw new ArgumentOutOfRangeException(nameof(problem), "Copy has no line for this kind of catalogue problem."),
        };

        /// <summary>
        /// The development line (design section 9), which only development builds show, its parts joined by " | ": in a
        /// level, "slot 0024 | par 4 | tr-TR | 1080x2400 | safe 0 63 1080 2247 | cell 47". It names the level by its slot in
        /// four digits or more, or as "example", "daily" or "duel", then its par, the culture, the screen's width and height in
        /// pixels, the safe area as Screen.safeArea gives it (its left, its bottom, its width and its height, in pixels) and
        /// the side of the board's cells in panel units. Off a level it starts at the culture, and before the board's first
        /// layout it has no cell. An empty culture name, the invariant culture's, reads "invariant".
        /// </summary>
        public static string DevLine(DevFacts facts)
        {
            var parts = new List<string>();
            if (facts.Entry.TryGet(out CatalogueEntry? entry))
            {
                parts.Add(entry.Slot.TryGet(out LevelIndex slot) ? SlotLabel(slot) : SlotlessLabel(entry.Title));
                parts.Add("par " + Number(entry.PeakPar.Bays.Value));
            }

            PixelRect safeArea = facts.SafeArea;
            parts.Add(facts.CultureName.Length == 0 ? "invariant" : facts.CultureName);
            parts.Add(Number(facts.Screen.Width.Value) + "x" + Number(facts.Screen.Height.Value));
            parts.Add("safe " + Number(safeArea.X.Value) + " " + Number(safeArea.Y.Value) + " "
                + Number(safeArea.Size.Width.Value) + " " + Number(safeArea.Size.Height.Value));
            if (facts.Board.TryGet(out LotGeometry? board))
            {
                parts.Add("cell " + Number(board.Cell));
            }

            return string.Join(DevLineSeparator, parts);
        }

        private static string SlotlessLabel(EntryTitle title) => title switch
        {
            EntryTitle.Daily => DailyLabel,
            EntryTitle.Duel => DuelLabel,
            _ => ExampleLabel,
        };

        /// <summary>The level list's culture button in development builds, naming the culture set now: "Culture: device", "Culture: tr-TR", "Culture: sv-SE".</summary>
        public static string CultureButton(DevCulture culture) =>
            "Culture: " + (DevCultures.NameOf(culture).TryGet(out string? name) ? name : "device");

        /// <summary>The line a development build logs before it replays the engine's golden records at start (EngineSmoke).</summary>
        public const string EngineSmokeStarting = "EngineSmokeTest: replaying the engine's golden records";

        /// <summary>
        /// The line a development build logs once it has replayed the engine's golden records at start (EngineSmoke): how
        /// many replayed as the engine pins them, as in "EngineSmokeTest: 3 of 3 golden records replay as the engine pins
        /// them", then, for each that did not, its name and the first difference found, as in "six-by-six-win: the verdict
        /// differs", the parts joined by "; ".
        /// </summary>
        public static string EngineSmokeLine(ReadOnlyArray<EngineSmokeCheck> checks)
        {
            var failures = new List<string>();
            int passed = 0;
            foreach (EngineSmokeCheck check in checks)
            {
                if (check.Failure.TryGet(out SmokeFailure failure))
                {
                    failures.Add(check.Record.Name + ": " + Of(failure));
                }
                else
                {
                    passed++;
                }
            }

            failures.Insert(0, "EngineSmokeTest: " + Number(passed) + " of " + Number(checks.Count) + " golden records replay as the engine pins them");
            return string.Join(SmokeSeparator, failures);
        }

        /// <summary>What the smoke line says for each way a golden record can fail; never the enum's own name.</summary>
        public static string Of(SmokeFailure failure) => failure switch
        {
            SmokeFailure.ExampleNotLoaded => "the example did not load",
            SmokeFailure.RecordMissing => "no text for the record",
            SmokeFailure.RecordUnreadable => "the record does not read",
            SmokeFailure.OtherLevel => "the record names another level",
            SmokeFailure.VerdictDiffers => "the verdict differs",
            SmokeFailure.EventsDiffer => "the number of events differs",
            SmokeFailure.FinalStateDiffers => "the final state differs",
            _ => throw new ArgumentOutOfRangeException(nameof(failure), "Copy has no words for this kind of smoke failure."),
        };

        /// <summary>The line a development build logs before it replays every listed level's par path, when its launch asks (P12's gate).</summary>
        public const string ParPathStarting = "ParPathReplay: replaying every listed level of both forms along its par path";

        /// <summary>
        /// The line a development build logs once it has replayed every listed level's par path (ParPathReplay): how many
        /// levels the path won at their par, as in "ParPathReplay: 182 of 182 levels won at their par along their par
        /// paths", then each form whose levels did not load, as in "form B: the levels did not load", and each level that
        /// failed, as in "form A Level 40: not won", the parts joined by "; ".
        /// </summary>
        public static string ParPathLine(ParPathReport report)
        {
            var parts = new List<string>();
            int passed = 0;
            foreach (TestForm form in report.UnloadedForms)
            {
                parts.Add("form " + form + ": the levels did not load");
            }

            foreach (ParPathCheck check in report.Checks)
            {
                if (check.Failure.TryGet(out ParPathFailure failure))
                {
                    parts.Add("form " + check.Form + " " + TitleOf(new EntryTitle.Numbered(check.Level)) + ": " + Of(failure));
                }
                else
                {
                    passed++;
                }
            }

            parts.Insert(0, "ParPathReplay: " + Number(passed) + " of " + Number(report.Checks.Count) + " levels won at their par along their par paths");
            return string.Join(SmokeSeparator, parts);
        }

        /// <summary>What the par-path line says for each way a level can fail the replay; never the enum's own name.</summary>
        public static string Of(ParPathFailure failure) => failure switch
        {
            ParPathFailure.NoParPath => "no par path: unwinnable, or the search ran out of its budget",
            ParPathFailure.NotWon => "not won",
            ParPathFailure.PeakDiffers => "won with other than its par of bays at once",
            _ => throw new ArgumentOutOfRangeException(nameof(failure), "Copy has no words for this kind of par-path failure."),
        };

        /// <summary>What a development line says for each way the engine finds a pc-lot text malformed; never the enum's own name.</summary>
        public static string Of(LotTextProblem problem) => problem switch
        {
            LotTextProblem.WrongHeader => "wrong header",
            LotTextProblem.UnsupportedRulesVersion => "unsupported rules version",
            LotTextProblem.MissingOrMisplacedLine => "missing or misplaced line",
            LotTextProblem.BadNumber => "bad number",
            LotTextProblem.BadSize => "bad size",
            LotTextProblem.BadVehicle => "bad piece",
            LotTextProblem.BadColour => "bad colour",
            LotTextProblem.BadCover => "bad cover",
            LotTextProblem.BadClue => "bad clue",
            LotTextProblem.TrailingText => "trailing text",
            _ => throw new UnknownEngineCaseException(problem),
        };

        /// <summary>What a development line says for each way the engine's loader refuses a level; never the enum's own name.</summary>
        public static string Of(LoadProblem problem) => problem switch
        {
            LoadProblem.BlockingCycle => "pieces wait on each other in a cycle",
            LoadProblem.PillarBlocksPath => "pillar on a path",
            LoadProblem.AheadWithoutBlocker => "ahead clue on a clear path",
            LoadProblem.ColourTotalNotMultipleOfThree => "colour total not a multiple of three",
            LoadProblem.BayCountOutOfRange => "bay count out of range",
            LoadProblem.PieceOutOfLot => "piece outside the lot",
            LoadProblem.PiecesOverlap => "pieces overlap",
            LoadProblem.SizeOutOfRange => "size out of range",
            LoadProblem.VehicleCountOutOfRange => "piece count out of range",
            LoadProblem.PiecesNotInAnchorOrder => "pieces not in anchor order",
            LoadProblem.PillarOutOfLot => "pillar outside the lot",
            LoadProblem.UnknownPiece => "no such piece",
            LoadProblem.ClueOnOpenVehicle => "clue on an open piece",
            _ => throw new UnknownEngineCaseException(problem),
        };

        /// <summary>The glyph of a facing in a vehicle's label, as in the brief's legend: ^ north, &gt; east, v south, &lt; west.</summary>
        internal static string FacingGlyph(Facing facing) => facing switch
        {
            Facing.North => "^",
            Facing.East => ">",
            Facing.South => "v",
            Facing.West => "<",
            _ => throw new UnknownEngineCaseException(facing),
        };

        /// <summary>A vehicle's label: the letter it shows, its colour's or "?", then the glyph of its facing: "B^", "?v".</summary>
        internal static string VehicleLabel(string letter, Facing facing) => letter + FacingGlyph(facing);

        /// <summary>The tags of one row of the tags list, as the row shows them after its badge: "not R, not Y".</summary>
        internal static string TagLine(IReadOnlyList<string> tags) => string.Join(TagSeparator, tags);

        /// <summary>A badge's number: "1".</summary>
        internal static string BadgeText(ClueNumber badge) => Number(badge.Value);

        private static string Of(AheadRelation relation) => relation switch
        {
            AheadRelation.Same => SameAsAhead,
            AheadRelation.Differs => DiffersFromAhead,
            _ => throw new UnknownEngineCaseException(relation),
        };

        /// <summary>The status line after a move with these events: what each event says, in the engine's order, joined by a space.</summary>
        private static string StatusOf(ReadOnlyArray<PuzzleEvent> events)
        {
            var parts = new List<string>();
            foreach (PuzzleEvent item in events)
            {
                if (StatusPartOf(item).TryGet(out string? part))
                {
                    parts.Add(part);
                }
            }

            return InOneLine(ReadOnlyArray.CopyOf(parts));
        }

        /// <summary>
        /// What the status line says for one event of a move: a lifted cover and a cleared set, each with its colour's name;
        /// the exit itself, a win, a fail, a spare and a rewind say nothing. Every kind is named, so that a kind a later
        /// engine adds reaches the discard arm instead of passing unseen; the pin tests catch it at the next sync first.
        /// </summary>
        private static Option<string> StatusPartOf(PuzzleEvent item) => item switch
        {
            PuzzleEvent.CoverLifted lifted => Option.Some(CoverLiftedLine(lifted.Colour)),
            PuzzleEvent.SetCleared cleared => Option.Some(SetClearedLine(cleared.Colour)),
            PuzzleEvent.Exited or PuzzleEvent.Won or PuzzleEvent.Failed or PuzzleEvent.SpareAdded or PuzzleEvent.Rewound => Option.None<string>(),
            _ => throw new UnknownEngineCaseException(item),
        };

        private static string LabelOf(LevelSource source) => source switch
        {
            LevelSource.Example => ExampleLabel,
            LevelSource.Listed listed => SlotLabel(listed.Slot),
            _ => throw new ArgumentOutOfRangeException(nameof(source), "Copy has no label for this kind of level source."),
        };

        /// <summary>A listed level's name in the development lines: its slot in four digits or more, "slot 0003".</summary>
        private static string SlotLabel(LevelIndex slot) => "slot " + slot.Value.ToString("D4", CultureInfo.InvariantCulture);

        /// <summary>" (piece 4)" for the piece a loader problem concerns, or nothing when it concerns none.</summary>
        private static string PieceNote(Option<PieceId> piece) =>
            piece.TryGet(out PieceId id) ? " (piece " + Number(id.Value) + ")" : string.Empty;

        private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);
    }
}
