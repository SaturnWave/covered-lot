using PuzzleCore;

namespace CoveredLot.Core.Pictures
{
    /// <summary>
    /// One run of a tag row as the design shows it (Covered Lot v2: the tags rows, where each colour stands as its swatch
    /// with its mark, then its letter): words, or a colour. "not R, not Y" is the words "not ", the colour red, the words
    /// ", not " and the colour yellow. Closed; only the tags picture makes parts.
    /// </summary>
    public abstract class TagPart
    {
        private TagPart()
        {
        }

        /// <summary>Words, shown as they are, spaces included.</summary>
        public sealed class Words : TagPart
        {
            internal Words(string text) => Text = text;

            public string Text { get; }
        }

        /// <summary>A colour: its swatch, with its mark, and then its letter.</summary>
        public sealed class Colour : TagPart
        {
            internal Colour(ColourId colour)
            {
                Swatch = Palette.SwatchOf(colour);
                Letter = Palette.LetterOf(colour);
            }

            public Swatch Swatch { get; }

            public string Letter { get; }
        }
    }
}
