using UnityEngine;

namespace CoveredLot.Client.Paper
{
    /// <summary>Where a piece is drawn whose shapes are given in cells about its middle: that middle, and how large a cell is.</summary>
    internal readonly struct CellPlace
    {
        private readonly Vector2 _middle;

        public CellPlace(Vector2 middle, float cell)
        {
            _middle = middle;
            Cell = cell;
        }

        /// <summary>A cell's side, in units.</summary>
        public float Cell { get; }

        public Vector2 At(Vector2 point) => _middle + (point * Cell);

        public Vector2[] Of(Vector2[] shape)
        {
            var placed = new Vector2[shape.Length];
            for (int point = 0; point < shape.Length; point++)
            {
                placed[point] = At(shape[point]);
            }

            return placed;
        }
    }
}
