using System.Collections.Generic;
using UnityEngine;

namespace CoveredLot.Client.Grounds
{
    /// <summary>The courses that stones or boards are laid in, two to a cell, counted from the lot's first row.</summary>
    internal static class Courses
    {
        /// <summary>A course that would show no more of itself than this along the slab's edge is left out.</summary>
        private const float Sliver = 0.15f;

        /// <summary>The height of a course in this place.</summary>
        public static float HeightIn(PatternPlace place) => place.Cell / 2f;

        /// <summary>The courses that show on the slab, from its far edge down.</summary>
        public static IEnumerable<int> On(PatternPlace place)
        {
            float height = HeightIn(place);
            int first = Mathf.FloorToInt((place.Slab.yMin / height) + Sliver);
            int last = Mathf.CeilToInt((place.Slab.yMax / height) - Sliver) - 1;
            for (int course = first; course <= last; course++)
            {
                yield return course;
            }
        }
    }
}
