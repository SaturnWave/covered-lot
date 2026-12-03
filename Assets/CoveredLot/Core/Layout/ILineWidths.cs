namespace CoveredLot.Core.Layout
{
    /// <summary>
    /// A paragraph's words as <see cref="LineBreaks"/> reads them: how many there are, and how wide a run of them stands on
    /// one line, a space between each two, as the text generator sets the run. A game screen measures each run as one
    /// text, so that its letters' pairs and the generator's rounding count as they will on the line; the tests sum the
    /// widths Chrome gives each word (<see cref="ParagraphWords"/>).
    /// </summary>
    public interface ILineWidths
    {
        /// <summary>How many words the paragraph has.</summary>
        int WordCount { get; }

        /// <summary>The width of <paramref name="length"/> words, from the one at <paramref name="first"/>, on one line.</summary>
        TextWidth RunWidth(int first, int length);
    }
}
