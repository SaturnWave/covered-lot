using System;
using System.Collections.Generic;
using UnityEngine;

namespace CoveredLot.Client.Grounds
{
    /// <summary>
    /// A number read at places a step apart all over a slab. Where it is below 0 is inside
    /// (docs/design-q198/pick/grounds.js, "outlines": marching squares).
    /// </summary>
    internal sealed class SlabField
    {
        /// <summary>The corners of a square, clockwise from the upper left one, as steps from it.</summary>
        private static readonly Vector2Int[] Corners = { new(0, 0), new(1, 0), new(1, 1), new(0, 1) };

        private readonly Rect _slab;
        private readonly float _step;
        private readonly int _across;
        private readonly int _down;
        private readonly double[] _values;

        private SlabField(Rect slab, float step, int across, int down, double[] values)
        {
            _slab = slab;
            _step = step;
            _across = across;
            _down = down;
            _values = values;
        }

        /// <summary>Reads the number at each place, given to <paramref name="read"/> in the slab's own units.</summary>
        public static SlabField Read(Rect slab, float step, Func<Vector2, double> read)
        {
            int across = Mathf.CeilToInt(slab.width / step);
            int down = Mathf.CeilToInt(slab.height / step);
            var field = new SlabField(slab, step, across, down, new double[(across + 1) * (down + 1)]);
            return field.With((column, row) => read(field.PlaceOf(column, row)));
        }

        /// <summary>The same places with another number at each, worked out from the ones two fields have there.</summary>
        public static SlabField Of(SlabField one, SlabField other, Func<double, double, double> of) =>
            one.With((column, row) => of(one.At(column, row), other.At(column, row)));

        /// <summary>The same places with another number at each, worked out from the one there.</summary>
        public SlabField Select(Func<double, double> of) => With((column, row) => of(At(column, row)));

        /// <summary>All that is inside, as triangles: each row's whole squares side by side as one box, and what the outline cuts of a square.</summary>
        public PatternLayer.Area Inside(int tone)
        {
            var corners = new List<Vector2>();
            var triangles = new List<int>();
            var part = new List<Vector2>(6);
            for (int row = 0; row < _down; row++)
            {
                int wholeFrom = 0;
                for (int column = 0; column < _across; column++)
                {
                    int inside = CornersInside(column, row);
                    if (inside == Corners.Length)
                    {
                        continue;
                    }

                    AddBox(wholeFrom, column, row, corners, triangles);
                    wholeFrom = column + 1;
                    if (inside > 0)
                    {
                        AddCutSquare(column, row, part, corners, triangles);
                    }
                }

                AddBox(wholeFrom, _across, row, corners, triangles);
            }

            return new PatternLayer.Area(tone, corners, triangles, Outlines());
        }

        /// <summary>
        /// The outlines of what is inside, closed, clockwise on the screen, and round a hole the other way. Past the slab all is
        /// outside, so an outline that comes to the slab's edge goes on along it.
        /// </summary>
        public List<Vector2[]> Outlines()
        {
            var crossings = new Crossings(this);
            for (int row = -1; row <= _down; row++)
            {
                for (int column = -1; column <= _across; column++)
                {
                    int inside = CornersInside(column, row);
                    if (inside > 0 && inside < Corners.Length)
                    {
                        crossings.Join(column, row);
                    }
                }
            }

            return crossings.Followed();
        }

        private SlabField With(Func<int, int, double> value)
        {
            var values = new double[_values.Length];
            for (int row = 0; row <= _down; row++)
            {
                for (int column = 0; column <= _across; column++)
                {
                    values[(row * (_across + 1)) + column] = value(column, row);
                }
            }

            return new SlabField(_slab, _step, _across, _down, values);
        }

        /// <summary>The number at a place, 1 for one past the slab.</summary>
        private double At(int column, int row) =>
            column < 0 || row < 0 || column > _across || row > _down ? 1.0 : _values[(row * (_across + 1)) + column];

        private bool IsInside(int column, int row) => At(column, row) < 0.0;

        /// <summary>Where a place lies; one past the slab lies on its edge.</summary>
        private Vector2 PlaceOf(int column, int row) => new(
            Mathf.Min(_slab.xMax, _slab.xMin + (Mathf.Max(0, column) * _step)),
            Mathf.Min(_slab.yMax, _slab.yMin + (Mathf.Max(0, row) * _step)));

        /// <summary>Where the number passes 0 between two places side by side, one of them inside.</summary>
        private Vector2 Crossing(Vector2Int one, Vector2Int other)
        {
            double here = At(one.x, one.y);
            double there = At(other.x, other.y);
            return Vector2.LerpUnclamped(PlaceOf(one.x, one.y), PlaceOf(other.x, other.y), (float)(here / (here - there)));
        }

        /// <summary>How many corners of the square are inside: with none it lies outside, with all of them inside.</summary>
        private int CornersInside(int column, int row) =>
            (IsInside(column, row) ? 1 : 0) + (IsInside(column + 1, row) ? 1 : 0) + (IsInside(column + 1, row + 1) ? 1 : 0) + (IsInside(column, row + 1) ? 1 : 0);

        /// <summary>Whether the square's middle is inside: where two corners across from each other are, it says whether they are one place or two.</summary>
        private bool IsMiddleInside(int column, int row) =>
            At(column, row) + At(column + 1, row) + At(column + 1, row + 1) + At(column, row + 1) < 0.0;

