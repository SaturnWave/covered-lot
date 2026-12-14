using System;
using System.Collections.Generic;
using CoveredLot.Core.Catalogue;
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
        public const string CampaignHeading = "CAMPAIGN";

        /// <summary>The CAMPAIGN ticket's small words over the next level's number.</summary>
        public const string NextLevelKicker = "NEXT LEVEL";

        /// <summary>The CAMPAIGN ticket's small word over the stars won.</summary>
        public const string StarsKicker = "STARS";

        /// <summary>The home screen's heading over the level cells.</summary>
        public const string LevelsHeading = "LEVELS";

        /// <summary>The small word over the level's number on the top bar's plate.</summary>
        public const string PlateKicker = "LEVEL";

        /// <summary>The ledger's heading, beside its pills.</summary>
        public const string StillCoveredCaption = "STILL COVERED";

        /// <summary>The caption under the Insight button.</summary>
        public const string InsightCaption = "INSIGHT";

        /// <summary>The caption under the Insight button while a cover is being picked.</summary>
        public const string CancelCaption = "CANCEL";

        /// <summary>The caption under the Mark button, and the button's name.</summary>
        public const string MarkCaption = "MARK";

        /// <summary>The Mark button's name for screen readers.</summary>
        public const string MarkButton = "Mark";

        /// <summary>The word on the PAR flag over the bays.</summary>
        public const string ParFlag = "PAR";

        /// <summary>The toast after a tap on a piece that could leave, while pieces leave by a slide (U18).</summary>
        public const string DragHint = "Drag it out the way its nose points.";

        /// <summary>The toast while Mark is on: the next tap on a tarp opens its marks.</summary>
        public const string PickACoverToMark = "Pick a cover to mark.";

        /// <summary>The number on the tag of the tarp in the rules' picture.</summary>
        public const string RulesArtTag = "1";

        /// <summary>The separator of a tag row's tags, as the words between two tags.</summary>
        internal const string TagSeparatorText = TagSeparator;

        /// <summary>
        /// The numbers of the rules' cards, 1 to the count of <see cref="RulesLines"/>. Worked out at each read, as the rules
        /// lines are initialised in the other part of this class, in an order C# does not fix across the parts.
        /// </summary>
        public static ReadOnlyArray<string> RuleNumbers => NumbersTo(RulesLines.Count);

        /// <summary>A line in capitals, as the design sets it: "4 bays free" becomes "4 BAYS FREE".</summary>
        public static string Caps(string line) => line.ToUpperInvariant();

        /// <summary>The HUD's peak, before the dot: "MOST BAYS USED 3".</summary>
        public static string PeakCaption(Peak peak) => "MOST BAYS USED " + Number(peak.Bays.Value);

        /// <summary>The HUD's par, after the dot: "PAR 3".</summary>
        public static string ParCaption(PeakPar par) => "PAR " + Number(par.Bays.Value);

        /// <summary>The number on a level's plate or cell: "12".</summary>
        public static string LevelNumberText(LevelNumber number) => Number(number.Value);

        /// <summary>The line under PLAY on design C's home on a phone or a tall window (Q180): the next level, "LEVEL 7".</summary>
        public static string PlayLine(LevelNumber next) => PlateKicker + " " + Number(next.Value);

        /// <summary>The CAMPAIGN ticket's count of stars (Q180): every level's stars together, "14".</summary>
        public static string StarsWonText(LevelStars stars) => Number(stars.Total);

        /// <summary>The home screen's line once every level is played: "ALL 91 PLAYED".</summary>
        public static string AllPlayedLine(int levels) => "ALL " + Number(levels) + " PLAYED";

        /// <summary>The home screen's tester tag, before the dot: "TESTER K7Q2MU".</summary>
        public static string TesterCaption(TesterCode code) => "TESTER " + code.Text;

        /// <summary>The home screen's tester tag, after the dot: "FORM B".</summary>
        public static string FormCaption(TestForm form) => form switch
        {
            TestForm.A => "FORM A",
            TestForm.B => "FORM B",
            _ => throw new ArgumentOutOfRangeException(nameof(form), form, "Copy has no name for this form."),
        };

        /// <summary>The count on the Insight button's badge: "1" while the level can still use its Insight, "0" once it cannot.</summary>
        public static string InsightCount(bool available) => available ? "1" : "0";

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
            LotClue.Not not => ReadOnlyArray.Of<TagPart>(new TagPart.Words("not "), new TagPart.Colour(not.Colour)),
            LotClue.Ahead ahead => ReadOnlyArray.Of<TagPart>(new TagPart.Words(Of(ahead.Relation))),
            LotClue.Touch touch => ReadOnlyArray.Of<TagPart>(new TagPart.Words("touches " + Number(touch.Count) + " "), new TagPart.Colour(touch.Colour)),
            _ => throw new UnknownEngineCaseException(clue),
        };

        /// <summary>The toast when a tarp comes off as its piece leaves: "Cover lifted: blue."</summary>
        public static string CoverLiftedLine(ColourId colour) => "Cover lifted: " + NameOf(colour) + ".";

        /// <summary>The toast when three of a colour leave the bays: "Three blue cleared."</summary>
        public static string SetClearedLine(ColourId colour) => "Three " + NameOf(colour) + " cleared.";

        /// <summary>The toast when one move both lifted a tarp and cleared its colour, as the status line joins them: "Cover lifted: blue. Three blue cleared."</summary>
        public static string LiftedAndClearedLine(ColourId colour) => CoverLiftedLine(colour) + StatusSeparator + SetClearedLine(colour);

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
            string code = TesterCode.Normalized(typed);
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
            int length = TesterCode.Normalized(typed).Length;
            return length < TesterCode.Length ? length : -1;
        }

        /// <summary>The colour's name for screen readers on the mark sheet's buttons: "red".</summary>
        public static string ColourName(Swatch swatch) => swatch switch
        {
            Swatch.Red => "red",
            Swatch.Blue => "blue",
            Swatch.Yellow => "yellow",
            Swatch.Green => "green",
            Swatch.Pink => "pink",
            Swatch.Orange => "orange",
            _ => throw new ArgumentOutOfRangeException(nameof(swatch), "Copy has no name for this swatch."),
        };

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
