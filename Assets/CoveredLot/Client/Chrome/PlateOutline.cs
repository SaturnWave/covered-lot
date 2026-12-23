using CoveredLot.Client.Drawing;
using UnityEngine;

namespace CoveredLot.Client.Chrome
{
    /// <summary>
    /// The shape of a plate and of its base under it: a rectangle with its corners cut, with only its upper ones cut, as a
    /// sheet's are that stands on the window's foot, or with its left side drawn out to a nose, as the key's is that takes a
    /// letter back. Closed set.
    /// </summary>
    public readonly struct PlateOutline
    {
        /// <summary>How many points an outline has; a corner that is not cut has two of them at one place.</summary>
        internal const int PointCount = 8;

        private PlateOutline(int left, int right, bool isSquareAtTheFoot)
        {
            Left = left;
            Right = right;
            IsSquareAtTheFoot = isSquareAtTheFoot;
        }

        /// <summary>How far the corners at the left are cut, in units.</summary>
        internal int Left { get; }

        /// <summary>How far the corners at the right are cut, in units.</summary>
        internal int Right { get; }

        /// <summary>Whether the two corners at the foot are not cut.</summary>
        internal bool IsSquareAtTheFoot { get; }

        /// <summary>All four corners cut so far, in units.</summary>
        public static PlateOutline Cut(int chamfer) => new(chamfer, chamfer, isSquareAtTheFoot: false);

        /// <summary>Only the upper corners cut, so far, in units.</summary>
        public static PlateOutline SquareAtTheFoot(int chamfer) => new(chamfer, chamfer, isSquareAtTheFoot: true);

        /// <summary>The corners at the right cut by the chamfer, and those at the left farther, by the nose.</summary>
        /// <remarks>Every call names both, as two whole numbers side by side would swap unseen.</remarks>
        public static PlateOutline WithANose(int chamfer, int nose) => new(nose, chamfer, isSquareAtTheFoot: false);

        /// <summary>Writes the outline of a plate at that place, clockwise from its upper left corner.</summary>
        internal void Write(Vector2[] into, Rect place)
        {
            float left = IsSquareAtTheFoot ? 0f : Left;
            float right = IsSquareAtTheFoot ? 0f : Right;
            into[0] = new Vector2(place.xMin + Left, place.yMin);
            into[1] = new Vector2(place.xMax - Right, place.yMin);
            into[2] = new Vector2(place.xMax, place.yMin + Right);
            into[3] = new Vector2(place.xMax, place.yMax - right);
            into[4] = new Vector2(place.xMax - right, place.yMax);
            into[5] = new Vector2(place.xMin + left, place.yMax);
            into[6] = new Vector2(place.xMin, place.yMax - left);
            into[7] = new Vector2(place.xMin, place.yMin + Left);
        }
    }
}
