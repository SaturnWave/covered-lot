using System;
using System.Collections.Generic;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Languages;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Session;
using CoveredLot.Core.Testing;
using PuzzleCore;
using PuzzleCore.Jam;

namespace CoveredLot.Core
{
    /// <summary>
    /// The words of the user's design (Covered Lot v2, docs/design-v2; U19, U21), beside the game's copy and under the same
    /// rules (<see cref="TextRules"/>). The design sets many words in capitals with CSS; USS cannot, so the capitals come from
    /// here: the design's own capital words as they stand, and <see cref="Caps"/> for a line the game already has. Where the
    /// design writes a middle dot or a dash between two words (a dot between "MOST BAYS USED 0" and "PAR 3", a dash between "C3"
    /// and "C4"), the two words are two
    /// strings and the screens draw the mark between them, so every string stays printable ASCII.
    /// </summary>
    public static partial class Copy
    {
        /// <summary>The title's first word, in white.</summary>
        public const string TitleCovered = "COVERED";

        /// <summary>The title's second word, in red; on the home screen it stands on its red plate.</summary>
        public const string TitleLot = "LOT";

        /// <summary>The code ticket's heading, beside its number.</summary>
        public const string TicketHeading = "COVERED LOT";

        /// <summary>The code ticket's number, and the CAMPAIGN ticket's, the home's first ticket (Q180).</summary>
        public const string TicketNumber = "01";

        /// <summary>The heading of the CAMPAIGN ticket on design C's home on a square or wide window (Q180), beside its number.</summary>
        public static string CampaignHeading => Say("CAMPAIGN");

        /// <summary>The CAMPAIGN ticket's small words over the next level's number.</summary>
        public static string NextLevelKicker => Say("NEXT LEVEL");

        /// <summary>The CAMPAIGN ticket's small word over the stars won.</summary>
        public static string StarsKicker => Say("STARS");

        /// <summary>The home screen's heading over the level cells.</summary>
        public static string LevelsHeading => Say("LEVELS");

        /// <summary>The small word over the level's number on the top bar's plate.</summary>
        public static string PlateKicker => Say("LEVEL");

        /// <summary>The ledger's heading, beside its pills.</summary>
        public static string StillCoveredCaption => Say("STILL COVERED");

        /// <summary>The caption under the Insight button.</summary>
        public static string InsightCaption => Say("INSIGHT");

        /// <summary>The caption under the Insight button while a cover is being picked.</summary>
        public static string CancelCaption => Say("CANCEL");

        /// <summary>The caption under the Mark button, and the button's name.</summary>
        public static string MarkCaption => Say("MARK");

        /// <summary>The Mark button's name for screen readers.</summary>
        public static string MarkButton => Say("Mark");

        /// <summary>The word on the PAR flag over the bays.</summary>
        public static string ParFlag => Say("PAR");

        /// <summary>The toast after a tap on a piece that could leave, while pieces leave by a slide (U18).</summary>
        public static string DragHint => Say("Drag it out the way its nose points.");

        /// <summary>The toast while Mark is on: the next tap on a tarp opens its marks.</summary>
        public static string PickACoverToMark => Say("Pick a cover to mark.");

        /// <summary>The number on the tag of the tarp in the rules' picture.</summary>
        public const string RulesArtTag = "1";

        /// <summary>The separator of a tag row's tags, as the words between two tags.</summary>
        internal const string TagSeparatorText = TagSeparator;

        /// <summary>The numbers on these cards of the rules, from 1.</summary>
        public static ReadOnlyArray<string> RuleNumbers(ReadOnlyArray<string> rules) => NumbersTo(rules.Count);

        /// <summary>A line in capitals, as the design sets it: "4 bays free" becomes "4 BAYS FREE".</summary>
        public static string Caps(string line) => line.Replace(SharpS, "SS", StringComparison.Ordinal).ToUpperInvariant();

        /// <summary>The German letter that has no capital in the game's print, and stands as two in a line of capitals.</summary>
        private const string SharpS = "\u00DF";

        /// <summary>The HUD's peak, before the dot: "MOST BAYS USED 3".</summary>
        public static string PeakCaption(Peak peak) => Filled(MostBaysUsedCaption, Number(peak.Bays.Value));

        /// <summary>The most bays full at once so far, under the lot.</summary>
        private static string MostBaysUsedCaption => Say("MOST BAYS USED {0}");

        /// <summary>The HUD's par, after the dot: "PAR 3".</summary>
        public static string ParCaption(PeakPar par) => Filled(ParWithItsNumber, Number(par.Bays.Value));

        /// <summary>The lot's par: the fewest bays that can do.</summary>
        private static string ParWithItsNumber => Say("PAR {0}");

        /// <summary>The number on a level's plate or cell: "12".</summary>
        public static string LevelNumberText(LevelNumber number) => Number(number.Value);

        /// <summary>The line under PLAY on design C's home on a phone or a tall window (Q180): the next level, "LEVEL 7".</summary>
        public static string PlayLine(LevelNumber next) => Filled(LevelToPlay, Number(next.Value));

        /// <summary>The level a plate plays, under the plate's word.</summary>
        private static string LevelToPlay => Say("LEVEL {0}");

        /// <summary>The CAMPAIGN ticket's count of stars (Q180): every level's stars together, "14".</summary>
        public static string StarsWonText(LevelStars stars) => Number(stars.Total);

        /// <summary>The home screen's line once every level is played: "ALL 91 PLAYED".</summary>
        public static string AllPlayedLine(int levels) => Filled(AllLevelsPlayed, Number(levels));

