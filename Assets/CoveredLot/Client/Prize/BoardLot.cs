using System.Collections.Generic;
using CoveredLot.Client.Paper;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Shop;
using PuzzleCore;
using PuzzleCore.Jam;

namespace CoveredLot.Client.Prize
{
    /// <summary>
    /// The lot on a prize's board (docs/design-q198/pick/reward.html, "PIECES"): few pieces, so that the new ground shows between
    /// them, and long ones in its corners.
    /// </summary>
    internal static class BoardLot
    {
        /// <summary>On BRASS the pieces are shorter and stand in the corners alone, which leaves the star in its middle free; the fourth corner is the gold's.</summary>
        public static PicturedLot Of(LotSkin ground, LotCells cells)
        {
            bool hasAStar = ground == LotSkin.Brass;
            int length = hasAStar ? PicturedPiece.UsualLength : 3;
            var pieces = new List<PicturedPiece>
            {
                Piece(row: 0, column: cells.Across - length, Facing.East, Swatch.Blue, length),
                Piece(row: 0, column: 0, Facing.North, Swatch.Green, PicturedPiece.UsualLength),
                Piece(row: cells.Down - length, column: cells.Across - 1, Facing.South, Swatch.Red, length),
            };
            if (!hasAStar)
            {
                pieces.Add(Piece(row: cells.Down > 8 ? 3 : 2, column: 2, Facing.West, Swatch.Orange, PicturedPiece.UsualLength));

                // Only a tablet's lot, the widest, has the room for it.
                pieces.Add(Piece(row: 4, column: 6, Facing.East, Swatch.Pink, length));
            }

            return PicturedLot.With(pieces, cells);
        }

        private static PicturedPiece Piece(int row, int column, Facing facing, Swatch swatch, int length) => new(row, column, facing, Option.Some(swatch), length);
    }
}
