using System.Linq;
using UnityEngine;

namespace CoveredLot.Client.Grounds
{
    /// <summary>
    /// The ground for 7 days: stones laid by hand, two courses to a cell (docs/design-q198/pick/grounds.js, "cobble"). No two
    /// corners are cut alike, and each stone has a dark side under it and a light edge along its top.
    /// </summary>
    internal static class CobblePattern
    {
        /// <summary>The tones: the stones' own first, then the side and the edge.</summary>
        private const int StoneTones = 5;
        private const int SideTone = 5;
        private const int EdgeTone = 6;

        /// <summary>The first course's seed, with the courses over the lot counted in, and how far apart two courses' are.</summary>
        private const int FirstSeed = 700;
        private const int SeedStep = 131;
        private const int CoursesBefore = 40;

        // Every measure below is in cells.
        private const float Joint = 0.03f;
        private const float SideDepth = 0.045f;
        private const float EdgeDepth = 0.03f;
        private const float RoomAtTheFoot = 0.02f;

        public static GroundPattern On(PatternPlace place)
        {
            var stones = new Stones(place);
            foreach (int course in Courses.On(place))
            {
                stones.LayACourse(course);
            }

            return stones.Laid();
        }

        private sealed class Stones
        {
            private readonly PatternPlace _place;
            private readonly SlabPolygons _sides;
            private readonly SlabPolygons _edges;
            private readonly SlabPolygons[] _faces;

            public Stones(PatternPlace place)
            {
                _place = place;
                _sides = new SlabPolygons(place.Slab);
                _edges = new SlabPolygons(place.Slab);
                _faces = Enumerable.Range(0, StoneTones).Select(_ => new SlabPolygons(place.Slab)).ToArray();
            }

            public GroundPattern Laid()
            {
                PatternLayer[] faces = _faces.Select((stones, tone) => (PatternLayer)stones.In(tone)).ToArray();
                return new GroundPattern(faces.Prepend(_edges.In(EdgeTone)).Prepend(_sides.In(SideTone)).ToArray());
            }

            public void LayACourse(int course)
            {
                float cell = _place.Cell;
                float height = Courses.HeightIn(_place);
                var dice = new SeededDice(FirstSeed + ((course + CoursesBefore) * SeedStep));
                float x = _place.Slab.xMin - (cell * (0.1f + (0.5f * dice.Roll())));
                while (x < _place.Slab.xMax)
                {
                    float width = cell * (0.44f + (0.3f * dice.Roll()));
                    LayAStone(new Rect(x, course * height, width, height), dice);
                    x += width;
                }
            }

            private void LayAStone(Rect room, SeededDice dice)
            {
                float cell = _place.Cell;
                float[] cuts = { CutOf(dice), CutOf(dice), CutOf(dice), CutOf(dice) };
                float dip = 0.03f * cell * dice.Roll();
                float rise = 0.03f * cell * dice.Roll();
                float left = room.xMin + (Joint * cell);
                float right = room.xMax - (Joint * cell);
                float top = room.yMin + (Joint * cell) + dip;
                float foot = room.yMax - (Joint * cell) - rise - (RoomAtTheFoot * cell);
                Vector2[] face =
                {
                    new(left + cuts[0], top), new(right - cuts[1], top + (dip * 0.4f)),
                    new(right, top + cuts[1]), new(right, foot - cuts[2]),
                    new(right - cuts[2], foot), new(left + cuts[3], foot - (rise * 0.4f)),
                    new(left, foot - cuts[3]), new(left, top + cuts[0]),
                };
                SlabPolygons stone = _faces[dice.Pick(StoneTones)];
                if (!_place.ShowsTheSmallest)
                {
                    stone.Add(face);
                    return;
                }

                _sides.Add(Lowered(face, SideDepth * cell));
                _edges.Add(face);
                stone.Add(Lowered(face, EdgeDepth * cell), foot);
            }

            /// <summary>How much of a corner is cut away.</summary>
            private float CutOf(SeededDice dice) => _place.Cell * (0.05f + (0.08f * dice.Roll()));

            private static Vector2[] Lowered(Vector2[] polygon, float by) => polygon.Select(corner => corner + new Vector2(0f, by)).ToArray();
        }
    }
}
