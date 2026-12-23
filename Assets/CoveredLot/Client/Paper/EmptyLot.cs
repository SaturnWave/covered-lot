using System;
using System.Collections.Generic;
using CoveredLot.Client.Drawing;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Pictures;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>
    /// A lot with nothing on it but its pillars, on the rating board's paper while nobody is on the board
    /// (docs/design-q198/pick/board.html, "ground"). Each window has its own; the sheet of styles gives its size, from which
    /// that of its cells follows.
    /// </summary>
    public sealed class EmptyLot : VisualElement
    {
        private readonly Ink _ink;
        private readonly LotPainter _lot;
        private readonly LotCells _cells;
        private readonly IReadOnlyList<(int Row, int Column)> _pillars;

        private EmptyLot(Ink ink, LotCells cells, params (int Row, int Column)[] pillars)
        {
            _ink = ink;
            _lot = new LotPainter(ink);
            _cells = cells;
            _pillars = pillars;
            AddToClassList(StyleNames.EmptyLot);
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
        }

        /// <summary>The lot this window's paper has room for.</summary>
        public static EmptyLot On(TicketForm form, Ink ink) => form switch
        {
            TicketForm.Phone => new EmptyLot(ink, new LotCells(across: 4, down: 3), (0, 2), (1, 0), (2, 3)),
            TicketForm.Split => new EmptyLot(ink, new LotCells(across: 5, down: 3), (0, 3), (1, 0), (2, 4)),
            TicketForm.Tall => new EmptyLot(ink, new LotCells(across: 7, down: 3), (0, 3), (1, 1), (2, 5)),
            TicketForm.Square => new EmptyLot(ink, new LotCells(across: 4, down: 4), (0, 2), (1, 0), (2, 3), (3, 1)),
            TicketForm.Wide => new EmptyLot(ink, new LotCells(across: 7, down: 4), (0, 3), (1, 1), (2, 5), (3, 2)),
            _ => throw new ArgumentOutOfRangeException(nameof(form), form, "The board has no layout for this window."),
        };

        private void Draw(MeshGenerationContext context)
        {
            float cell = LotPlace.CellOnPaper(layout.width, _cells);
            if (!_ink.IsResolved || !(cell > 0f))
            {
                return;
            }

            LotPlace place = LotPlace.OnPaper(Vector2.zero, cell);
            _lot.DrawEmpty(context.painter2D, place, _cells);
            foreach ((int row, int column) in _pillars)
            {
                _lot.DrawPillar(context, place, row, column);
            }
        }
    }
}