        private void AddBox(int from, int to, int row, List<Vector2> corners, List<int> triangles)
        {
            if (to > from)
            {
                AddFan(new[] { PlaceOf(from, row), PlaceOf(to, row), PlaceOf(to, row + 1), PlaceOf(from, row + 1) }, corners, triangles);
            }
        }

        /// <param name="part">A list to gather what the outline cuts of the square in, whatever it holds.</param>
        private void AddCutSquare(int column, int row, List<Vector2> part, List<Vector2> corners, List<int> triangles)
        {
            part.Clear();
            var from = new Vector2Int(column, row);
            for (int index = 0; index < Corners.Length; index++)
            {
                Vector2Int here = from + Corners[index];
                Vector2Int next = from + Corners[(index + 1) % Corners.Length];
                bool isInside = IsInside(here.x, here.y);
                if (isInside)
                {
                    part.Add(PlaceOf(here.x, here.y));
                }

                if (isInside != IsInside(next.x, next.y))
                {
                    part.Add(Crossing(here, next));
                }
            }

            bool isTwoPlaces = part.Count == 6 && !IsMiddleInside(column, row);
            if (!isTwoPlaces)
            {
                AddFan(part, corners, triangles);
                return;
            }

            // A corner inside stands between its two crossings in the ring of six: with the first corner inside it is
            // corner, crossing, crossing, corner, crossing, crossing, and otherwise it begins with a crossing.
            int first = IsInside(column, row) ? 0 : 1;
            AddFan(new[] { part[(first + 5) % 6], part[first], part[first + 1] }, corners, triangles);
            AddFan(new[] { part[first + 2], part[first + 3], part[(first + 4) % 6] }, corners, triangles);
        }

        private static void AddFan(IReadOnlyList<Vector2> polygon, List<Vector2> corners, List<int> triangles)
        {
            int start = corners.Count;
            corners.AddRange(polygon);
            for (int index = 2; index < polygon.Count; index++)
            {
                triangles.Add(start);
                triangles.Add(start + index - 1);
                triangles.Add(start + index);
            }
        }

        /// <summary>Where the outlines cross the sides of the squares, and which crossing comes after which.</summary>
        private sealed class Crossings
        {
            private const int None = -1;

            private readonly SlabField _field;

            /// <summary>The sides of the squares that lie level, and as many that stand, each told by the place it begins at.</summary>
            private readonly int _levelSides;
            private readonly Vector2[] _spots;
            private readonly int[] _next;

            /// <summary>The crossings an outline runs on from, in the order they were found.</summary>
            private readonly List<int> _found = new();

            /// <summary>In the square looked at, the sides where the outline leaves the inside and those where it comes back.</summary>
            private readonly List<int> _leaves = new(2);
            private readonly List<int> _comesBack = new(2);

            public Crossings(SlabField field)
            {
                _field = field;
                _levelSides = (field._across + 3) * (field._down + 3);
                _spots = new Vector2[2 * _levelSides];
                _next = new int[2 * _levelSides];
                Array.Fill(_next, None);
            }

            /// <summary>
            /// In a square the outline runs from the side where it leaves the inside to the one where it comes back. Where two
            /// corners across from each other are inside it does so twice.
            /// </summary>
            public void Join(int column, int row)
            {
                var from = new Vector2Int(column, row);
                _leaves.Clear();
                _comesBack.Clear();
                for (int index = 0; index < Corners.Length; index++)
                {
                    Vector2Int here = from + Corners[index];
                    Vector2Int next = from + Corners[(index + 1) % Corners.Length];
                    bool isInside = _field.IsInside(here.x, here.y);
                    if (isInside != _field.IsInside(next.x, next.y))
                    {
                        (isInside ? _leaves : _comesBack).Add(SideBetween(here, next));
                    }
                }

                if (_leaves.Count == 1)
                {
                    RunOn(_leaves[0], _comesBack[0]);
                }
                else if (_leaves.Count == 2)
                {
                    bool toTheNextSide = _field.IsInside(column, row) == _field.IsMiddleInside(column, row);
                    RunOn(_leaves[0], _comesBack[toTheNextSide ? 0 : 1]);
                    RunOn(_leaves[1], _comesBack[toTheNextSide ? 1 : 0]);
                }
            }

            /// <summary>The outlines, each from the crossing found first.</summary>
            public List<Vector2[]> Followed()
            {
                var outlines = new List<Vector2[]>();
                foreach (int start in _found)
                {
                    var outline = new List<Vector2>();
                    int side = start;
                    while (_next[side] != None)
                    {
                        outline.Add(_spots[side]);
                        int next = _next[side];
                        _next[side] = None;
                        side = next;
                    }

                    if (outline.Count > 2)
                    {
                        outlines.Add(outline.ToArray());
                    }
                }

                return outlines;
            }

            private void RunOn(int from, int to)
            {
                _next[from] = to;
                _found.Add(from);
            }

            /// <summary>The number of the side between two places side by side, whose crossing is kept with it.</summary>
            private int SideBetween(Vector2Int one, Vector2Int other)
            {
                int column = Mathf.Min(one.x, other.x);
                int row = Mathf.Min(one.y, other.y);
                int side = ((row + 1) * (_field._across + 3)) + column + 1 + (one.y == other.y ? 0 : _levelSides);
                _spots[side] = _field.Crossing(one, other);
                return side;
            }
        }
    }
}
