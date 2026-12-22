using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Drawing
{
    /// <summary>
    /// The bevel's mesh (<see cref="Bevel"/>), built into lists it keeps from one build to the next. The band follows a
    /// closed, convex outline, mitred at each corner as the stroke's miter join was, in three rings from the outside in: a
    /// fringe a pixel wide that fades in, the line at full strength, and a fringe that fades out, so that its edges blend
    /// over a pixel as Painter2D's antialiasing does. The gradient bends at the outline's top, a third of the way down and
    /// at its bottom, so each ring's quads are cut along those three heights: the vertices' colours, which the GPU blends in
    /// a straight line across each triangle, then follow the gradient exactly.
    /// </summary>
    internal sealed class BevelMesh
    {
        /// <summary>Corners nearer each other than this are one: a nose cut by 0 repeats its corners.</summary>
        private const float SameCorner = 1e-4f;

        /// <summary>Twice the area at or below which a shape has none, its corners on one line.</summary>
        private const float NoArea = 1e-6f;

        /// <summary>The band's four outlines, from the outside in; the rings lie between neighbours.</summary>
        private readonly Boundary[] _boundaries = new Boundary[4];

        private readonly List<Vector2> _corners = new();
        private readonly List<Vector2> _mitres = new();
        private readonly List<BandCorner> _piece = new();
        private readonly List<BandCorner> _above = new();
        private readonly List<BandCorner> _below = new();
        private readonly List<Vertex> _vertices = new();
        private readonly List<ushort> _indices = new();
        private BevelInk _ink;
        private float _top;
        private float _height;

        /// <summary>The last build's vertices, each coloured with the gradient at its height.</summary>
        public IReadOnlyList<Vertex> Vertices => _vertices;

        /// <summary>The last build's triangles, three indices each, every one turning clockwise on the screen.</summary>
        public IReadOnlyList<ushort> Indices => _indices;

        /// <summary>
        /// Builds the bevel along the closed, convex outline of the first count points, moved by the offset. A pixel is the
        /// fringes' width, in units. An outline with no area builds nothing.
        /// </summary>
        public void Build(Vector2[] outline, int count, Vector2 offset, BevelInk ink, float pixel) =>
            Build(outline, count, offset, ink, pixel, Bevel.Width);

        /// <summary>Builds the bevel this many units wide.</summary>
        public void Build(Vector2[] outline, int count, Vector2 offset, BevelInk ink, float pixel, float width)
        {
            _vertices.Clear();
            _indices.Clear();
            if (!TakeCorners(outline, count, offset, out float turn))
            {
                return;
            }

            TakeMitres(turn);
            _ink = ink;
            _top = float.MaxValue;
            float bottom = float.MinValue;
            foreach (Vector2 corner in _corners)
            {
                _top = Mathf.Min(_top, corner.y);
                bottom = Mathf.Max(bottom, corner.y);
            }

            _height = bottom - _top;
            float half = width / 2f;
            float fringe = Mathf.Min(pixel, width) / 2f;
            _boundaries[0] = new Boundary(half + fringe, solid: false);
            _boundaries[1] = new Boundary(half - fringe, solid: true);
            _boundaries[2] = new Boundary(-half + fringe, solid: true);
            _boundaries[3] = new Boundary(-half - fringe, solid: false);
            for (int ring = 0; ring + 1 < _boundaries.Length; ring++)
            {
                for (int edge = 0; edge < _corners.Count; edge++)
                {
                    AddQuad(_boundaries[ring], _boundaries[ring + 1], edge);
                }
            }
        }

        /// <summary>
        /// Takes the outline's corners, moved by the offset, a corner that repeats the one before it left out, and finds
        /// which way they turn: 1 clockwise on the screen, -1 the other way. False when fewer than three are left or they
        /// enclose no area.
        /// </summary>
        private bool TakeCorners(Vector2[] outline, int count, Vector2 offset, out float turn)
        {
            _corners.Clear();
            for (int index = 0; index < count; index++)
            {
                Vector2 corner = outline[index] + offset;
                if (_corners.Count == 0 || !IsSameCorner(corner, _corners[_corners.Count - 1]))
                {
                    _corners.Add(corner);
                }
            }

            while (_corners.Count > 1 && IsSameCorner(_corners[0], _corners[_corners.Count - 1]))
            {
                _corners.RemoveAt(_corners.Count - 1);
            }

            float twiceArea = 0f;
            for (int index = 0; index < _corners.Count; index++)
            {
                twiceArea += Cross(_corners[index], _corners[(index + 1) % _corners.Count]);
            }

            turn = Mathf.Sign(twiceArea);
            return _corners.Count >= 3 && Mathf.Abs(twiceArea) > NoArea;
        }

        /// <summary>
        /// Each corner's mitre: the step that moves the corner out by one unit from both its edges, so the outline moved
        /// out by a distance keeps its edges parallel and meets them in a miter join.
        /// </summary>
        private void TakeMitres(float turn)
        {
            _mitres.Clear();
            int count = _corners.Count;
            for (int index = 0; index < count; index++)
            {
                Vector2 before = OutwardNormal(_corners[(index + count - 1) % count], _corners[index], turn);
                Vector2 after = OutwardNormal(_corners[index], _corners[(index + 1) % count], turn);
                _mitres.Add((before + after) / (1f + Vector2.Dot(before, after)));
            }
        }

        /// <summary>The quad of a ring along one edge, cut at the gradient's three bends, added piece by piece.</summary>
        private void AddQuad(Boundary outer, Boundary inner, int edge)
        {
            int next = (edge + 1) % _corners.Count;
            _piece.Clear();
            _piece.Add(outer.At(_corners[edge], _mitres[edge]));
            _piece.Add(outer.At(_corners[next], _mitres[next]));
            _piece.Add(inner.At(_corners[next], _mitres[next]));
            _piece.Add(inner.At(_corners[edge], _mitres[edge]));
            AddAboveAndKeepBelow(_top);
            AddAboveAndKeepBelow(_top + (Bevel.ClearAt * _height));
            AddAboveAndKeepBelow(_top + _height);
            AddPiece(_piece);
        }

        /// <summary>
        /// Cuts the piece along the height y: adds the part above it to the mesh and keeps the part below as the piece.
        /// The cuts come from the top down, so no later cut reaches a part already added.
        /// </summary>
        private void AddAboveAndKeepBelow(float y)
        {
            _above.Clear();
            _below.Clear();
            for (int index = 0; index < _piece.Count; index++)
            {
                BandCorner from = _piece[index];
                BandCorner to = _piece[(index + 1) % _piece.Count];
                if (from.Position.y <= y)
                {
                    _above.Add(from);
                }

                if (from.Position.y >= y)
                {
                    _below.Add(from);
                }

                if ((from.Position.y < y && to.Position.y > y) || (from.Position.y > y && to.Position.y < y))
                {
                    BandCorner cut = BandCorner.Between(from, to, (y - from.Position.y) / (to.Position.y - from.Position.y));
                    _above.Add(cut);
                    _below.Add(cut);
                }
            }

            AddPiece(_above);
            _piece.Clear();
            _piece.AddRange(_below);
        }

        /// <summary>Adds a convex piece as a fan of triangles from its first corner, each turning clockwise on the screen.</summary>
        private void AddPiece(List<BandCorner> piece)
        {
            if (piece.Count < 3 || Mathf.Abs(TwiceArea(piece)) <= NoArea)
            {
                return;
            }

            int first = _vertices.Count;
            foreach (BandCorner corner in piece)
            {
                Color colour = _ink.At((corner.Position.y - _top) / _height);
                colour.a *= corner.Strength;
                _vertices.Add(new Vertex { position = new Vector3(corner.Position.x, corner.Position.y, Vertex.nearZ), tint = colour });
            }

            for (int index = 1; index + 1 < piece.Count; index++)
            {
                bool clockwise = Cross(piece[index].Position - piece[0].Position, piece[index + 1].Position - piece[0].Position) > 0f;
                _indices.Add((ushort)first);
                _indices.Add((ushort)(first + (clockwise ? index : index + 1)));
                _indices.Add((ushort)(first + (clockwise ? index + 1 : index)));
            }
        }

        private static bool IsSameCorner(Vector2 one, Vector2 other) => (one - other).sqrMagnitude <= SameCorner * SameCorner;

        /// <summary>The unit normal of the edge that points out of the outline, given which way the outline turns.</summary>
        private static Vector2 OutwardNormal(Vector2 from, Vector2 to, float turn)
        {
            Vector2 along = (to - from).normalized;
            return new Vector2(along.y, -along.x) * turn;
        }

        /// <summary>The z of the cross product: positive when b lies clockwise of a on the screen, whose y runs down.</summary>
        private static float Cross(Vector2 a, Vector2 b) => (a.x * b.y) - (a.y * b.x);

        private static float TwiceArea(List<BandCorner> piece)
        {
            float twiceArea = 0f;
            for (int index = 0; index < piece.Count; index++)
            {
                twiceArea += Cross(piece[index].Position, piece[(index + 1) % piece.Count].Position);
            }

            return twiceArea;
        }

        /// <summary>One of the band's outlines: the outline moved out by a distance (in by a negative one), solid or clear.</summary>
        private readonly struct Boundary
        {
            private readonly float _distance;
            private readonly float _strength;

            public Boundary(float distance, bool solid)
            {
                _distance = distance;
                _strength = solid ? 1f : 0f;
            }

            /// <summary>The corner of this outline at an outline corner with its mitre.</summary>
            public BandCorner At(Vector2 corner, Vector2 mitre) => new(corner + (mitre * _distance), _strength);
        }

        /// <summary>A corner of a piece of the band: where it lies, and how strongly the line shows there, 0 to 1.</summary>
        private readonly struct BandCorner
        {
            public BandCorner(Vector2 position, float strength)
            {
                Position = position;
                Strength = strength;
            }

            public Vector2 Position { get; }

            public float Strength { get; }

            /// <summary>The corner a fraction t of the way from one corner to the other, its strength blended so too.</summary>
            public static BandCorner Between(BandCorner from, BandCorner to, float t) =>
                new(Vector2.Lerp(from.Position, to.Position, t), Mathf.Lerp(from.Strength, to.Strength, t));
        }
    }
}
