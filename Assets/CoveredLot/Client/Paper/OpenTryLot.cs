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
        /// <summary>How far in from the grid's bound the tarp's edge lies, in cells.</summary>
        private const float TarpInset = 0.08f;

        /// <summary>The tarp's units in a cell, and how many of them its corners are cut.</summary>
        private const float UnitsPerCell = 30f;
        private const float TarpCut = 16f;

        /// <summary>How much of the tarp's foot and of its right side its turned corner takes.</summary>
        private const float TurnedAcross = 0.7f;
        private const float TurnedDown = 0.74f;

        private readonly Ink _ink;
        private readonly LotPainter _lot;
        private readonly TurnedTarp _tarp;

        public OpenTryLot(Ink ink)
        {
            _ink = ink;
            _lot = new LotPainter(ink);
            _tarp = new TurnedTarp(ink);
            AddToClassList(StyleNames.OpenTryLot);
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
        }

        private void Draw(MeshGenerationContext context)
        {
            LotCells cells = PicturedLot.Small.Cells;
            float cell = LotPlace.CellOnPaper(layout.width, cells);
            if (!_ink.IsResolved || !(cell > 0f))
            {
                return;
            }

            LotPlace place = LotPlace.OnPaper(Vector2.zero, cell);
            _lot.Draw(context, place, PicturedLot.Small, _ink.Ground, LotGround.Paper);

            float edge = place.Rim + (TarpInset * cell);
            var cloth = new Rect(edge, edge, (cells.Across - (2f * TarpInset)) * cell, (cells.Down - (2f * TarpInset)) * cell);
            float unit = cell / UnitsPerCell;
            _tarp.Draw(context, cloth, unit: unit, cut: TarpCut * unit, new Vector2(TurnedAcross * cloth.width, TurnedDown * cloth.height));
        }
    }
}
