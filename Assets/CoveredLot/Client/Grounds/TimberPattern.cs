using System.Collections.Generic;
using System.Linq;
using CoveredLot.Client.Drawing;
using UnityEngine;

namespace CoveredLot.Client.Grounds
{
    /// <summary>
    /// The ground for 30 days: a floor of boards, two to a cell, their ends staggered (docs/design-q198/pick/grounds.js,
    /// "timber"). Each has a light edge above and a dark one below, a little grain, two nails at each end, and some have a knot.
    /// </summary>
    internal static class TimberPattern
    {
        /// <summary>The tones: the boards' own first, then the rest.</summary>
        private const int BoardTones = 5;
        private const int LitTone = 5;
        private const int DarkTone = 6;
        private const int GrainTone = 7;
        private const int PaleGrainTone = 8;
        private const int NailTone = 9;
        private const int KnotTone = 10;

        /// <summary>The first course's seed, with the courses over the lot counted in, and how far apart two courses' are.</summary>
        private const int FirstSeed = 3000;
        private const int SeedStep = 97;
        private const int CoursesBefore = 40;

        /// <summary>The least room between two boards, and the width of an edge where the cells are small, in units.</summary>
        private const float LeastJoint = 0.3f;
        private const float SmallEdge = 0.6f;

        // Every measure below is in cells.
        private const float Joint = 0.018f;
        private const float GrainWidth = 0.018f;
        private const float NailSize = 0.05f;

        public static GroundPattern On(PatternPlace place)
        {
            var boards = new Boards(place);
            foreach (int course in Courses.On(place))
            {
                boards.LayACourse(course);
            }

            return boards.Laid();
        }

        private sealed class Boards
        {
            private readonly PatternPlace _place;
            private readonly float _cell;
            private readonly SlabPolygons[] _faces;
            private readonly SlabPolygons _lit;
            private readonly SlabPolygons _dark;
            private readonly SlabPolygons _nails;
            private readonly SlabPolygons _knots;
            private readonly SlabPolygons _cores;
            private readonly List<Vector2[]> _grain = new();
            private readonly List<Vector2[]> _paleGrain = new();

            public Boards(PatternPlace place)
            {
                _place = place;
                _cell = place.Cell;
                _faces = Enumerable.Range(0, BoardTones).Select(_ => new SlabPolygons(place.Slab)).ToArray();
                _lit = new SlabPolygons(place.Slab);
                _dark = new SlabPolygons(place.Slab);
                _nails = new SlabPolygons(place.Slab);
                _knots = new SlabPolygons(place.Slab);
                _cores = new SlabPolygons(place.Slab);
            }

            /// <summary>Boards lie side by side, so what is on all of them can be drawn after all their faces.</summary>
            public GroundPattern Laid()
            {
                float thin = GrainWidth * _cell;
                IEnumerable<PatternLayer> faces = _faces.Select((boards, tone) => (PatternLayer)boards.In(tone));
                var marks = new PatternLayer[]
                {
                    _lit.In(LitTone), _dark.In(DarkTone),
                    new PatternLayer.Lines(GrainTone, _grain, thin), new PatternLayer.Lines(PaleGrainTone, _paleGrain, thin),
                    _knots.In(GrainTone), _cores.In(KnotTone), _nails.In(NailTone),
                };
                return new GroundPattern(faces.Concat(marks).ToArray());
            }

            public void LayACourse(int course)
            {
                float height = Courses.HeightIn(_place);
                var dice = new SeededDice(FirstSeed + ((course + CoursesBefore) * SeedStep));
                float x = _place.Slab.xMin - (_cell * 3.2f * dice.Roll());
                while (x < _place.Slab.xMax)
                {
                    float width = _cell * (2.3f + (2.1f * dice.Roll()));
                    float joint = Mathf.Max(Joint * _cell, LeastJoint);
                    LayABoard(Rect.MinMaxRect(x + joint, (course * height) + joint, x + width - joint, ((course + 1) * height) - joint), dice);
                    x += width;
                }
            }

