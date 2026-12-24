using System;
using PuzzleCore;
using PuzzleCore.Jam;

namespace CoveredLot.Core.Pictures
{
    /// <summary>
    /// The level colours the screen can show (design section 8.1): colour ids 1 to 6, each with its swatch and its letter,
    /// in English the one the engine's level texts write for it (LotText.ColourLetters, R B Y G P O). A colour id can be up to
    /// 15, but a level text has letters for 1 to 6 only, so every level the catalogue loads uses those six; any other id throws.
    /// </summary>
    public static class Palette
    {
        /// <summary>The swatches of the colour ids 1 to 6, in their order.</summary>
        public static ReadOnlyArray<Swatch> Swatches { get; } =
            ReadOnlyArray.Of(Swatch.Red, Swatch.Blue, Swatch.Yellow, Swatch.Green, Swatch.Pink, Swatch.Orange);

        /// <summary>The swatch of a level colour.</summary>
        /// <exception cref="ArgumentOutOfRangeException">The colour id is not 1 to 6.</exception>
        public static Swatch SwatchOf(ColourId colour) => colour.Value switch
        {
            1 => Swatch.Red,
            2 => Swatch.Blue,
            3 => Swatch.Yellow,
            4 => Swatch.Green,
            5 => Swatch.Pink,
            6 => Swatch.Orange,
            _ => throw new ArgumentOutOfRangeException(nameof(colour), "The palette has swatches for the colour ids 1 to 6 only."),
        };

        /// <summary>The shape a swatch wears in the design: red a disc, blue a bar, yellow a ring, green a diamond, pink a square, orange a plus.</summary>
        public static MarkShape MarkOf(Swatch swatch) => swatch switch
        {
            Swatch.Red => MarkShape.Disc,
            Swatch.Blue => MarkShape.Bar,
            Swatch.Yellow => MarkShape.Ring,
            Swatch.Green => MarkShape.Diamond,
            Swatch.Pink => MarkShape.Square,
            Swatch.Orange => MarkShape.Plus,
            _ => throw new ArgumentOutOfRangeException(nameof(swatch), "The palette has no mark for this swatch."),
        };

        /// <summary>The letter of a level colour, as the tags and the screen write it: "R" for colour id 1.</summary>
        /// <exception cref="ArgumentOutOfRangeException">The colour id is not 1 to 6.</exception>
        public static string LetterOf(ColourId colour)
        {
            // default(ColourId) skips the engine's constructor and has the value 0, which names no colour.
            if (colour.Value < ColourId.MinValue || colour.Value > Swatches.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(colour), "The palette has letters for the colour ids 1 to 6 only.");
            }

            return Copy.ColourLetters.Substring(colour.Value - 1, 1);
        }
    }
}
