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
    /// side two triangles share is cut. A convex polygon is a fan from the mean of its corners. Any other is cut into ears,
    /// the best-shaped first, and each diagonal is then turned while the pair of triangles across it would be fatter turned
    /// (the polygon's constrained Delaunay triangulation), so a triangle on the outline reaches across the shape rather
    /// than along it. A triangle with a side on the outline is smoothed along that side as Painter2D smooths it
    /// (<see cref="ArcVertices"/>), and the side has Painter2D's fringe outside it; an ear with two sides on the outline is
    /// cut from its own centroid first. The shader fades a smoothed triangle's pixels by how near they lie to the line
    /// along its side, so a triangle whose inner point lies past an inner corner at an end of its side, where that line
    /// runs on into the shape, is smoothed only over the side.
    /// </summary>
    internal sealed class FillMesh
    {
        /// <summary>How far out from a side its smoothing fringe reaches, in units, as Painter2D's does.</summary>
        public const float FringeReach = 2f;

        /// <summary>
        /// The most vertices a mesh may have: MeshGenerationContext.Allocate throws for more than
        /// UIRenderDevice.maxVerticesPerPage, 0xFFFF on Unity 6000.3.
        /// </summary>
        internal const int MostVertices = ushort.MaxValue;

        /// <summary>Corners nearer each other than this are one: a nose cut by 0 repeats its corners.</summary>
        private const float SameCorner = 1e-4f;

        /// <summary>Twice the area at or below which a triangle or a polygon has none.</summary>
        private const float NoArea = 1e-6f;

        /// <summary>The sine of the turn at or below which a corner lies on the line between its neighbours.</summary>
        private const float NoTurn = 1e-5f;

        /// <summary>
        /// How far below none the cotangents of the two angles facing a diagonal must add up for it to be turned. They add up
        /// to less than none when the angles add up to more than a half turn; the margin keeps four corners on one circle, as
        /// along a letter's curve, from turning a diagonal back and forth.
        /// </summary>
        private const double TurnMargin = 1e-6;

        /// <summary>The triangle side across a side on the outline, and a vertex not made yet: none.</summary>
        private const int None = -1;

        /// <summary>The polygon's corners, clockwise on the screen.</summary>
        private readonly List<Vector2> _corners = new();

        /// <summary>
        /// Whether each corner is an inner one, as an L's inside corner: the outline turns anticlockwise there, and the shape
        /// goes on past the line along either side that ends there.
        /// </summary>
        private readonly List<bool> _innerCorner = new();

        /// <summary>The corner before each corner in what is left of the polygon to cut into ears.</summary>
        private readonly List<int> _previous = new();

        /// <summary>The corner after each corner in what is left of the polygon to cut into ears.</summary>
        private readonly List<int> _next = new();

        /// <summary>
        /// The side of a triangle cut off that lies along each corner's side in what is left of the polygon, from the corner to
        /// the one after it, or <see cref="None"/> while that side is on the outline.
        /// </summary>
        private readonly List<int> _cutAlong = new();

        /// <summary>Whether each corner's triangle with its neighbours is an ear: it turns clockwise and holds no other corner.</summary>
        private readonly List<bool> _isEar = new();

        /// <summary>The cut's triangles, three corners each, clockwise; a triangle's side n runs from its corner n to the next.</summary>
        private readonly List<int> _triangles = new();

        /// <summary>
        /// For each side of each triangle of the cut, numbered three times the triangle plus the side, the side across it in
        /// another triangle, or <see cref="None"/> on the outline.
        /// </summary>
        private readonly List<int> _across = new();

        /// <summary>The diagonals, as triangle sides, still to be checked for turning.</summary>
        private readonly List<int> _toCheck = new();

        /// <summary>Each corner's vertex at an end of a side on the outline, once made; <see cref="None"/> until then.</summary>
        private readonly List<int> _edgeVertex = new();

        /// <summary>Each corner's vertex as the inner point of a smoothed triangle, once made; <see cref="None"/> until then.</summary>
        private readonly List<int> _apexVertex = new();

        /// <summary>Each corner's plain vertex, which the shader does not smooth, once made; <see cref="None"/> until then.</summary>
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
        /// the mesh cannot be made: this Unity's vertices cannot be marked as arcs, the polygon crosses itself and has no ear
        /// to cut, or its mesh would need more vertices than Unity allocates for one (<see cref="MostVertices"/>); the caller
        /// then fills it with Painter2D.
        /// </summary>
        public bool Build(Vector2[] points, int count, Vector2 offset, Color colour)
        {
            _vertices.Clear();
            _indices.Clear();
            if (!ArcVertices.OnThisUnity.TryGet(out _arcs))
            {
                return false;
            }

            TakeTint(colour);
            if (!TakeCorners(points, count, offset))
            {
                return true;
            }

            ClearCornerVertices();
            FindInnerCorners();
            if (!_innerCorner.Contains(true))
            {
                AddFan();
            }
            else if (CutIntoEars())
            {
                TurnDiagonals();
                AddCut();
            }
            else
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
        /// Builds the fill of a ribbon, moved by the offset, in the colour. Its outline runs along one of its sides and back
        /// along the other with as many corners, so each corner lies across from the one as far from the outline's end as it
        /// is from its start: the triangles are known, where a polygon of hundreds of corners takes long to cut into ears.
        /// The sides are smoothed, the two ends are not. A place where the ribbon folds over itself is left to the triangles
        /// before and after it. False as for a polygon (<see cref="Build"/>).
        /// </summary>
        public bool BuildRibbon(Vector2[] outline, Vector2 offset, Color colour)
        {
            _vertices.Clear();
            _indices.Clear();
            if (!ArcVertices.OnThisUnity.TryGet(out _arcs))
            {
                return false;
            }

            TakeTint(colour);
            _corners.Clear();
            foreach (Vector2 corner in outline)
            {
                _corners.Add(corner + offset);
            }

            if (TwiceAreaOfCorners() < 0f)
            {
                _corners.Reverse();
            }

            ClearCornerVertices();
            FindInnerCorners();
            int last = _corners.Count - 1;
            for (int corner = 0; corner + 1 < last - corner - 1; corner++)
            {
                AddAlongTheSide(corner, corner + 1, last - corner - 1);
                AddAlongTheSide(last - corner - 1, last - corner, corner);
            }

            if (_vertices.Count > MostVertices)
            {
                _vertices.Clear();
                _indices.Clear();
                return false;
            }

            return true;
        }

        /// <summary>Adds a ribbon's triangle from a part of its side to a corner across, unless the ribbon folds there.</summary>
        private void AddAlongTheSide(int from, int to, int across)
        {
            if (TwiceArea(_corners[from], _corners[to], _corners[across]) > NoArea)
            {
                AddSmoothedTo(from, to, across);
            }
        }

        /// <summary>
        /// Takes the caller's colour as Painter2D's fills set it, a byte a channel (<see cref="PainterByte"/>), byte by byte:
        /// the Client constructs no colour, and its rules refuse Color32's constructor.
        /// </summary>
        private void TakeTint(Color colour)
        {
            _tint.r = PainterByte(colour.r);
            _tint.g = PainterByte(colour.g);
            _tint.b = PainterByte(colour.b);
            _tint.a = PainterByte(colour.a);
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

            float twiceArea = TwiceAreaOfCorners();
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

        /// <summary>Twice the area the corners enclose, positive when they run clockwise on the screen.</summary>
        private float TwiceAreaOfCorners()
        {
            float twiceArea = 0f;
            for (int index = 0; index < _corners.Count; index++)
            {
                twiceArea += Cross(_corners[index], _corners[(index + 1) % _corners.Count]);
            }

            return twiceArea;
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

        /// <summary>Notes which corners are inner ones: where the outline, as it runs clockwise, does not turn clockwise. With none the polygon is convex.</summary>
        private void FindInnerCorners()
        {
            int count = _corners.Count;
            _innerCorner.Clear();
            for (int corner = 0; corner < count; corner++)
            {
                _innerCorner.Add(!(TwiceArea(_corners[(corner + count - 1) % count], _corners[corner], _corners[(corner + 1) % count]) > 0f));
            }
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
        /// Cuts the polygon into ears, each time the best-shaped one, into the cut's triangles, joining each to the triangles
        /// across its sides as they are cut; the last three corners are the last triangle. False when no corner is left whose
        /// triangle is an ear: the polygon crosses itself.
        /// </summary>
        private bool CutIntoEars()
        {
            int count = _corners.Count;
            _previous.Clear();
            _next.Clear();
            _cutAlong.Clear();
            _isEar.Clear();
            _triangles.Clear();
            _across.Clear();
            for (int corner = 0; corner < count; corner++)
            {
                _previous.Add((corner + count - 1) % count);
                _next.Add((corner + 1) % count);
                _cutAlong.Add(None);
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
                int triangle = AddTriangleOfCut(before, ear, after);
                _next[before] = after;
                _previous[after] = before;
                _cutAlong[before] = SideOf(triangle, 2);
                _isEar[before] = IsEar(before);
                _isEar[after] = IsEar(after);
                start = before;
            }

            int second = _next[start];
            int third = _next[second];
            int last = AddTriangleOfCut(start, second, third);
            Join(SideOf(last, 2), _cutAlong[third]);
            return true;
        }

        /// <summary>
        /// Adds a triangle of three corners left in turn, clockwise, to the cut, joined across its first two sides to the
        /// triangles cut along them before; its third side is joined when the triangle across it is cut. Returns its number.
        /// </summary>
        private int AddTriangleOfCut(int a, int b, int c)
        {
            int triangle = _triangles.Count / 3;
            _triangles.Add(a);
            _triangles.Add(b);
            _triangles.Add(c);
            _across.Add(None);
            _across.Add(None);
            _across.Add(None);
            Join(SideOf(triangle, 0), _cutAlong[a]);
            Join(SideOf(triangle, 1), _cutAlong[b]);
            return triangle;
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
        /// for a triangle with three equal sides and near 0 for a sliver. Cutting the best-shaped ears first leaves fewer
        /// diagonals to turn.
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
        /// Turns diagonals until no pair of triangles across one would be fatter turned (<see cref="ShouldTurn"/>), checking
        /// every diagonal and then the four sides round each one turned. Each turn fattens its pair, so the turns come to an
        /// end; as a stop against a loop that rounding might make, no more turns are made than the corners squared, far more
        /// than any polygon takes.
        /// </summary>
        private void TurnDiagonals()
        {
            _toCheck.Clear();
            for (int side = 0; side < _across.Count; side++)
            {
                if (_across[side] > side)
                {
                    _toCheck.Add(side);
                }
            }

            int turnsLeft = _corners.Count * _corners.Count;
            while (_toCheck.Count > 0 && turnsLeft > 0)
            {
                int side = _toCheck[_toCheck.Count - 1];
                _toCheck.RemoveAt(_toCheck.Count - 1);
                if (_across[side] != None && ShouldTurn(side))
                {
                    Turn(side);
                    turnsLeft--;
                }
            }
        }

        /// <summary>
        /// Whether the diagonal along a triangle's side should be turned to the other two corners of the pair across it: the
        /// angles facing it in the two triangles add up to more than a half turn, by the margin, so those two corners lie the
        /// nearer each other and the turned pair is the fatter. Then their quadrilateral is convex and either pair tiles it.
        /// Never when those two corners are one, as where the polygon touches itself.
        /// </summary>
        private bool ShouldTurn(int side)
        {
            int across = _across[side];
            Vector2 from = _corners[CornerOf(side, 0)];
            Vector2 to = _corners[CornerOf(side, 1)];
            Vector2 facing = _corners[CornerOf(side, 2)];
            Vector2 facingAcross = _corners[CornerOf(across, 2)];
            return !IsSameCorner(facing, facingAcross)
                && Cotangent(facing, from, to) + Cotangent(facingAcross, to, from) < -TurnMargin;
        }

        /// <summary>
        /// Turns the diagonal along a triangle's side: the triangles (u, v, w) and (v, u, x) across it become (u, x, w) and
        /// (x, v, w), in the same places in the cut, each joined to what lay across the four sides round them, and those four
        /// sides are checked again.
        /// </summary>
        private void Turn(int side)
        {
            int across = _across[side];
            int first = side / 3;
            int second = across / 3;
            int u = CornerOf(side, 0);
            int v = CornerOf(side, 1);
            int w = CornerOf(side, 2);
            int x = CornerOf(across, 2);
            int beyondVw = _across[NextSide(side)];
            int beyondWu = _across[NextSide(NextSide(side))];
            int beyondUx = _across[NextSide(across)];
            int beyondXv = _across[NextSide(NextSide(across))];

            SetTriangle(first, u, x, w);
            SetTriangle(second, x, v, w);
            Join(SideOf(first, 0), beyondUx);
            Join(SideOf(first, 1), SideOf(second, 2));
            Join(SideOf(first, 2), beyondWu);
            Join(SideOf(second, 0), beyondXv);
            Join(SideOf(second, 1), beyondVw);

            _toCheck.Add(SideOf(first, 0));
            _toCheck.Add(SideOf(first, 2));
            _toCheck.Add(SideOf(second, 0));
            _toCheck.Add(SideOf(second, 1));
        }

        private void SetTriangle(int triangle, int a, int b, int c)
        {
            _triangles[3 * triangle] = a;
            _triangles[(3 * triangle) + 1] = b;
            _triangles[(3 * triangle) + 2] = c;
        }

        /// <summary>Joins a triangle's side to the side across it, both ways, or marks it as on the outline when that is <see cref="None"/>.</summary>
        private void Join(int side, int across)
        {
            _across[side] = across;
            if (across != None)
            {
                _across[across] = side;
            }
        }

        /// <summary>A triangle side's number: three times the triangle, plus the side.</summary>
        private static int SideOf(int triangle, int side) => (3 * triangle) + side;

        /// <summary>The next side round the same triangle.</summary>
        private static int NextSide(int side) => (3 * (side / 3)) + ((side + 1) % 3);

        /// <summary>The corner a number of steps round a triangle from the start of one of its sides: 0 the start, 1 the end, 2 the corner facing the side.</summary>
        private int CornerOf(int side, int steps) => _triangles[(3 * (side / 3)) + (((side % 3) + steps) % 3)];

        /// <summary>Adds each triangle of the cut as a piece, given which of its sides lie on the outline.</summary>
        private void AddCut()
        {
            for (int triangle = 0; triangle < _triangles.Count / 3; triangle++)
            {
                AddPiece(
                    _triangles[3 * triangle],
                    _triangles[(3 * triangle) + 1],
                    _triangles[(3 * triangle) + 2],
                    _across[SideOf(triangle, 0)] == None,
                    _across[SideOf(triangle, 1)] == None,
                    _across[SideOf(triangle, 2)] == None);
            }
        }

        /// <summary>
        /// Adds a triangle of three corners, clockwise, given which of its sides lie on the outline. With none it is plain;
        /// with one it is smoothed along that side, out from its opposite corner, as Painter2D's are (<see cref="AddSmoothedTo"/>);
        /// with two it is cut from its centroid into a triangle on each side, smoothed if that side lies on the outline and
        /// plain if not, so the side it shares with another triangle stays whole. No piece has three: a polygon of three
        /// corners is convex, a fan.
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
                    AddSmoothedTo(a, b, c);
                }
                else if (bcOnOutline)
                {
                    AddSmoothedTo(b, c, a);
                }
                else
                {
                    AddSmoothedTo(c, a, b);
                }

                return;
            }

            Vector2 centroid = (_corners[a] + _corners[b] + _corners[c]) / 3f;
            int apex = None;
            int plain = AddVertex(default, centroid);
            AddPart(a, b, abOnOutline, centroid, ref apex, plain);
            AddPart(b, c, bcOnOutline, centroid, ref apex, plain);
            AddPart(c, a, caOnOutline, centroid, ref apex, plain);
        }

        /// <summary>
        /// The triangle from one side of a piece cut from its centroid to that centroid: plain if the side lies inside the
        /// polygon; else smoothed along it, from the centroid's inner vertex, made the first time a part asks for it, or only
        /// over the side if the centroid lies past an inner corner at one of its ends (<see cref="AddSmoothedOverSide"/>).
        /// </summary>
        private void AddPart(int from, int to, bool onOutline, Vector2 centroid, ref int apex, int plain)
        {
            if (!onOutline)
            {
                AddTriangle(Plain(from), Plain(to), plain);
            }
            else if (LiesPastAnInnerCorner(from, to, centroid))
            {
                AddSmoothedOverSide(from, to, centroid, plain);
            }
            else
            {
                if (apex == None)
                {
                    apex = AddVertex(_arcs.Apex, centroid);
                }

                AddSmoothed(from, to, apex);
            }
        }

        /// <summary>
        /// The triangle from a side on the outline to a corner, smoothed along the side out from the corner, or only over the
        /// side if the corner lies past an inner corner at one of its ends (<see cref="AddSmoothedOverSide"/>).
        /// </summary>
        private void AddSmoothedTo(int from, int to, int corner)
        {
            if (LiesPastAnInnerCorner(from, to, _corners[corner]))
            {
                AddSmoothedOverSide(from, to, _corners[corner], Plain(corner));
            }
            else
            {
                AddSmoothed(from, to, Apex(corner));
            }
        }

        /// <summary>
        /// Whether an inner point lies past an end of a side on the outline that is an inner corner. The shader fades each
        /// pixel of a triangle smoothed along the side by how near it lies to the line along the side, and past an inner
        /// corner that line runs on into the shape, so a triangle from the side to that point would fade pixels well inside.
        /// </summary>
        private bool LiesPastAnInnerCorner(int from, int to, Vector2 inner)
        {
            float along = Along(from, to, inner);
            return (along > 1f && _innerCorner[to]) || (along < 0f && _innerCorner[from]);
        }

        /// <summary>
        /// The triangle from a side on the outline to an inner point past an inner corner at one end of the side, cut in three
        /// from a point straight over that end (<see cref="OverTheEnd"/>): the part from the side to that point is smoothed
        /// along the side, and the two beyond it, which reach on along the line past the end, are plain.
        /// </summary>
        private void AddSmoothedOverSide(int from, int to, Vector2 inner, int innerPlain)
        {
            Vector2 over = OverTheEnd(from, to, inner);
            int overPlain = AddVertex(default, over);
            AddSmoothed(from, to, AddVertex(_arcs.Apex, over));
            AddTriangle(Plain(to), innerPlain, overPlain);
            AddTriangle(innerPlain, Plain(from), overPlain);
        }

        /// <summary>
        /// The point straight over the end of a side that an inner point lies past, halfway up the triangle from the side to
        /// that point there: halfway from the end to where the line square to the side at the end crosses the triangle's far
        /// side, which lies strictly between its ends, so the point lies inside the triangle.
        /// </summary>
        private Vector2 OverTheEnd(int from, int to, Vector2 inner)
        {
            Vector2 start = _corners[from];
            Vector2 end = _corners[to];
            float along = Along(from, to, inner);
            if (along > 1f)
            {
                Vector2 crossing = start + ((inner - start) / along);
                return (end + crossing) / 2f;
            }

            Vector2 crossingAtStart = end + ((inner - end) / (1f - along));
            return (start + crossingAtStart) / 2f;
        }

        /// <summary>How far along a side a point lies, square to it: 0 at the side's start, 1 at its end.</summary>
        private float Along(int from, int to, Vector2 point)
        {
            Vector2 start = _corners[from];
            Vector2 side = _corners[to] - start;
            return Vector2.Dot(point - start, side) / side.sqrMagnitude;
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
                _edgeVertex.Add(None);
                _apexVertex.Add(None);
                _plainVertex.Add(None);
            }
        }

        private int Edge(int corner) => CornerVertex(_edgeVertex, corner, _arcs.Edge);

        private int Apex(int corner) => CornerVertex(_apexVertex, corner, _arcs.Apex);

        private int Plain(int corner) => CornerVertex(_plainVertex, corner, default);

        /// <summary>A corner's vertex of a kind, made the first time it is asked for, so the triangles that meet there share it.</summary>
        private int CornerVertex(List<int> made, int corner, Vertex kind)
        {
            if (made[corner] == None)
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

        /// <summary>
        /// The cotangent of the angle at a clockwise triangle's corner, between its sides to the corners a and b, which follow
        /// it in that order, worked out in double precision: below none when the angle is wider than a right angle.
        /// </summary>
        private static double Cotangent(Vector2 corner, Vector2 a, Vector2 b)
        {
            double ax = a.x - (double)corner.x;
            double ay = a.y - (double)corner.y;
            double bx = b.x - (double)corner.x;
            double by = b.y - (double)corner.y;
            return ((ax * bx) + (ay * by)) / ((ax * by) - (ay * bx));
        }
    }
}
