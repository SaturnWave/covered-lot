using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Drawing
{
    /// <summary>
    /// A closed polygon's fill as a mesh with no gaps between its triangles, its edges smoothed as Painter2D smooths them
    /// (Q178), built into lists it keeps from one build to the next. Painter2D's fill cuts each of its triangles that has
    /// two sides on the outline at the middle of its third side, which the triangle across that side keeps whole; the GPU
    /// can then miss a pixel whose centre falls between the two, and the shape shows a speck of what lies under it. Here no
    /// side two triangles share is cut: a convex polygon is a fan from the mean of its corners, and any other is cut into
    /// ears, the best-shaped first, an ear with two sides on the outline cut from its own centroid. A triangle with a side
    /// on the outline is smoothed along that side as Painter2D smooths it (<see cref="ArcVertices"/>), and the side has
    /// Painter2D's fringe outside it.
    /// </summary>
    internal sealed class FillMesh
    {
        /// <summary>How far out from a side its smoothing fringe reaches, in units, as Painter2D's does.</summary>
        public const float FringeReach = 2f;

        /// <summary>The most vertices a mesh may have: its indices are 16 bits.</summary>
        private const int MostVertices = ushort.MaxValue + 1;

        /// <summary>Corners nearer each other than this are one: a nose cut by 0 repeats its corners.</summary>
        private const float SameCorner = 1e-4f;

        /// <summary>Twice the area at or below which a triangle or a polygon has none.</summary>
        private const float NoArea = 1e-6f;

        /// <summary>The sine of the turn at or below which a corner lies on the line between its neighbours.</summary>
        private const float NoTurn = 1e-5f;

        /// <summary>The polygon's corners, clockwise on the screen.</summary>
        private readonly List<Vector2> _corners = new();

        /// <summary>The corner before each corner in what is left of the polygon to cut into ears.</summary>
        private readonly List<int> _previous = new();

        /// <summary>The corner after each corner in what is left of the polygon to cut into ears.</summary>
        private readonly List<int> _next = new();

        /// <summary>Whether the side from each corner to the one after it lies on the outline, not across the polygon.</summary>
        private readonly List<bool> _outlineSide = new();

        /// <summary>Whether each corner's triangle with its neighbours is an ear: it turns clockwise and holds no other corner.</summary>
        private readonly List<bool> _isEar = new();

        /// <summary>Each corner's vertex at an end of a side on the outline, once made; -1 until then.</summary>
        private readonly List<int> _edgeVertex = new();

        /// <summary>Each corner's vertex as the inner point of a smoothed triangle, once made; -1 until then.</summary>
        private readonly List<int> _apexVertex = new();

        /// <summary>Each corner's plain vertex, which the shader does not smooth, once made; -1 until then.</summary>
        private readonly List<int> _plainVertex = new();

        private readonly List<Vertex> _vertices = new();
        private readonly List<ushort> _indices = new();
        private ArcVertices _arcs;
        private Color32 _tint;

        /// <summary>The last build's vertices.</summary>
        public IReadOnlyList<Vertex> Vertices => _vertices;

        /// <summary>The last build's triangles, three indices each, every one turning clockwise on the screen.</summary>
        public IReadOnlyList<ushort> Indices => _indices;

        /// <summary>
        /// Builds the fill of the closed polygon of the first count points, moved by the offset, in the colour. The polygon
        /// may run either way round and repeat a corner; one with no area builds nothing. False, with nothing built, when
        /// the mesh cannot be made: this Unity's vertices cannot be marked as arcs, or the polygon crosses itself and has no
        /// ear to cut; the caller then fills it with Painter2D.
        /// </summary>
        public bool Build(Vector2[] points, int count, Vector2 offset, Color colour)
        {
            _vertices.Clear();
            _indices.Clear();
            if (!ArcVertices.OnThisUnity.TryGet(out _arcs))
            {
                return false;
            }

            _tint = new Color32(PainterByte(colour.r), PainterByte(colour.g), PainterByte(colour.b), PainterByte(colour.a));
            if (!TakeCorners(points, count, offset))
            {
                return true;
            }

            ClearCornerVertices();
            if (IsConvex())
            {
                AddFan();
            }
            else if (!AddEars())
            {
                _vertices.Clear();
                _indices.Clear();
                return false;
            }

            if (_vertices.Count > MostVertices)
            {
                _vertices.Clear();
                _indices.Clear();
                return false;
            }

            return true;
        }

        /// <summary>
        /// Takes the polygon's corners, moved by the offset, clockwise on the screen, leaving out each corner that repeats
        /// the next one or lies on the line between its neighbours. False when fewer than three are left or they enclose no
        /// area.
        /// </summary>
        private bool TakeCorners(Vector2[] points, int count, Vector2 offset)
        {
            _corners.Clear();
            for (int index = 0; index < count; index++)
            {
                _corners.Add(points[index] + offset);
            }

            bool leftOut = true;
            while (leftOut && _corners.Count >= 3)
            {
                leftOut = false;
                for (int index = 0; index < _corners.Count && _corners.Count >= 3;)
                {
                    if (AddsNothing(index))
                    {
                        _corners.RemoveAt(index);
                        leftOut = true;
                    }
                    else
                    {
                        index++;
                    }
                }
            }

            float twiceArea = 0f;
            for (int index = 0; index < _corners.Count; index++)
            {
                twiceArea += Cross(_corners[index], _corners[(index + 1) % _corners.Count]);
            }

            if (_corners.Count < 3 || !(Mathf.Abs(twiceArea) > NoArea))
            {
                return false;
            }

            if (twiceArea < 0f)
            {
                _corners.Reverse();
            }

            return true;
        }

        /// <summary>Whether a corner adds nothing to the outline: it repeats the next corner, or lies on the line through its neighbours.</summary>
        private bool AddsNothing(int index)
        {
            int count = _corners.Count;
            Vector2 corner = _corners[index];
            Vector2 after = _corners[(index + 1) % count];
            if (IsSameCorner(corner, after))
            {
                return true;
            }

            Vector2 into = corner - _corners[(index + count - 1) % count];
            Vector2 onward = after - corner;
            return Mathf.Abs(Cross(into, onward)) <= NoTurn * into.magnitude * onward.magnitude;
        }

        /// <summary>Whether the outline turns clockwise at every corner, as it runs: then the polygon is convex.</summary>
        private bool IsConvex()
        {
            int count = _corners.Count;
            for (int index = 0; index < count; index++)
            {
                if (!(TwiceArea(_corners[(index + count - 1) % count], _corners[index], _corners[(index + 1) % count]) > 0f))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>The convex polygon as a fan from the mean of its corners, each triangle smoothed along its side.</summary>
        private void AddFan()
        {
            Vector2 sum = Vector2.zero;
            foreach (Vector2 corner in _corners)
            {
                sum += corner;
            }

            int apex = AddVertex(_arcs.Apex, sum / _corners.Count);
            for (int corner = 0; corner < _corners.Count; corner++)
            {
                AddSmoothed(corner, (corner + 1) % _corners.Count, apex);
            }
        }

        /// <summary>
        /// Cuts the polygon into ears, each time the best-shaped one, and adds each (<see cref="AddPiece"/>), the last three
        /// corners the last piece. False when no corner is left whose triangle is an ear: the polygon crosses itself.
        /// </summary>
        private bool AddEars()
        {
            int count = _corners.Count;
            _previous.Clear();
            _next.Clear();
            _outlineSide.Clear();
            _isEar.Clear();
            for (int corner = 0; corner < count; corner++)
            {
                _previous.Add((corner + count - 1) % count);
                _next.Add((corner + 1) % count);
                _outlineSide.Add(true);
                _isEar.Add(false);
            }

            int start = 0;
            FindEars(start, count);
            for (int left = count; left > 3; left--)
            {
                if (!TryBestEar(start, left, out int ear))
                {
                    // A corner another ear's triangle held, since cut off, may have left a corner an ear that was not.
                    FindEars(start, left);
                    if (!TryBestEar(start, left, out ear))
                    {
                        return false;
                    }
                }

                int before = _previous[ear];
                int after = _next[ear];
                AddPiece(before, ear, after, _outlineSide[before], _outlineSide[ear], false);
                _next[before] = after;
                _previous[after] = before;
                _outlineSide[before] = false;
                _isEar[before] = IsEar(before);
                _isEar[after] = IsEar(after);
                start = before;
            }

            int second = _next[start];
            int third = _next[second];
            AddPiece(start, second, third, _outlineSide[start], _outlineSide[second], _outlineSide[third]);
            return true;
        }

        /// <summary>Works out afresh which of the corners left are ears, going round from a corner.</summary>
        private void FindEars(int start, int left)
        {
            int corner = start;
            for (int step = 0; step < left; step++)
            {
                _isEar[corner] = IsEar(corner);
                corner = _next[corner];
            }
        }

        /// <summary>The best-shaped of the ears left, going round from a corner; false when none of the corners is an ear.</summary>
        private bool TryBestEar(int start, int left, out int ear)
        {
            ear = start;
            bool found = false;
            float best = float.NegativeInfinity;
            int corner = start;
            for (int step = 0; step < left; step++)
            {
                if (_isEar[corner])
                {
                    float shape = Shape(corner);
                    if (!found || shape > best)
                    {
                        ear = corner;
                        best = shape;
                        found = true;
                    }
                }

                corner = _next[corner];
            }

            return found;
        }

        /// <summary>
        /// How well shaped a corner's triangle with its neighbours is: its area over the sum of its sides' squares, highest
        /// for a triangle with three equal sides and near 0 for a sliver, whose smoothing would fade pixels well inside the
        /// shape.
        /// </summary>
        private float Shape(int corner)
        {
            Vector2 a = _corners[_previous[corner]];
            Vector2 b = _corners[corner];
            Vector2 c = _corners[_next[corner]];
            return TwiceArea(a, b, c) / ((b - a).sqrMagnitude + (c - b).sqrMagnitude + (a - c).sqrMagnitude);
        }

        /// <summary>
        /// Whether a corner's triangle with its neighbours is an ear: it turns clockwise, and no other corner left lies inside
        /// it or on its sides, but where it repeats one of the triangle's own.
        /// </summary>
        private bool IsEar(int corner)
        {
            int before = _previous[corner];
            int after = _next[corner];
            Vector2 a = _corners[before];
            Vector2 b = _corners[corner];
            Vector2 c = _corners[after];
            if (!(TwiceArea(a, b, c) > NoArea))
            {
                return false;
            }

            for (int other = _next[after]; other != before; other = _next[other])
            {
                Vector2 point = _corners[other];
                bool repeats = IsSameCorner(point, a) || IsSameCorner(point, b) || IsSameCorner(point, c);
                if (!repeats && Holds(a, b, c, point))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Adds a triangle of three corners, clockwise, given which of its sides lie on the outline. With none it is plain;
        /// with one it is smoothed along that side, out from its opposite corner, as Painter2D's are; with two it is cut from
        /// its centroid into a triangle on each side, smoothed if that side lies on the outline and plain if not, so the side
        /// it shares with another triangle stays whole. No piece has three: a polygon of three corners is convex, a fan.
        /// </summary>
        private void AddPiece(int a, int b, int c, bool abOnOutline, bool bcOnOutline, bool caOnOutline)
        {
            int onOutline = (abOnOutline ? 1 : 0) + (bcOnOutline ? 1 : 0) + (caOnOutline ? 1 : 0);
            if (onOutline == 0)
            {
                AddTriangle(Plain(a), Plain(b), Plain(c));
                return;
            }

            if (onOutline == 1)
            {
                if (abOnOutline)
                {
                    AddSmoothed(a, b, Apex(c));
                }
                else if (bcOnOutline)
                {
                    AddSmoothed(b, c, Apex(a));
                }
                else
                {
                    AddSmoothed(c, a, Apex(b));
                }

                return;
            }

            Vector2 centroid = (_corners[a] + _corners[b] + _corners[c]) / 3f;
            int apex = AddVertex(_arcs.Apex, centroid);
            int plain = AddVertex(default, centroid);
            AddPart(a, b, abOnOutline, apex, plain);
            AddPart(b, c, bcOnOutline, apex, plain);
            AddPart(c, a, caOnOutline, apex, plain);
        }

        /// <summary>The triangle from one side of a piece cut from its centroid to that centroid, smoothed if the side lies on the outline.</summary>
        private void AddPart(int from, int to, bool onOutline, int apex, int plain)
        {
            if (onOutline)
            {
                AddSmoothed(from, to, apex);
            }
            else
            {
                AddTriangle(Plain(from), Plain(to), plain);
            }
        }

        /// <summary>
        /// The triangle from a side on the outline, between two corners, to an inner point, smoothed along that side, and the
        /// side's fringe: the side moved out by <see cref="FringeReach"/>, in two triangles, as Painter2D lays them.
        /// </summary>
        private void AddSmoothed(int from, int to, int apex)
        {
            int start = Edge(from);
            int end = Edge(to);
            AddTriangle(start, end, apex);
            Vector2 along = (_corners[to] - _corners[from]).normalized;
            Vector2 outward = new Vector2(along.y, -along.x) * FringeReach;
            int outerStart = AddVertex(_arcs.Fringe, _corners[from] + outward);
            int outerEnd = AddVertex(_arcs.Fringe, _corners[to] + outward);
            AddTriangle(start, outerStart, end);
            AddTriangle(end, outerStart, outerEnd);
        }

        private void ClearCornerVertices()
        {
            _edgeVertex.Clear();
            _apexVertex.Clear();
            _plainVertex.Clear();
            for (int corner = 0; corner < _corners.Count; corner++)
            {
                _edgeVertex.Add(-1);
                _apexVertex.Add(-1);
                _plainVertex.Add(-1);
            }
        }

        private int Edge(int corner) => CornerVertex(_edgeVertex, corner, _arcs.Edge);

        private int Apex(int corner) => CornerVertex(_apexVertex, corner, _arcs.Apex);

        private int Plain(int corner) => CornerVertex(_plainVertex, corner, default);

        /// <summary>A corner's vertex of a kind, made the first time it is asked for, so the triangles that meet there share it.</summary>
        private int CornerVertex(List<int> made, int corner, Vertex kind)
        {
            if (made[corner] < 0)
            {
                made[corner] = AddVertex(kind, _corners[corner]);
            }

            return made[corner];
        }

        private int AddVertex(Vertex kind, Vector2 at)
        {
            Vertex vertex = kind;
            vertex.position = new Vector3(at.x, at.y, Vertex.nearZ);
            vertex.tint = _tint;
            _vertices.Add(vertex);
            return _vertices.Count - 1;
        }

        private void AddTriangle(int a, int b, int c)
        {
            _indices.Add((ushort)a);
            _indices.Add((ushort)b);
            _indices.Add((ushort)c);
        }

        /// <summary>
        /// A colour's channel as a byte, as Painter2D's fills round it: to the nearest, a half up, in single precision. The
        /// channel times 255 is rounded to a float before the half is added, and the sum is rounded to a float before it is
        /// cut to a byte: 0.7 gives 178.49999 exactly, and 179 as Painter2D sets it. Mono may keep a float sum in double
        /// precision, where it gives 178, so each step is a double rounded to a float, a conversion it always makes. Unity's
        /// own conversion to Color32 rounds a half to the even byte, which would set some colours a step apart as well.
        /// </summary>
        private static byte PainterByte(float channel)
        {
            float scaled = (float)(Mathf.Clamp01(channel) * 255.0);
            return (byte)(float)(scaled + 0.5);
        }

        private static bool IsSameCorner(Vector2 one, Vector2 other) => (one - other).sqrMagnitude <= SameCorner * SameCorner;

        /// <summary>Whether a point lies inside a clockwise triangle or on its sides.</summary>
        private static bool Holds(Vector2 a, Vector2 b, Vector2 c, Vector2 point) =>
            Cross(b - a, point - a) >= 0f && Cross(c - b, point - b) >= 0f && Cross(a - c, point - c) >= 0f;

        /// <summary>Twice the triangle's area, positive when its corners run clockwise on the screen, whose y runs down.</summary>
        private static float TwiceArea(Vector2 a, Vector2 b, Vector2 c) => Cross(b - a, c - a);

        /// <summary>The z of the cross product: positive when b lies clockwise of a on the screen, whose y runs down.</summary>
        private static float Cross(Vector2 a, Vector2 b) => (a.x * b.y) - (a.y * b.x);
    }
}
