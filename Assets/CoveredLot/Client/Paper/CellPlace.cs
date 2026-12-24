using UnityEngine;

namespace CoveredLot.Client.Paper
{
    /// <summary>Where shapes given in cells are drawn: the point they are counted from, a piece's middle or a lot's corner, and how large a cell is.</summary>
    internal readonly struct CellPlace
    {
        private readonly Vector2 _origin;

        public CellPlace(Vector2 origin, float cell)
        {
            _origin = origin;
            Cell = cell;
        }

        /// <summary>A cell's side, in units.</summary>
        public float Cell { get; }

        public Vector2 At(Vector2 point) => _origin + (point * Cell);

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
