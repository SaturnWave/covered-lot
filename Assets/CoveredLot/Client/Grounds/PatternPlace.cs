using System;
using CoveredLot.Client.Paper;
using UnityEngine;

namespace CoveredLot.Client.Grounds
{
    /// <summary>
    /// Where a ground's pattern lies: the lot's cells and the slab under them. Every place in it is told from the upper left
    /// corner of the first cell, so that the pattern keeps in line with the cells, whatever the slab has round them.
    /// </summary>
    internal readonly struct PatternPlace : IEquatable<PatternPlace>
    {
        /// <summary>Under this size of a cell the smallest marks of a pattern would be thinner than a pixel.</summary>
        private const float SmallCell = 20f;

        public PatternPlace(float cell, LotCells cells, Rect slab)
        {
            Cell = cell;
            Cells = cells;
            Slab = slab;
        }

        /// <summary>The side of a cell, in units.</summary>
        public float Cell { get; }

        public LotCells Cells { get; }

        /// <summary>What the pattern covers. It begins over the first cell's corner and to the left of it where the slab has a rim.</summary>
        public Rect Slab { get; }

        /// <summary>The width of all the cells.</summary>
        public float Across => Cells.Across * Cell;

        /// <summary>The height of all the cells.</summary>
        public float Down => Cells.Down * Cell;

        /// <summary>Whether a pattern shows its smallest marks: nails, grain, chips, and the sides of its stones.</summary>
        public bool ShowsTheSmallest => Cell >= SmallCell;

        /// <summary>The place on a slab that reaches as far past the cells on every side.</summary>
        public static PatternPlace OnASlab(float cell, LotCells cells, float rim) =>
            new(cell, cells, new Rect(-rim, -rim, (cells.Across * cell) + (2f * rim), (cells.Down * cell) + (2f * rim)));

        public bool Equals(PatternPlace other) =>
            Cell.Equals(other.Cell) && Cells.Across == other.Cells.Across && Cells.Down == other.Cells.Down && Slab.Equals(other.Slab);

        public override bool Equals(object? obj) => obj is PatternPlace other && Equals(other);

        public override int GetHashCode() => unchecked((((((Cell.GetHashCode() * 397) ^ Cells.Across) * 397) ^ Cells.Down) * 397) ^ Slab.GetHashCode());
    }
}
