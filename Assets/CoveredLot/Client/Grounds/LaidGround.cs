using UnityEngine;

namespace CoveredLot.Client.Grounds
{
    /// <summary>A ground's pattern where it lies in an element: its place, and the point of the element where the first cell's upper left corner is.</summary>
    internal readonly struct LaidGround
    {
        public LaidGround(PatternPlace place, Vector2 corner)
        {
            Place = place;
            Corner = corner;
        }

        public PatternPlace Place { get; }

        public Vector2 Corner { get; }
    }
}
