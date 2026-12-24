using PuzzleCore.Jam;

namespace CoveredLot.Core.Pictures
{
    /// <summary>An open piece on the small lot of a card for a new kind of tag (<see cref="NewTagLot"/>), a pair of cells long.</summary>
    public sealed class NewTagPiece
    {
        internal NewTagPiece(int row, int column, Facing facing, Swatch colour, bool isLit)
        {
            Row = row;
            Column = column;
            Facing = facing;
            Colour = colour;
            IsLit = isLit;
        }

        /// <summary>The row of its upper or left cell, from 0.</summary>
        public int Row { get; }

        /// <summary>The column of its upper or left cell, from 0.</summary>
        public int Column { get; }

        /// <summary>Where its nose points.</summary>
        public Facing Facing { get; }

        public Swatch Colour { get; }

        /// <summary>Whether it stands in the light, as what the tag speaks of does.</summary>
        public bool IsLit { get; }
    }
}
