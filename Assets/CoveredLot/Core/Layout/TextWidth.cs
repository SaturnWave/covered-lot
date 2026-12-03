using System;

namespace CoveredLot.Core.Layout
{
    /// <summary>
    /// A width of set text, in sixty-fourths of a panel unit, as the text generator measures a word or a space: as fine as
    /// the browser's layout units, so that lines break where the design's browser breaks them (<see cref="LineBreaks"/>).
    /// Never negative. A type of its own (CS-8), so that a width of text cannot be passed as a count of panel units.
    /// </summary>
    public readonly struct TextWidth
    {
        /// <summary>How many of its units make a panel unit.</summary>
        public const int PerUnit = 64;

        /// <exception cref="ArgumentOutOfRangeException"><paramref name="sixtyFourths"/> is negative.</exception>
        public TextWidth(int sixtyFourths)
        {
            if (sixtyFourths < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(sixtyFourths), "A width of text is never negative.");
            }

            SixtyFourths = sixtyFourths;
        }

        public int SixtyFourths { get; }
    }
}
