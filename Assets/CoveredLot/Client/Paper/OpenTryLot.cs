using CoveredLot.Client.Drawing;
using CoveredLot.Core.Pictures;
using PuzzleCore;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>
    /// The lot of a duel's try that is open, half out of its tarp, on the corner of its stub (docs/design-q198/pick/duel.html,
    /// "olot"). It is always the same picture, as the other lots on the tickets are. The sheet gives its width, and the rest
    /// follows from it.
    /// </summary>
    public sealed class OpenTryLot : VisualElement
    {
        private const int PillarRow = 2;
        private const int PillarColumn = 3;

        /// <summary>How far in from the grid's bound the tarp's edge lies, in cells.</summary>
        private const float TarpInset = 0.08f;

        /// <summary>The tarp's units in a cell, and how many of them its corners are cut.</summary>
        private const float UnitsPerCell = 30f;
        private const float TarpCut = 16f;

        /// <summary>How much of the tarp's foot and of its right side its turned corner takes.</summary>
        private const float TurnedAcross = 0.7f;
        private const float TurnedDown = 0.74f;

        private readonly Ink _ink;
        private readonly LotOnPaper _lot;
        private readonly TurnedTarp _tarp;

        public OpenTryLot(Ink ink)
        {
            _ink = ink;
            _lot = new LotOnPaper(ink);
            _tarp = new TurnedTarp(ink);
            AddToClassList(StyleNames.OpenTryLot);
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
        }

        private void Draw(MeshGenerationContext context)
        {
            LotCells cells = LotOnPaper.PicturedCells;
            float cell = layout.width / (cells.Across + (2f * LotOnPaper.Rim));
            if (!_ink.IsResolved || !(cell > 0f))
            {
                return;
            }

            _lot.DrawSlab(context.painter2D, Vector2.zero, cells, cell);
            foreach (PicturedPiece piece in LotOnPaper.Pieces)
            {
                _lot.DrawPiece(context, Vector2.zero, cell, piece);
            }

            _lot.DrawPillar(context, Vector2.zero, cell, PillarRow, PillarColumn);

            float edge = (LotOnPaper.Rim + TarpInset) * cell;
            var cloth = new Rect(edge, edge, (cells.Across - (2f * TarpInset)) * cell, (cells.Down - (2f * TarpInset)) * cell);
            float unit = cell / UnitsPerCell;
            _tarp.Draw(context, cloth, unit: unit, cut: TarpCut * unit, new Vector2(TurnedAcross * cloth.width, TurnedDown * cloth.height));
        }
    }
}
