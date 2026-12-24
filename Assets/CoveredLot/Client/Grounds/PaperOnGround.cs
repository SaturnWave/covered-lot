using UnityEngine;

namespace CoveredLot.Client.Grounds
{
    /// <summary>How a paper lies on a ground, turned but no larger or smaller: where each of its points is there, and back.</summary>
    internal readonly struct PaperOnGround
    {
        private readonly Vector2 _origin;
        private readonly Vector2 _along;

        /// <param name="origin">Where the paper's own origin lies on the ground.</param>
        /// <param name="along">The way the paper's first axis runs on the ground, one unit long.</param>
        public PaperOnGround(Vector2 origin, Vector2 along)
        {
            _origin = origin;
            _along = along;
        }

        /// <summary>The way the paper's second axis runs: a quarter turn from the first.</summary>
        private Vector2 Down => new(-_along.y, _along.x);

        public Vector2 ToTheGround(Vector2 onThePaper) => _origin + (_along * onThePaper.x) + (Down * onThePaper.y);

        public Vector2 ToThePaper(Vector2 onTheGround)
        {
            Vector2 from = onTheGround - _origin;
            return new Vector2(Vector2.Dot(from, _along), Vector2.Dot(from, Down));
        }
    }
}
