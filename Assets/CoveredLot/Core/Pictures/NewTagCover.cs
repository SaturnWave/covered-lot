using PuzzleCore;

namespace CoveredLot.Core.Pictures
{
    /// <summary>The covered piece on the small lot of a card for a new kind of tag (<see cref="NewTagLot"/>), in the light, its nose to the right.</summary>
    public sealed class NewTagCover
    {
        /// <summary>How many cells it is long.</summary>
        public const int Length = 3;

        internal NewTagCover(int row, int column, Option<Swatch> nose)
        {
            Row = row;
            Column = column;
            Nose = nose;
        }

        /// <summary>Its row, from 0.</summary>
        public int Row { get; }

        /// <summary>The column of its first cell, at its back, from 0.</summary>
        public int Column { get; }

        /// <summary>The colour of its nose, where that has come out from under the tarp; None while the tarp lies over all of it.</summary>
        public Option<Swatch> Nose { get; }
    }
}
