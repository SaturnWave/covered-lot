using CoveredLot.Client.Drawing;
using CoveredLot.Client.Paper;
using CoveredLot.Core.Pictures;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Tags
{
    /// <summary>
    /// The number tag of a covered piece as the object it is (docs/design-q198/pick/tag.html, "tied"): the lot's own, some four
    /// times as large, tied by a cord to an eyelet in the tarp and hanging a little over the tarp's front. Its measures are the
    /// small tag's units, which is 18 of them wide, from the eyelet or from its own hole.
    /// </summary>
    internal sealed class TiedTag
    {
        /// <summary>How many of the tag's units a cell of the lot has.</summary>
        private const float UnitsInACell = 18f / 0.92f;

        /// <summary>How far the tag swings about its hole, in degrees; less than nothing is against the clock.</summary>
        private const float Turned = -7f;

        /// <summary>How large the number is, where its middle stands on its baseline, and how thick the cord is.</summary>
        private const float NumberSize = 11.9f;
        private const float CordUnit = 0.19f;

        /// <summary>The tag's hole, from the eyelet.</summary>
        private static readonly Vector2 Hole = new(6.6f, 4.7f);
        private static readonly Vector2 NumberAt = new(7.6f, 4.1f);
        private static readonly Vector2 CordShadow = new(0.5f, 0.7f);

        /// <summary>The tag from its hole, cut at the hole's side.</summary>
        private static readonly Vector2[] Outline =
        {
            new(-3.7f, -4f), new(-0.2f, -7.5f), new(14.3f, -7.5f), new(14.3f, 7.5f), new(-0.2f, 7.5f), new(-3.7f, 4f),
        };

        private readonly Ink _ink;
        private readonly Vector2 _eyelet;
        private readonly float _unit;
        private readonly Rope _cord;

        /// <param name="eyelet">The middle of the eyelet in the tarp.</param>
        /// <param name="cell">The size of a cell of the lot, in units.</param>
        public TiedTag(Ink ink, Vector2 eyelet, float cell)
        {
            _ink = ink;
            _eyelet = eyelet;
            _unit = cell / UnitsInACell;
            _cord = new Rope(CordUnit * _unit);
        }

        /// <summary>The number, to be laid over the drawing: it turns with the tag.</summary>
        public VisualElement Number(string number)
        {
            Vector2 hole = FromTheEyelet(Hole);
            VisualElement turned = new() { pickingMode = PickingMode.Ignore };
            turned.style.position = Position.Absolute;
            turned.style.left = hole.x;
            turned.style.top = hole.y;
            turned.style.rotate = new Rotate(Angle.Degrees(Turned));
            turned.Add(DrawnWord.Over(NumberAt * _unit, StyleNames.NewTagNumber, number, NumberSize * _unit));

            return turned;
        }

        public void Draw(MeshGenerationContext context)
        {
            Painter2D painter = context.painter2D;
            Vector2 lower = new(0f, 0.3f);
            Disc(painter, lower, 2.5f, _ink.RopeLine);
            Disc(painter, Vector2.zero, 2.5f, _ink.RopeBack);
            Disc(painter, Vector2.zero, 1.5f, _ink.TarpSide);
            Disc(painter, lower, 1.4f, _ink.HoleDark);
            FillTag(context, new Vector2(0.9f, 1.9f), _ink.Shadow30);
            FillTag(context, new Vector2(0f, 0.8f), _ink.PaperSide);
            FillTag(context, Vector2.zero, _ink.White);
            Disc(painter, OnTheTag(Vector2.zero), 1.75f, _ink.PaperSide);
            Disc(painter, OnTheTag(lower), 1.45f, _ink.BackdropGlow);
            _cord.DrawShadow(painter, Cord(CordShadow), _ink.Shadow25);
            _cord.Draw(painter, Cord(Vector2.zero), _ink.RopeLine, _ink.Tarp, _ink.RopeBack);
        }

        private void FillTag(MeshGenerationContext context, Vector2 moved, Color colour)
        {
            var points = new Vector2[Outline.Length];
            for (int point = 0; point < points.Length; point++)
            {
                points[point] = FromTheEyelet(OnTheTag(Outline[point] + moved));
            }

            Shapes.FillPolygon(context, points, points.Length, Vector2.zero, colour);
        }

        private void Disc(Painter2D painter, Vector2 at, float radius, Color colour) =>
            Shapes.FillCircle(painter, FromTheEyelet(at), radius * _unit, colour);

        /// <summary>The cord from the eyelet to the tag's hole.</summary>
        private Strand Cord(Vector2 moved) => new(
            FromTheEyelet(new Vector2(0.2f, 0.2f) + moved),
            FromTheEyelet(new Vector2(1.2f, -2.6f) + moved),
            FromTheEyelet(Hole + new Vector2(-0.6f, -5.2f) + moved),
            FromTheEyelet(Hole + moved));

        /// <summary>Where a point of the tag, given from its hole, is from the eyelet, the tag turned.</summary>
        private static Vector2 OnTheTag(Vector2 point)
        {
            float cosine = Mathf.Cos(Turned * Mathf.Deg2Rad);
            float sine = Mathf.Sin(Turned * Mathf.Deg2Rad);

            return Hole + new Vector2((point.x * cosine) - (point.y * sine), (point.x * sine) + (point.y * cosine));
        }

        private Vector2 FromTheEyelet(Vector2 point) => _eyelet + (point * _unit);
    }
}
