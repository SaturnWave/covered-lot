using UnityEngine;

namespace CoveredLot.Client.Paper
{
    /// <summary>The line that a part of a tarp is turned over.</summary>
    internal readonly struct ClothFold
    {
        private readonly Vector2 _from;
        private readonly Vector2 _along;

        public ClothFold(Vector2 from, Vector2 to)
        {
            _from = from;
            _along = (to - from).normalized;
        }

        /// <summary>Where a point of that part lies once it is turned.</summary>
        public Vector2 Mirror(Vector2 point) => (2f * (_from + (Vector2.Dot(point - _from, _along) * _along))) - point;
    }
}
