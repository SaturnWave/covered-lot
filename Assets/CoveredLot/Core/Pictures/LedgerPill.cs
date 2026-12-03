using PuzzleCore;

namespace CoveredLot.Core.Pictures
{
    /// <summary>
    /// One pill of the ledger (design sections 8.3 and 9): a colour of the level's vehicles, by its swatch, which paints the
    /// pill's border, and its text, the colour's letter and how many vehicles of it are still covered in the lot: "R 1", or
    /// "Y 0" once none is (BRIEF:15).
    /// </summary>
    public sealed class LedgerPill
    {
        internal LedgerPill(ColourId colour, int covered)
        {
            Colour = colour;
            Swatch = Palette.SwatchOf(colour);
            Text = Copy.PillText(colour, covered);
            Count = Copy.CoveredCount(covered);
            IsEmpty = covered == 0;
        }

        /// <summary>The pill's colour, which a tap on the pill picks for the ledger highlight (P12 item 4).</summary>
        public ColourId Colour { get; }

        public Swatch Swatch { get; }

        /// <summary>"R 1".</summary>
        public string Text { get; }

        /// <summary>The count alone, as the design's pill shows it beside the colour's swatch: "1".</summary>
        public string Count { get; }

        /// <summary>Whether no piece of the colour is still covered: the design dims such a pill while it is not picked.</summary>
        public bool IsEmpty { get; }
    }
}
