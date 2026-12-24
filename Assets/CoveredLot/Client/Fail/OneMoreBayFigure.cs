using CoveredLot.Client.Drawing;
using CoveredLot.Client.Paper;
using CoveredLot.Core.Pictures;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Fail
{
    /// <summary>
    /// One more bay (docs/design-q198/pick/fail.html, "oneMore"): the full strip runs in from the plate's left edge with its last
    /// vehicles, and a free bay with its words on its floor is held over the strip's end. The element is as wide as the plate, and
    /// what holds it cuts the strip off there.
    /// </summary>
    internal sealed class OneMoreBayFigure : VisualElement
    {
        /// <summary>From the new bay to the plate's right edge.</summary>
        private const float BesideTheBay = 9f;

        private readonly Ink _ink;
        private readonly RescuePainter _painter;
        private readonly RescuePicture.OneMoreBay _picture;

        /// <summary>The strip's top, as far as the plate shows it, and its last well.</summary>
        private readonly Rect _strip;
        private readonly Rect _lastWell;

        /// <summary>The new bay's top, and its well.</summary>
        private readonly Rect _bay;
        private readonly Rect _newWell;

        public OneMoreBayFigure(Ink ink, RescuePicture.OneMoreBay picture, RescueMeasures measures)
        {
            _ink = ink;
            _picture = picture;
            _painter = new RescuePainter(ink, isDull: !picture.CanTake);
            float width = measures.Choice.x;
            float u = RescuePainter.UnitOf(measures.StripWell);
            float v = RescuePainter.UnitOf(measures.NewWell);
            float side = measures.NewWell + (16f * v);
            _bay = new Rect(width - BesideTheBay - side, 0f, side, side);
            _newWell = new Rect(_bay.x + (8f * v), 8f * v, measures.NewWell, measures.NewWell);
            float high = measures.StripWell + (18f * u);
            float top = ((side + (7f * v) - high - (7f * u)) / 2f) + 4f;
            _strip = new Rect(0f, top, _bay.x + 6f, high);
            _lastWell = new Rect(_bay.x - (4f * u) - measures.StripWell, top + (9f * u), measures.StripWell, measures.StripWell);
            pickingMode = PickingMode.Ignore;
            style.width = width;
            style.height = side + (14f * v);
            style.flexShrink = 0f;
            Add(DrawnWord.Over(new Vector2(_bay.center.x, _newWell.y + (0.56f * _newWell.height)), StyleNames.RescuePlus, picture.OneMore, 27f * v));
            Add(DrawnWord.Over(new Vector2(_bay.center.x, _newWell.y + (0.84f * _newWell.height)), StyleNames.RescueBayWord, picture.Bay, 13.5f * v));
            generateVisualContent += Draw;
        }

        private void Draw(MeshGenerationContext context)
        {
            if (_ink.IsResolved)
            {
                DrawStrip(context);
                DrawNewBay(context.painter2D);
            }
        }

        private void DrawStrip(MeshGenerationContext context)
        {
            Painter2D painter = context.painter2D;
            float u = RescuePainter.UnitOf(_lastWell.width);
            float v = RescuePainter.UnitOf(_newWell.width);
            _painter.Fill(painter, new Rect(0f, _strip.y + (8f * u), _bay.x - (3f * v), _strip.height + (2f * u)), _ink.Shadow25);
            _painter.Fill(painter, new Rect(0f, _strip.y + (4f * u), _strip.width, _strip.height + (3f * u)), _ink.RailFace);
            _painter.Fill(painter, _strip, _ink.RailTop);
            _painter.Fill(painter, new Rect(0f, _strip.y, _strip.width, 2f * u), _ink.RailRim);
            for (int place = 0; place < RescuePicture.OneMoreBay.MostParked; place++)
            {
                var well = new Rect(_lastWell.x - (place * 56f * u), _lastWell.y, _lastWell.width, _lastWell.height);
                _painter.DrawWell(painter, well, _ink.Accent);
                if (place < _picture.LastParked.Count)
                {
                    _painter.DrawParked(context, well, _picture.LastParked[place]);
                }
            }
        }

        private void DrawNewBay(Painter2D painter)
        {
            float v = RescuePainter.UnitOf(_newWell.width);
            _painter.Fill(painter, new Rect(_bay.x - (3f * v), 11f * v, _bay.width + (7f * v), _bay.height + (3f * v)), _ink.Shadow34);
            _painter.Fill(painter, new Rect(_bay.x, 4f * v, _bay.width, _bay.height + (3f * v)), _ink.RailFace);
            _painter.Fill(painter, _bay, _ink.NewBayTop);
            _painter.Fill(painter, new Rect(_bay.x, 0f, _bay.width, 2f * v), _ink.NewBayRim);
            _painter.DrawWell(painter, _newWell, _ink.Cream);
        }
    }
}