        /// <summary>How many levels there were, once every one is played.</summary>
        private static string AllLevelsPlayed => Say("ALL {0} PLAYED");

        /// <summary>The home screen's tester tag, before the dot: "TESTER K7Q2MU".</summary>
        public static string TesterCaption(TesterCode code) => "TESTER " + code.Text;

        /// <summary>The home screen's tester tag, after the dot: "FORM B".</summary>
        public static string FormCaption(TestForm form) => form switch
        {
            TestForm.A => "FORM A",
            TestForm.B => "FORM B",
            _ => throw new ArgumentOutOfRangeException(nameof(form), form, "Copy has no name for this form."),
        };

        /// <summary>A count of covered pieces on a ledger pill: "2".</summary>
        internal static string CoveredCount(int covered) => Number(covered);

        /// <summary>A cell's name on the mark sheet, by its column's letter and its row's number from 1: "C3" for row 2, column 2.</summary>
        internal static string CellName(int row, int column) => "ABCDEFGH".Substring(column, 1) + Number(row + 1);

        /// <summary>
        /// A tag as the design's runs (<see cref="TagPart"/>): "not " then the colour, the Ahead tag's words, or "touches 2 "
        /// then the colour. Their words and letters read as <see cref="TagText"/> does.
        /// </summary>
        internal static ReadOnlyArray<TagPart> TagParts(LotClue clue) => clue switch
        {
            LotClue.Not not => AroundTheColour(NotTag, not.Colour),
            LotClue.Ahead ahead => ReadOnlyArray.Of<TagPart>(new TagPart.Words(Of(ahead.Relation))),
            LotClue.Touch touch => AroundTheColour(Filled(TouchesTag, PlaceOfTheColour, Number(touch.Count)), touch.Colour),
            _ => throw new UnknownEngineCaseException(clue),
        };

        /// <summary>Where a tag's words have the letter of its colour.</summary>
        private const string PlaceOfTheColour = "{0}";

        /// <summary>A tag's runs: its words before its colour, the colour, and the words after it, where the language has any.</summary>
        private static ReadOnlyArray<TagPart> AroundTheColour(string tag, ColourId colour)
        {
            int place = tag.IndexOf(PlaceOfTheColour, StringComparison.Ordinal);
            string before = tag.Substring(0, place);
            string after = tag.Substring(place + PlaceOfTheColour.Length);
            var parts = new List<TagPart>();
            if (before.Length > 0)
            {
                parts.Add(new TagPart.Words(before));
            }

            parts.Add(new TagPart.Colour(colour));
            if (after.Length > 0)
            {
                parts.Add(new TagPart.Words(after));
            }

            return ReadOnlyArray.CopyOf(parts);
        }

        /// <summary>The toast when a tarp comes off as its piece leaves: "Cover lifted: blue."</summary>
        public static string CoverLiftedLine(ColourId colour) => CoverLifted.For(Palette.SwatchOf(colour));

        /// <summary>A tarp has come off, and shows the colour of the piece under it.</summary>
        private static ColouredText CoverLifted => SayOfColour("Cover lifted: {colour}.");

        /// <summary>The toast when three of a colour leave the bays: "Three blue cleared."</summary>
        public static string SetClearedLine(ColourId colour) => ThreeCleared.For(Palette.SwatchOf(colour));

        /// <summary>Three pieces of a colour have left the bays together.</summary>
        private static ColouredText ThreeCleared => SayOfColour("Three {colour} cleared.");

        /// <summary>The toast when one move both lifted a tarp and cleared its colour, as the status line joins them: "Cover lifted: blue. Three blue cleared."</summary>
        public static string LiftedAndClearedLine(ColourId colour) => InOneLine(ReadOnlyArray.Of(CoverLiftedLine(colour), SetClearedLine(colour)));

        /// <summary>
        /// The six cells of the code ticket for what has been typed (Covered Lot v2: the first launch's code cells): the
        /// typed code as the game reads it, in capitals and without spaces, dashes or invisible characters, one character a
        /// cell, the cells past it empty. The game reads the code from all of what was typed, and the field takes more than
        /// six characters, as the owner's code is longer; past six the cells show the last six, as a one-line field scrolls
        /// to keep what was typed last in view, so a seventh character, a key pressed twice or a full stop pasted with the
        /// code, shows and the first Backspace visibly takes it off.
        /// </summary>
        public static ReadOnlyArray<string> CodeCells(string typed)
        {
            string code = TypedCode.Normalized(typed);
            int first = Math.Max(0, code.Length - TesterCode.Length);
            var cells = new List<string>();
            for (int index = first; index < first + TesterCode.Length; index++)
            {
                cells.Add(index < code.Length ? code.Substring(index, 1) : string.Empty);
            }

            return ReadOnlyArray.CopyOf(cells);
        }

        /// <summary>Where the code ticket's caret stands: under the first empty cell, or none (-1) once six or more are typed.</summary>
        public static int CodeCaret(string typed)
        {
            int length = TypedCode.Normalized(typed).Length;
            return length < TesterCode.Length ? length : -1;
        }

        /// <summary>The colour's name for screen readers on the mark sheet's buttons: "red".</summary>
        public static string ColourName(Swatch swatch) => ColourNames.For(swatch);

        /// <summary>The colours' names by themselves.</summary>
        private static ColouredText ColourNames => SayOfColour("{colour}");

        private static ReadOnlyArray<string> NumbersTo(int count)
        {
            var numbers = new List<string>();
            for (int value = 1; value <= count; value++)
            {
                numbers.Add(Number(value));
            }

            return ReadOnlyArray.CopyOf(numbers);
        }
    }
}
