using System.Collections.Generic;
using System.Linq;
using CoveredLot.Client.Drawing;
using CoveredLot.Client.Paper;
using CoveredLot.Client.Stage;
using CoveredLot.Core.Pictures;
using PuzzleCore;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Credits
{
    /// <summary>
    /// The credits' picture, which is the game's name: a lot, half of it covered by one big tarp, with a cover or two of their own
    /// on the open half, each with its number.
    /// </summary>
    internal sealed class CreditsLot : VisualElement
    {
        /// <summary>How far from the upper left corner of a cover's top its number tag lies, in cells.</summary>
        private static readonly Vector2 TagInset = new(0.06f, 0.08f);

        /// <summary>The cell a tag is drawn at its own size on, and the least of that size.</summary>
        private const float TagCell = 46f;
        private const float LeastTag = 0.7f;

        private readonly Ink _ink;
        private readonly CreditsBoard _board;
        private readonly LotPlace _place;
        private readonly LotPainter _painter;
        private readonly HalfOffTarp _tarp;

        /// <param name="numbers">The numbers of the pieces with covers of their own, the first one's first.</param>
        public CreditsLot(Ink ink, CreditsBoard board, ReadOnlyArray<string> numbers)
        {
            _ink = ink;
            _board = board;
            _place = LotPlace.OnPaper(Vector2.zero, board.Cell);
            _painter = new LotPainter(ink);
            _tarp = new HalfOffTarp(ink, board.Lot, board.Hem);
            AddToClassList(StyleNames.CreditsLot);
            pickingMode = PickingMode.Ignore;
            Vector2 slab = _place.SizeFor(board.Lot.Cells);
            Height = slab.y + _place.Thickness;
            style.width = slab.x;
            style.height = Height;
            generateVisualContent += Draw;

            IEnumerable<PicturedPiece> covered = board.Lot.Pieces.Where(piece => !piece.Colour.HasValue);
            foreach ((PicturedPiece piece, string number) in covered.Zip(numbers, (piece, number) => (piece, number)))
            {
                Add(TagOf(piece, number));
            }
        }

        /// <summary>The lot's own height, its thickness with it, before it is shown any smaller.</summary>
        public float Height { get; }

        private void Draw(MeshGenerationContext context)
        {
            if (!_ink.IsResolved)
            {
                return;
            }

            _painter.DrawEmpty(context, _place, _board.Lot.Cells);
            foreach ((int row, int column) in _board.Pillars)
            {
                _painter.DrawPillar(context, _place, row, column);
            }

            foreach (PicturedPiece piece in _board.Lot.Pieces)
            {
                _painter.DrawPiece(context, _place, piece);
            }

            _tarp.Draw(context, new CellPlace(_place.Grid, _place.Cell));
        }

        private TagFigure TagOf(PicturedPiece piece, string number)
        {
            float cell = _place.Cell;
            Vector2 top = LotPainter.SizeOf(piece, cell);
            Vector2 at = _place.MiddleOf(piece.Row, piece.Column, piece.Cells) - (top / 2f) + (TagInset * cell);

            var tag = new TagFigure(_ink, new Label(number), castsShadow: true);
            tag.style.left = at.x;
            tag.style.top = at.y;
            tag.style.scale = new Scale(Vector2.one * Mathf.Max(LeastTag, cell / TagCell));

            return tag;
        }
    }
}
