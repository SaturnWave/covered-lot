using System.Collections.Generic;
using System.Linq;
using CoveredLot.Client.Drawing;
using CoveredLot.Client.Paper;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Pictures;
using PuzzleCore;
using PuzzleCore.Jam;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Shop
{
    /// <summary>
    /// The place of what costs money while the store has not said what it costs (docs/design-q198/pick/shop.html, "offline"):
    /// only the lot's paint, its tarp folded back over the far edge, and on a large window the places the lot's pieces left.
    /// What there is to say stands in the lowest rows, a line to a row on a large window and all of it in one on a narrow.
    /// </summary>
    internal sealed class EmptyGoodsPlace : VisualElement
    {
        /// <summary>The tarp's unit on a large window.</summary>
        private const float LargeUnit = 1.2f;

        /// <summary>The paint's lines, whatever the size of the cells.</summary>
        private const float LineWidth = 1.5f;

        /// <summary>The two pieces that stood in the one row a wide window has for them, and the pillar beside them.</summary>
        private static readonly PicturedPiece[] InOneRow =
        {
            new(row: 0, column: 0, Facing.West, Option.None<Swatch>()),
            new(row: 0, column: 2, Facing.East, Option.None<Swatch>()),
        };

        /// <summary>The pieces in the rows a square window has for them.</summary>
        private static readonly PicturedPiece[] InThreeRows =
            PicturedLot.Small.Pieces.Where(piece => piece.FitsIn(new LotCells(across: 5, down: 3))).ToArray();

        private readonly Ink _ink;
        private readonly TicketForm _form;
        private readonly FoldedTarp _tarp;
        private readonly LotPainter _lots;
        private readonly VisualElement _rows = Classed.Element(StyleNames.EmptyGoodsRows, PickingMode.Ignore);
        private readonly FollowedSize _size = new();
        private readonly Vector2[] _bound = new Vector2[4];
        private readonly Vector2[] _piece = new Vector2[6];

        public EmptyGoodsPlace(Ink ink, TicketForm form)
        {
            _ink = ink;
            _form = form;
            _tarp = new FoldedTarp(ink);
            _lots = new LotPainter(ink);
            AddToClassList(StyleNames.EmptyGoods);
            pickingMode = PickingMode.Ignore;
            Add(_rows);
            generateVisualContent += Draw;
            RegisterCallback<GeometryChangedEvent>(_ =>
            {
                if (_size.Follow(layout.size))
                {
                    SetRows();
                    MarkDirtyRepaint();
                }
            });
        }

        private bool IsLarge => _form is TicketForm.Square or TicketForm.Wide;

        private float ClothHeight => IsLarge ? 58f : 38f;

        private int ColumnCount => _form switch
        {
            TicketForm.Wide => 6,
            TicketForm.Tall => 7,
            _ => 5,
        };

        private int RowCount => _form switch
        {
            TicketForm.Wide => 6,
            TicketForm.Square => 8,
            _ => 3,
        };

        private float ColumnWidth => _size.Value.x / ColumnCount;

        /// <summary>The cells are squares on a large window; on a narrow one the rows share the place's height, the first of them half under the cloth.</summary>
        private float RowHeight => IsLarge ? ColumnWidth : (_size.Value.y - (ClothHeight / 2f)) / RowCount;

        /// <summary>Says these lines over the lowest row, and puts this in that row, which stays empty without it.</summary>
        public void Say(IReadOnlyList<string> lines, params VisualElement[] under)
        {
            _rows.Clear();
            foreach (string[] together in IsLarge ? lines.Select(line => new[] { line }) : new[] { lines.ToArray() })
            {
                _rows.Add(Classed.Box(StyleNames.EmptyGoodsRow, together.Select(line => PaperText.Fitted(StyleNames.EmptyGoodsLine, line)).ToArray()));
            }

            _rows.Add(Classed.Box(StyleNames.EmptyGoodsRow, under));
            SetRows();
        }

        private void SetRows()
        {
            if (!(RowHeight > 0f))
            {
                return;
            }

            foreach (VisualElement row in _rows.Children())
            {
                row.style.height = RowHeight;
            }
        }

        private void Draw(MeshGenerationContext context)
        {
            if (!_ink.IsResolved || !(RowHeight > 0f))
            {
                return;
            }

            float top = _size.Value.y - (RowCount * RowHeight);
            DrawPaint(context.painter2D, top);
            if (IsLarge)
            {
                DrawWhatIsLeft(context, top + RowHeight);
            }

            _tarp.Draw(context, new Vector2(_size.Value.x, ClothHeight), IsLarge ? LargeUnit : 1f);
        }

        /// <summary>The lines between the cells, and the dashes round them.</summary>
        private void DrawPaint(Painter2D painter, float top)
        {
            Vector2 size = _size.Value;
            float height = size.y - top;
            for (int column = 1; column < ColumnCount; column++)
            {
                Shapes.FillRect(painter, (column * ColumnWidth) - (LineWidth / 2f), top, LineWidth, height, _ink.Ground.Line);
            }

            for (int row = 1; row < RowCount; row++)
            {
                Shapes.FillRect(painter, 0f, top + (row * RowHeight) - (LineWidth / 2f), size.x, LineWidth, _ink.Ground.Line);
            }

            _bound[0] = new Vector2(0f, top);
            _bound[1] = new Vector2(size.x, top);
            _bound[2] = size;
            _bound[3] = new Vector2(0f, size.y);
            painter.strokeColor = _ink.Ground.Dash;
            painter.lineWidth = LineWidth;
            painter.lineCap = LineCap.Butt;
            Shapes.StrokeDashedPolygon(painter, _bound, _bound.Length, Vector2.zero, 6f, 5f);
        }

        /// <summary>The places the pieces left, and the pillar, which never leaves.</summary>
        private void DrawWhatIsLeft(MeshGenerationContext context, float top)
        {
            bool hasOneRow = _form == TicketForm.Wide;
            var place = new LotPlace(new Vector2(0f, top), ColumnWidth, rim: 0f);
            Painter2D painter = context.painter2D;
            painter.strokeColor = _ink.GhostLine;
            painter.lineWidth = 1.6f;
            painter.lineCap = LineCap.Butt;
            foreach (PicturedPiece piece in hasOneRow ? InOneRow : InThreeRows)
            {
                LotPainter.Outline(_piece, piece, place.Cell);
                Shapes.StrokeDashedPolygon(painter, _piece, _piece.Length, place.MiddleOf(piece.Row, piece.Column, piece.Cells), 4f, 3.5f);
            }

            _lots.DrawPillar(context, place, hasOneRow ? 0 : PicturedLot.Pillar.Row, hasOneRow ? 4 : PicturedLot.Pillar.Column);
        }
    }
}
