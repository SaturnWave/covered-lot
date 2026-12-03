using CoveredLot.Client.Drawing;
using CoveredLot.Core.Pictures;
using PuzzleCore;
using PuzzleCore.Jam;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Stage
{
    /// <summary>
    /// What a piece that has left a covered level leaves behind (the prototype's ghost): a dashed outline of its top, its
    /// colour's mark at its back, its clue tag, and a tick in a cream box when the pencil marks on its tarp held its colour.
    /// It fades in when the piece has gone.
    /// </summary>
    public sealed class GhostFigure : VisualElement
    {
        private readonly Ink _ink;
        private readonly Vector2[] _points = new Vector2[6];
        private readonly Facing _facing;
        private readonly float _k;
        private readonly Swatch _swatch;
        private readonly Vector2 _back;
        private readonly float _markSize;
        private readonly float _inner;
        private readonly bool _confirmed;

        /// <param name="ink">The shared ink.</param>
        /// <param name="rest">The piece's rest rectangle in the stage.</param>
        /// <param name="facing">Its facing.</param>
        /// <param name="k">The nose's cut.</param>
        /// <param name="swatch">Its colour.</param>
        /// <param name="back">Where its mark stands, from its centre.</param>
        /// <param name="cell">The lot's cell.</param>
        /// <param name="inner">The cell's inner side.</param>
        /// <param name="badge">Its clue tag's number, if it has a tag.</param>
        /// <param name="confirmed">Whether its marks held its colour.</param>
        public GhostFigure(Ink ink, Rect rest, Facing facing, float k, Swatch swatch, Vector2 back, float cell, float inner, Option<string> badge, bool confirmed)
        {
            _ink = ink;
            _facing = facing;
            _k = k;
            _swatch = swatch;
            _back = back;
            _markSize = cell * 0.13f;
            _inner = inner;
            _confirmed = confirmed;
            AddToClassList(StyleNames.Ghost);
            pickingMode = PickingMode.Ignore;
            style.position = Position.Absolute;
            style.left = rest.x;
            style.top = rest.y;
            style.width = rest.width;
            style.height = rest.height;
            style.opacity = 0f;
            if (badge.TryGet(out string? number))
            {
                var label = new Label { text = number };
                var tag = new TagFigure(ink, label, castsShadow: true);
                tag.style.left = (rest.width / 2f) + back.x - (inner / 2f) + 3f;
                tag.style.top = (rest.height / 2f) + back.y - (inner / 2f) + 4f;
                Add(tag);
            }

            generateVisualContent += Draw;
        }

        /// <summary>Whether the ghost shows the tick: the marks on the piece's tarp held its colour.</summary>
        public bool Confirmed => _confirmed;

        private void Draw(MeshGenerationContext context)
        {
            if (!_ink.IsResolved)
            {
                return;
            }

            Painter2D painter = context.painter2D;
            float w = resolvedStyle.width;
            float h = resolvedStyle.height;
            var centre = new Vector2(w / 2f, h / 2f);
            // The dashed outline as one fill, its dashes turning the corners as one stroke, as the prototype's polygon is
            // dashed: its translucent colour covers each point once, where stroking each side on its own doubled it at the
            // corners.
            Shapes.Nose(_points, w - 2f, h - 2f, _facing, _k);
            painter.fillColor = _ink.GhostLine;
            painter.BeginPath();
            Shapes.AddDashedOutline(painter, _points, 6, centre, 1.6f, 4f, 3.5f);
            painter.Fill(FillRule.NonZero);
            MarkShape shape = Palette.MarkOf(_swatch);
            Shapes.FillMark(painter, shape, _markSize, centre + _back, _ink.TopOf(_swatch));
            Shapes.StrokeMark(painter, shape, _markSize, centre + _back, _ink.Mark, 1.2f);
            if (_confirmed)
            {
                Vector2 tick = centre + _back + new Vector2((_inner / 2f) - 10f, (_inner / 2f) - 10f);
                Shapes.FillRect(painter, tick.x - 7f, tick.y - 7f, 14f, 14f, _ink.Cream);
                painter.strokeColor = _ink.Mark;
                painter.lineWidth = 2f;
                painter.BeginPath();
                painter.MoveTo(tick + new Vector2(-4f, 0.5f));
                painter.LineTo(tick + new Vector2(-1.2f, 3.3f));
                painter.LineTo(tick + new Vector2(4.2f, -2.6f));
                painter.Stroke();
            }
        }
    }
}
