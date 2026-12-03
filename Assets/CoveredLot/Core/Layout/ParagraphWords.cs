using System;
using PuzzleCore;

namespace CoveredLot.Core.Layout
{
    /// <summary>
    /// A paragraph's words measured one by one, for <see cref="LineBreaks"/>: the width of each word, in order, and the width
    /// of the space between two words. A run of words is as wide as its words and the spaces between them, as the browser
    /// sets them when no pair of letters across a space is kerned.
    /// </summary>
    public sealed class ParagraphWords : ILineWidths
    {
        public ParagraphWords(ReadOnlyArray<TextWidth> words, TextWidth space)
        {
            Words = words;
            Space = space;
        }

        public ReadOnlyArray<TextWidth> Words { get; }

        public TextWidth Space { get; }

        public int WordCount => Words.Count;

        /// <exception cref="ArgumentOutOfRangeException">The run is empty or reaches past the words.</exception>
        public TextWidth RunWidth(int first, int length)
        {
            if (first < 0 || length < 1 || first + length > Words.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(length), "A run of words holds at least one of the paragraph's words.");
            }

            int width = Space.SixtyFourths * (length - 1);
            for (int word = first; word < first + length; word++)
            {
                width += Words[word].SixtyFourths;
            }

            return new TextWidth(width);
        }
    }
}
