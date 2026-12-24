using CoveredLot.Client.Drawing;
using CoveredLot.Client.Paper;
using CoveredLot.Core.Pictures;
using PuzzleCore;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Prize
{
    /// <summary>
    /// A prize's board as it hangs (docs/design-q198/pick/reward.html, "hung"): two eyelets in the ticket's paper, and a rope
    /// from each, one strand of it behind the board and one before it, down to the board's hole. The middle between the
    /// eyelets lies where this element is put. Where there is less room under them than in the design, all of it is smaller.
    /// </summary>
    internal sealed class HangingBoard : VisualElement
    {
        private readonly Ink _ink;
        private readonly BoardMeasures _measures;
        private readonly Rope _rope;
        private readonly float _turn;

        /// <param name="stacks">The coins beside the gold's tag, as many in each stack.</param>
        public HangingBoard(Ink ink, PrizePicture prize, BoardMeasures measures, ReadOnlyArray<int> stacks)
        {
            _ink = ink;
            _measures = measures;
            _rope = new Rope(measures.Unit);
            _turn = measures.Turn * Mathf.Deg2Rad;
            AddToClassList(StyleNames.PrizeHanging);
            pickingMode = PickingMode.Ignore;
            style.width = measures.Size.x;
            style.height = measures.Reach;
            style.left = -measures.Size.x / 2f;
            style.transformOrigin = new TransformOrigin(Length.Percent(50f), 0f);
            VisualElement before = Classed.Element(StyleNames.PrizeLayer, PickingMode.Ignore);
            before.generateVisualContent += DrawBeforeTheBoard;
            Add(new PrizeBoard(ink, prize, measures, stacks));
            Add(before);
            generateVisualContent += DrawBehindTheBoard;
        }

        /// <summary>Makes all of it smaller where it reaches further than this under its eyelets.</summary>
        public void FitInto(float room)
        {
            if (room > 0f)
            {
                style.scale = new Scale(Vector2.one * Mathf.Min(1f, room / _measures.Reach));
            }
        }

        private void DrawBehindTheBoard(MeshGenerationContext context)
        {
            if (!_ink.IsResolved)
            {
                return;
            }

            Painter2D painter = context.painter2D;
            foreach (float eyelet in new[] { -_measures.Eyelet, _measures.Eyelet })
            {
                PaperEyelet.Draw(painter, _ink, At(eyelet, 0f), _measures.Unit);
                _rope.Draw(painter, StrandBehind(eyelet), _ink.RopeLine, _ink.RopeBack, _ink.TarpSide);
            }
        }

        private void DrawBeforeTheBoard(MeshGenerationContext context)
        {
            if (!_ink.IsResolved)
            {
                return;
            }

            Painter2D painter = context.painter2D;
            foreach (float eyelet in new[] { -_measures.Eyelet, _measures.Eyelet })
            {
                _rope.DrawShadow(painter, StrandBefore(eyelet, moved: 5f), _ink.Shadow22);
                _rope.Draw(painter, StrandBefore(eyelet, moved: 0f), _ink.RopeLine, _ink.Tarp, _ink.RopeBack);
            }
        }

        /// <summary>The strand that runs behind the board, over its upper edge.</summary>
        private Strand StrandBehind(float eyelet)
        {
            float unit = _measures.Unit;
            Vector2 hole = OnTheBoard(eyelet, _measures.Holes);
            Vector2 edge = OnTheBoard(eyelet, 0f);
            return new Strand(
                At(eyelet + (2f * unit), 4f * unit),
                At(eyelet + (13f * unit), 0.34f * hole.y),
                At(hole.x + (11f * unit), 0.5f * hole.y),
                At(hole.x + (6f * unit), edge.y + (10f * unit)));
        }

        /// <summary>The strand that comes down in front of the board to its hole, moved to the right and down by this many of its units.</summary>
        private Strand StrandBefore(float eyelet, float moved)
        {
            float unit = _measures.Unit;
            Vector2 hole = OnTheBoard(eyelet, _measures.Holes);
            Vector2 by = Vector2.one * (moved * unit);
            return new Strand(
                by + At(eyelet - (2f * unit), 4f * unit),
                by + At(eyelet - (12f * unit), 0.34f * hole.y),
                by + At(hole.x - (9f * unit), 0.7f * hole.y),
                by + At(hole.x - (3f * unit), hole.y - (6f * unit)));
        }

        /// <summary>Where the point under this eyelet and so far under the board's upper edge lies once the board has swung.</summary>
        private Vector2 OnTheBoard(float eyelet, float under)
        {
            float down = _measures.Drop + under;
            (float sin, float cos) = (Mathf.Sin(_turn), Mathf.Cos(_turn));
            return new Vector2((eyelet * cos) - (down * sin), (eyelet * sin) + (down * cos));
        }

        /// <summary>The point of this element that lies here from the middle between the eyelets.</summary>
        private Vector2 At(float x, float y) => new((_measures.Size.x / 2f) + x, y);
    }
}