            private void LayABoard(Rect board, SeededDice dice)
            {
                _faces[dice.Pick(BoardTones)].Add(board);
                float lit = _place.ShowsTheSmallest ? 0.026f * _cell : SmallEdge;
                float dark = _place.ShowsTheSmallest ? 0.03f * _cell : SmallEdge;
                _lit.Add(new Rect(board.x, board.y, board.width, lit));
                _dark.Add(new Rect(board.x, board.yMax - dark, board.width, dark));
                if (_place.ShowsTheSmallest)
                {
                    DrawGrain(board, dice);
                    DriveNails(board.x + (0.09f * _cell), board);
                    DriveNails(board.xMax - (0.14f * _cell), board);
                }
            }

            private void DriveNails(float x, Rect board)
            {
                float size = NailSize * _cell;
                _nails.Add(new Rect(x, board.y + (board.height * 0.22f), size, size));
                _nails.Add(new Rect(x, board.y + (board.height * 0.66f), size, size));
            }

            /// <summary>Three lines along the board. Two boards in five have a knot, and the lines part round it.</summary>
            private void DrawGrain(Rect board, SeededDice dice)
            {
                bool isKnotted = dice.Roll() < 0.42f;
                var knot = new Vector2(
                    board.x + (board.width * (0.25f + (0.5f * dice.Roll()))),
                    board.y + (board.height * (0.42f + (0.16f * dice.Roll()))));
                for (int line = -1; line <= 1; line++)
                {
                    float from = board.x + (_cell * (0.2f + (0.5f * dice.Roll())));
                    float to = board.xMax - (_cell * (0.2f + (0.7f * dice.Roll())));
                    float level = knot.y + (line * board.height * 0.27f);
                    float wave = 6f * dice.Roll();
                    if (line == 0 && isKnotted)
                    {
                        AddLine(_grain, new[] { new Vector2(from, level), new Vector2(knot.x - (0.24f * _cell), level) });
                        AddLine(_grain, new[] { new Vector2(knot.x + (0.24f * _cell), level), new Vector2(to, level) });
                        continue;
                    }

                    var points = new List<Vector2>();
                    for (float x = from; x <= to; x += 0.16f * _cell)
                    {
                        float bend = isKnotted ? line * 0.035f * _cell * Mathf.Exp(-Square((x - knot.x) / (0.2f * _cell))) : 0f;
                        points.Add(new Vector2(x, level + (0.012f * _cell * Mathf.Sin((x / _cell * 1.7f) + wave)) + bend));
                    }

                    AddLine(line == 1 ? _paleGrain : _grain, points);
                }

                if (isKnotted)
                {
                    _knots.Add(CutBox(knot, new Vector2(0.26f, 0.12f) * _cell, 0.05f * _cell));
                    _cores.Add(CutBox(knot, new Vector2(0.15f, 0.064f) * _cell, 0.026f * _cell));
                }
            }

            /// <summary>Adds the part of a line whose points lie on the slab.</summary>
            private void AddLine(List<Vector2[]> lines, IEnumerable<Vector2> points)
            {
                Rect slab = _place.Slab;
                Vector2[] onTheSlab = points
                    .Where(point => point.x >= slab.xMin && point.x <= slab.xMax && point.y >= slab.yMin && point.y <= slab.yMax)
                    .ToArray();
                if (onTheSlab.Length > 1)
                {
                    lines.Add(onTheSlab);
                }
            }

            /// <summary>A box round its middle, its corners cut.</summary>
            private static Vector2[] CutBox(Vector2 middle, Vector2 size, float cut)
            {
                var corners = new Vector2[8];
                Vector2 corner = middle - (size / 2f);
                Shapes.Octagon(corners, corner.x, corner.y, size.x, size.y, cut);
                return corners;
            }

            private static float Square(float value) => value * value;
        }
    }
}
