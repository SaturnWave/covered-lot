using System;
using System.Collections.Generic;
using CoveredLot.Client.Drawing;
using CoveredLot.Core.Drawing;
using CoveredLot.Core.Pictures;
using PuzzleCore;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Chrome
{
    /// <summary>How an icon is drawn: stroked with round ends, stroked with square ends (the tick), or filled (play, star).</summary>
    public enum IconStroke
    {
        Round,
        Square,
        Filled,
    }

    /// <summary>
    /// One of the design's icons (Core's <see cref="Icons"/>), drawn on its 24-unit square scaled to the element's size, in
    /// the colour of its --cl-icon property, which CoveredLot.uss sets for the icon's place and state.
    /// </summary>
    public sealed class IconFigure : VisualElement
    {
        private static readonly CustomStyleProperty<Color> IconProperty = new("--cl-icon");

        private readonly ReadOnlyArray<PathCommand> _path;
        private readonly float _strokeWidth;
        private readonly IconStroke _stroke;
        private Color _colour;

        /// <param name="icon">The icon.</param>
        /// <param name="size">The icon's side, in units.</param>
        /// <param name="strokeWidth">The stroke's width on the icon's 24-unit square, as the design's SVG gives it.</param>
        /// <param name="stroke">How the icon is drawn.</param>
        public IconFigure(Icon icon, float size, float strokeWidth, IconStroke stroke)
        {
            _path = Icons.PathOf(icon);
            _strokeWidth = strokeWidth;
            _stroke = stroke;
            AddToClassList(StyleNames.Icon);
            pickingMode = PickingMode.Ignore;
            style.width = size;
            style.height = size;
            style.flexShrink = 0;
            generateVisualContent += Draw;
            RegisterCallback<CustomStyleResolvedEvent>(resolved =>
            {
                resolved.customStyle.TryGetValue(IconProperty, out _colour);
                MarkDirtyRepaint();
            });
        }

        private void Draw(MeshGenerationContext context)
        {
            float scale = resolvedStyle.width / Icons.Side;
            if (scale <= 0f || _colour.a <= 0f)
            {
                return;
            }

            Painter2D painter = context.painter2D;
            painter.BeginPath();
            if (_stroke == IconStroke.Square)
            {
                // SVG's square caps run each open end on half the stroke's width; Painter2D cuts ends flush, so the
                // ends themselves are moved out that far (the tick's ends, lines only).
                Shapes.AddLinesWithSquareEnds(painter, _path, Vector2.zero, scale, _strokeWidth * scale / 2f);
            }
            else
            {
                Shapes.AddPath(painter, _path, Vector2.zero, scale);
            }

            if (_stroke == IconStroke.Filled)
            {
                painter.fillColor = _colour;
                painter.Fill();
                return;
            }

            painter.strokeColor = _colour;
            painter.lineWidth = _strokeWidth * scale;
            painter.lineCap = _stroke == IconStroke.Square ? LineCap.Butt : LineCap.Round;
            painter.lineJoin = _stroke == IconStroke.Square ? LineJoin.Miter : LineJoin.Round;
            painter.Stroke();
        }
    }

    /// <summary>
    /// A colour's swatch as the design's chrome shows it (the ledger, the tags, the toasts and the mark sheet): a square of
    /// the colour with its mark in the mark colour, on the prototype's 22-unit view box (a 20-unit square, the mark at 5.6),
    /// scaled to the element's size, with an ink outline where the design gives one. Its colours come from the shared ink.
    /// </summary>
    public sealed class SwatchToken : VisualElement
    {
        private readonly Ink _ink;
        private readonly float _outline;
        private Swatch _swatch;

        /// <param name="ink">The shared ink.</param>
        /// <param name="size">The token's side, in units.</param>
        /// <param name="outline">The ink outline's width on the 22-unit view box; 0 for none.</param>
        public SwatchToken(Ink ink, float size, float outline)
        {
            _ink = ink;
            _outline = outline;
            AddToClassList(StyleNames.Token);
            pickingMode = PickingMode.Ignore;
            style.width = size;
            style.height = size;
            style.flexShrink = 0;
            generateVisualContent += Draw;
        }

        /// <summary>Shows this colour.</summary>
        public void Show(Swatch swatch)
        {
            _swatch = swatch;
            MarkDirtyRepaint();
        }

        private void Draw(MeshGenerationContext context)
        {
            float scale = resolvedStyle.width / 22f;
            if (!_ink.IsResolved || scale <= 0f)
            {
                return;
            }

            Painter2D painter = context.painter2D;
            var centre = new Vector2(11f * scale, 11f * scale);
            MarkShape mark = Palette.MarkOf(_swatch);
            Shapes.FillRect(painter, scale, scale, 20f * scale, 20f * scale, _ink.TopOf(_swatch));
            if (_outline > 0f)
            {
                Shapes.StrokeRect(painter, scale, scale, 20f * scale, 20f * scale, _ink.Mark, _outline * scale);
            }

            Shapes.FillMark(painter, mark, 5.6f * scale, centre, _ink.Mark);
        }
    }

    /// <summary>
    /// The design's star, filled or outlined: its fill and stroke come from the --cl-star-fill and --cl-star-stroke
    /// properties, which CoveredLot.uss sets for a won star and an empty one at each place. The outline is filled as one
    /// ring (<see cref="Shapes.FillStroke"/>), so that a translucent outline shows no brighter points where a stroke's joins
    /// would overlap; its corners turn as the design's SVG turns them: mitred in the level cells (SVG's default), round in
    /// the HUD and on the win card.
    /// </summary>
    public sealed class StarFigure : VisualElement
    {
        private static readonly CustomStyleProperty<Color> FillProperty = new("--cl-star-fill");
        private static readonly CustomStyleProperty<Color> StrokeProperty = new("--cl-star-stroke");

        /// <summary>The star's corners on its 24-unit square, from Core's path.</summary>
        private static readonly Vector2[] Corners = CornersOf(Icons.PathOf(Icon.Star));

        private readonly Vector2[] _corners = new Vector2[Corners.Length];
        private readonly float _strokeWidth;
        private readonly LineJoin _join;
        private Color _fill;
        private Color _stroke;

        /// <param name="size">The star's side, in units.</param>
        /// <param name="strokeWidth">The outline's width on the 24-unit square, as the design's SVG gives it.</param>
        /// <param name="join">How the outline turns at the corners, as the design's SVG at that place turns it.</param>
        public StarFigure(float size, float strokeWidth, LineJoin join)
            : this(strokeWidth, join)
        {
            style.width = size;
            style.height = size;
        }

        /// <summary>A star the sheet sizes, as the level plate's are sized for each layout (Q174).</summary>
        /// <param name="strokeWidth">The outline's width on the 24-unit square, as the design's SVG gives it.</param>
        /// <param name="join">How the outline turns at the corners, as the design's SVG at that place turns it.</param>
        public StarFigure(float strokeWidth, LineJoin join)
        {
            _strokeWidth = strokeWidth;
            _join = join;
            AddToClassList(StyleNames.Star);
            pickingMode = PickingMode.Ignore;
            style.flexShrink = 0;
            generateVisualContent += Draw;
            RegisterCallback<CustomStyleResolvedEvent>(resolved =>
            {
                _fill = resolved.customStyle.TryGetValue(FillProperty, out Color fill) ? fill : Color.clear;
                _stroke = resolved.customStyle.TryGetValue(StrokeProperty, out Color stroke) ? stroke : Color.clear;
                MarkDirtyRepaint();
            });
        }

        /// <summary>Shows the star won or empty.</summary>
        public void Show(bool won) => EnableInClassList(StyleNames.Won, won);

        private void Draw(MeshGenerationContext context)
        {
            float scale = resolvedStyle.width / Icons.Side;
            if (scale <= 0f)
            {
                return;
            }

            for (int index = 0; index < Corners.Length; index++)
            {
                _corners[index] = Corners[index] * scale;
            }

            Painter2D painter = context.painter2D;
            if (_fill.a > 0f)
            {
                Shapes.FillPolygon(context, _corners, _corners.Length, Vector2.zero, _fill);
            }

            if (_stroke.a > 0f)
            {
                Shapes.FillStroke(painter, _corners, _corners.Length, _strokeWidth * scale, _join, _stroke);
            }
        }

        /// <summary>The corners of a path of straight lines: its move's point and each line's.</summary>
        private static Vector2[] CornersOf(ReadOnlyArray<PathCommand> path)
        {
            var corners = new List<Vector2>();
            foreach (PathCommand command in path)
            {
                switch (command)
                {
                    case PathCommand.MoveTo move:
                        corners.Add(new Vector2(move.X.Thousandths / 1000f, move.Y.Thousandths / 1000f));
                        break;
                    case PathCommand.LineTo line:
                        corners.Add(new Vector2(line.X.Thousandths / 1000f, line.Y.Thousandths / 1000f));
                        break;
                    case PathCommand.Close:
                        break;
                    default:
                        throw new ArgumentOutOfRangeException(nameof(path), "The star's outline is straight lines only.");
                }
            }

            return corners.ToArray();
        }
    }

    /// <summary>
    /// The mark the design writes between two words (a middle dot between "MOST BAYS USED 0" and "PAR 3", or a dash between
    /// "C3" and "C4"), drawn so
    /// that every string the game shows stays printable ASCII: a dot or a short bar in the element's --cl-icon colour, sized
    /// as the font's own glyph at the label's size.
    /// </summary>
    public sealed class SeparatorFigure : VisualElement
    {
        private static readonly CustomStyleProperty<Color> ColourProperty = new("--cl-icon");

        private readonly bool _dash;
        private Color _colour;

        /// <param name="dash">A dash; otherwise a middle dot.</param>
        /// <param name="width">The glyph's advance, in units.</param>
        /// <param name="height">The line's height, in units.</param>
        public SeparatorFigure(bool dash, float width, float height)
        {
            _dash = dash;
            AddToClassList(StyleNames.Separator);
            pickingMode = PickingMode.Ignore;
            style.width = width;
            style.height = height;
            style.flexShrink = 0;
            generateVisualContent += Draw;
            RegisterCallback<CustomStyleResolvedEvent>(resolved =>
            {
                resolved.customStyle.TryGetValue(ColourProperty, out _colour);
                MarkDirtyRepaint();
            });
        }

        private void Draw(MeshGenerationContext context)
        {
            float width = resolvedStyle.width;
            float height = resolvedStyle.height;
            if (_colour.a <= 0f || width <= 0f)
            {
                return;
            }

            if (_dash)
            {
                Shapes.FillRect(context.painter2D, width * 0.15f, height * 0.5f, width * 0.7f, Mathf.Max(1f, height * 0.12f), _colour);
            }
            else
            {
                Shapes.FillCircle(context.painter2D, new Vector2(width / 2f, height * 0.5f), Mathf.Max(0.9f, height * 0.1f), _colour);
            }
        }
    }

    /// <summary>
    /// A ticket's dashed line, from edge to edge, dashed as the browser dashes a 2-unit border: 6-unit dashes, a dash at
    /// each end, and gaps as near 4 units as a whole number of dashes allows (Shapes.StrokeBorderDashes); the code ticket's
    /// and the home's CAMPAIGN ticket's (Q180).
    /// </summary>
    public sealed class DashedRule : VisualElement
    {
        private const float Thickness = 2f;

        private readonly Ink _ink;

        public DashedRule(Ink ink)
        {
            _ink = ink;
            AddToClassList(StyleNames.TicketRule);
            pickingMode = PickingMode.Ignore;
            generateVisualContent += context =>
            {
                if (!_ink.IsResolved)
                {
                    return;
                }

                context.painter2D.strokeColor = _ink.TicketDash;
                context.painter2D.lineWidth = Thickness;
                Shapes.StrokeBorderDashes(context.painter2D, new Vector2(0f, Thickness / 2f), new Vector2(resolvedStyle.width, Thickness / 2f), Thickness);
            };
        }
    }
}
