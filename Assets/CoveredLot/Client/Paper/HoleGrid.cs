using System;
using UnityEngine;

namespace CoveredLot.Client.Paper
{
    /// <summary>Where the holes of so many days lie on a stub: in rows of as many, the last one as it comes, told from the first hole's upper left corner.</summary>
    internal readonly struct HoleGrid
    {
        /// <summary>The room between two holes where there are many, as a share of the step from one to the next.</summary>
        private const float BetweenMany = 0.3f;

        /// <param name="count">How many holes there are.</param>
        /// <param name="inARow">How many stand in a full row.</param>
        /// <param name="hole">How wide each is.</param>
        /// <param name="between">The room between two in a row.</param>
        /// <param name="betweenRows">The room between two rows.</param>
        public HoleGrid(int count, int inARow, float hole, float between, float betweenRows)
        {
            Count = count;
            InARow = inARow;
            Hole = hole;
            Between = between;
            BetweenRows = betweenRows;
        }

        public int Count { get; }

        public int InARow { get; }

        public float Hole { get; }

        public float Between { get; }

        public float BetweenRows { get; }

        /// <summary>From the first hole's left to the right of the last one in a full row.</summary>
        public float Width => (InARow * (Hole + Between)) - Between;

        public float Height => (Rows * (Hole + BetweenRows)) - BetweenRows;

        private int Rows => (Count + InARow - 1) / InARow;

        /// <summary>
        /// A hundred holes or a year's, in the room that thirty have: in rows as wide as those, with the fewest in each that
        /// leave the rows no higher (docs/design-q198/pick/shop.html, "manyHoles"). The rows are of such a number that the last
        /// of them is full, or nearly.
        /// </summary>
        /// <param name="count">A hundred, or 365.</param>
        /// <param name="width">How wide a row is.</param>
        /// <param name="most">How high all the rows may be.</param>
        public static HoleGrid OfMany(int count, float width, float most)
        {
            int[] inARow = count switch
            {
                100 => new[] { 10, 20, 25 },
                365 => new[] { 23, 37, 46 },
                _ => throw new ArgumentOutOfRangeException(nameof(count), count, "No rows are known for this many holes."),
            };
            foreach (int holes in inARow)
            {
                HoleGrid grid = Of(holes);
                if (grid.Height <= most)
                {
                    return grid;
                }
            }

            // In less room than any window leaves them, the smallest holes stand a little past it.
            return Of(inARow[^1]);

            HoleGrid Of(int holes)
            {
                float step = width / (holes - BetweenMany);
                float between = BetweenMany * step;
                return new HoleGrid(count, holes, step - between, between, between);
            }
        }

        /// <summary>Rows that each reach from side to side, with holes of this width.</summary>
        /// <param name="width">How wide a row is.</param>
        /// <param name="step">From one row's holes to the next one's.</param>
        public static HoleGrid Filling(float width, int count, int inARow, float hole, float step) =>
            new(count, inARow, hole, between: ((width - hole) / (inARow - 1)) - hole, betweenRows: step - hole);

        /// <summary>The same rows, all of it larger or smaller by this much.</summary>
        public HoleGrid Scaled(float by) => new(Count, InARow, Hole * by, Between * by, BetweenRows * by);

        public Vector2 MiddleOf(int index) =>
            (Vector2.one * (Hole / 2f)) + new Vector2((index % InARow) * (Hole + Between), (index / InARow) * (Hole + BetweenRows));
    }
}
