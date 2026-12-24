using CoveredLot.Client.Drawing;
using CoveredLot.Client.Paper;
using CoveredLot.Core.Pictures;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Fail
{
    /// <summary>
    /// A rewind (docs/design-q198/pick/fail.html, "backOut"): the last vehicle in backs out of its bay and over the bed's edge, its nose
    /// still over the well, with the word on it. The well is free again, so the line round it is cream.
    /// </summary>
    internal sealed class BackOutFigure : VisualElement
    {
        private readonly Ink _ink;
        private readonly RescuePainter _painter;
        private readonly Swatch _swatch;
        private readonly Rect _well;
        private readonly Rect _top;

        public BackOutFigure(Ink ink, RescuePicture.Rewind picture, RescueMeasures measures)
        {
            _ink = ink;
            _swatch = picture.LastIn;
            _painter = new RescuePainter(ink, isDull: !picture.CanTake);
            float side = measures.BackWell;
            float unit = RescuePainter.UnitOf(side);
            _well = new Rect(13f, (2f * unit) + 1f, side, side);
            float left = _well.x + (0.52f * side);
            float high = 0.78f * side;
            float middle = _well.y + (0.45f * side);
            _top = new Rect(left, middle - (high / 2f), measures.Choice.x - left, high);
            pickingMode = PickingMode.Ignore;
            style.width = measures.Choice.x;
            style.height = side + (4f * unit) + 2f;
            style.flexShrink = 0f;
            Add(DrawnWord.Over(new Vector2(_top.center.x + (0.07f * side), middle + (0.35f * measures.BackWord)), StyleNames.RescueBackWord, picture.Word, measures.BackWord));
            generateVisualContent += Draw;
        }

        private void Draw(MeshGenerationContext context)
        {
            if (_ink.IsResolved)
            {
                _painter.DrawWell(context.painter2D, _well, _ink.Cream);
                _painter.DrawLeaving(context, _top, _well.width, _swatch);
            }
        }
    }
}
