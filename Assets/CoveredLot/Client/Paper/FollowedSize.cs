using UnityEngine;

namespace CoveredLot.Client.Paper
{
    /// <summary>
    /// The size of an element from which another takes its own room. The layout rounds a size to the display's pixels by where
    /// the element stands, and the room that is taken may move it: an answer to each change could go back and forth between
    /// two sizes for ever. So a change of less than a unit is none.
    /// </summary>
    internal sealed class FollowedSize
    {
        private const float LeastChange = 1f;

        /// <summary>The size to take the room for; zero before the element's first layout.</summary>
        public Vector2 Value { get; private set; }

        /// <summary>Takes the size the element is laid out with now, and returns whether it is another. Before its first layout that is no number, and no change either.</summary>
        public bool Follow(Vector2 laidOut)
        {
            Vector2 change = laidOut - Value;
            if (Mathf.Abs(change.x) >= LeastChange || Mathf.Abs(change.y) >= LeastChange)
            {
                Value = laidOut;
                return true;
            }

            return false;
        }
    }
}
