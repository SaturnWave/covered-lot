using System;
using CoveredLot.Client.Chrome;
using CoveredLot.Client.Drawing;
using CoveredLot.Core;
using CoveredLot.Core.Drawing;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Pictures;
using PuzzleCore;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client
{
    /// <summary>
    /// The rules in the user's design (Covered Lot v2: the prototype's rules screen): Back and "HOW TO PLAY" on top, then a
    /// scrolling column with the picture of a piece, a tarp, a pillar and a token in its bay, and a numbered card for each
    /// line of the rules. Back returns to the screen the rules were opened from, as it was.
    /// </summary>
    public sealed class RulesView : VisualElement
    {
        private readonly Ink _ink;
        private readonly Backdrop _backdrop = new(Drawing.Light.High);
        private readonly VisualElement _column = Classed.Element(StyleNames.Column, PickingMode.Ignore);

        public RulesView(Ink ink, Action back)
        {
            _ink = ink;
            AddToClassList(StyleNames.View);
            AddToClassList(StyleNames.Rules);
            pickingMode = PickingMode.Ignore;
            VisualElement bar = Classed.Element(StyleNames.RulesBar, PickingMode.Ignore);
            var backButton = new PlateButton(chamfer: 6, depth: 5, back);
            backButton.SetTone(PlateTone.Dark);
            backButton.AddToClassList(StyleNames.Press4);
            backButton.Face.Add(new IconFigure(Icon.Back, 21f, 2.4f, IconStroke.Round));
            bar.Add(backButton);
            Label title = Classed.Label(StyleNames.RulesTitle, PickingMode.Ignore);
            title.text = Copy.Caps(Copy.RulesHeading);
            bar.Add(title);
            _column.Add(bar);
            var scroll = new ScrollView(ScrollViewMode.Vertical);
            scroll.AddToClassList(StyleNames.RulesScroll);
            scroll.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            scroll.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            scroll.Add(new Art(ink));
            ReadOnlyArray<string> numbers = Copy.RuleNumbers;
            for (int index = 0; index < Copy.RulesLines.Count; index++)
            {
                var card = new PlateButton(chamfer: 7, depth: 0, null);
                card.SetTone(PlateTone.Panel);
                card.AddToClassList(StyleNames.RuleCard);
                card.pickingMode = PickingMode.Ignore;
                card.Face.pickingMode = PickingMode.Ignore;
                Label number = Classed.Label(StyleNames.RuleNumber, PickingMode.Ignore);
                number.text = numbers[index];
                var text = new Paragraph(Copy.RulesLines[index]);
                text.AddToClassList(StyleNames.RuleText);
                card.Face.Add(number);
                card.Face.Add(text);
                scroll.Add(card);
            }

            _column.Add(scroll);
            Add(_backdrop);
            Add(_column);
        }

        public void Pad(SafeInsets insets) => ScreenColumns.Pad(_column, insets);

        public void InkResolved() => _backdrop.Paint(_ink);

        /// <summary>The rules' picture, drawn from the prototype's 328 x 116 SVG as it stands.</summary>
        private sealed class Art : VisualElement
        {
            private readonly Ink _ink;
            private readonly Gradient _bevel = new();

            public Art(Ink ink)
            {
                _ink = ink;
                AddToClassList(StyleNames.RulesArt);
                pickingMode = PickingMode.Ignore;
                var tag = new Stage.TagFigure(ink, new Label { text = Copy.RulesArtTag }, castsShadow: false);
                tag.style.left = 124f;
                tag.style.top = 25f;
                Add(tag);
                generateVisualContent += Draw;
            }

            private void Draw(MeshGenerationContext context)
            {
                if (!_ink.IsResolved)
                {
                    return;
                }

                Painter2D p = context.painter2D;
                Shapes.FillRect(p, 0f, 6f, 328f, 102f, _ink.SlabFace);
                Shapes.FillRect(p, 0f, 0f, 328f, 102f, _ink.SlabTop);
                Stroke(p, RulesArt.SlabLines, _ink.SlabLine, 1.5f, LineCap.Butt);

                Fill(p, _ink.Shadow38, 2f, 9f, 46f, 25f, 62f, 25f, 70f, 33f, 70f, 95f, 38f, 95f, 38f, 33f);
                Fill(p, _ink.RulesBlueSide, -8f, 10f, 46f, 15f, 62f, 15f, 70f, 23f, 70f, 85f, 38f, 85f, 38f, 23f);
                Vector2[] blue = Points(-8f, 10f, 46f, 9f, 62f, 9f, 70f, 17f, 70f, 79f, 38f, 79f, 38f, 17f);
                Shapes.FillPolygon(p, blue, 6, Vector2.zero, _ink.TopOf(Swatch.Blue));
                Bevel(p, blue, 19f, 89f);
                Shapes.FillRect(p, 38f, 70f, 18f, 5.6f, _ink.Mark);
                p.strokeColor = _ink.Cream;
                p.lineWidth = 2.5f;
                p.lineCap = LineCap.Round;
                Shapes.StrokeDashedLine(p, new Vector2(46f, 14f), new Vector2(46f, 2f), 1f, 6f);

                Fill(p, _ink.Shadow38, 2f, 9f, 120f, 19f, 152f, 19f, 152f, 71f, 144f, 79f, 128f, 79f, 120f, 71f);
                Fill(p, _ink.TarpSide, 0f, 0f, 120f, 25f, 152f, 25f, 152f, 77f, 144f, 85f, 128f, 85f, 120f, 77f);
                Fill(p, _ink.Tarp, 0f, 0f, 120f, 19f, 152f, 19f, 152f, 71f, 144f, 79f, 128f, 79f, 120f, 71f);
                Stroke(p, RulesArt.Folds, _ink.TarpFold, 1.6f, LineCap.Round);
                p.strokeColor = _ink.TarpStitch;
                p.lineWidth = 1f;
                p.lineCap = LineCap.Butt;
                Shapes.StrokeDashedPolygon(p, Points(0f, 0f, 124f, 23f, 148f, 23f, 148f, 69f, 142f, 75f, 130f, 75f, 124f, 69f), 6, Vector2.zero, 3f, 2.5f);

                Shapes.FillRect(p, 192f, 45f, 30f, 30f, _ink.Shadow35);
                Shapes.FillRect(p, 190f, 41f, 30f, 30f, _ink.PillarSide);
                Shapes.FillRect(p, 190f, 65f, 30f, 7f, _ink.Hazard);
                p.fillColor = _ink.Mark;
                p.BeginPath();
                Shapes.AddPath(p, RulesArt.Hazard, Vector2.zero, 1f);
                p.Fill();
                Shapes.FillRect(p, 190f, 35f, 30f, 30f, _ink.PillarTop);
                Shapes.StrokeRect(p, 196.6f, 41.6f, 16.8f, 16.8f, _ink.PillarRing, 1.5f);

                Shapes.FillRect(p, 262f, 33f, 50f, 38f, _ink.Well);
                Shapes.FillRect(p, 270f, 43f, 26f, 26f, _ink.Shadow40);
                Shapes.FillRect(p, 268f, 43f, 26f, 26f, _ink.RulesGreenSide);
                Shapes.FillRect(p, 268f, 39f, 26f, 26f, _ink.TopOf(Swatch.Green));
                p.fillColor = _ink.Mark;
                p.BeginPath();
                Shapes.AddPath(p, RulesArt.Diamond, Vector2.zero, 1f);
                p.Fill();
            }

            private static void Fill(Painter2D painter, Color colour, float dx, float dy, params float[] corners) =>
                Shapes.FillPolygon(painter, Points(dx, dy, corners), corners.Length / 2, Vector2.zero, colour);

            private static Vector2[] Points(float dx, float dy, params float[] corners)
            {
                var points = new Vector2[corners.Length / 2];
                for (int index = 0; index < points.Length; index++)
                {
                    points[index] = new Vector2(corners[2 * index] + dx, corners[(2 * index) + 1] + dy);
                }

                return points;
            }

            private static void Stroke(Painter2D painter, ReadOnlyArray<PathCommand> path, Color colour, float width, LineCap cap)
            {
                painter.strokeColor = colour;
                painter.lineWidth = width;
                painter.lineCap = cap;
                painter.BeginPath();
                Shapes.AddPath(painter, path, Vector2.zero, 1f);
                painter.Stroke();
                painter.lineCap = LineCap.Butt;
            }

            private void Bevel(Painter2D painter, Vector2[] top, float yTop, float yBottom)
            {
                _bevel.SetKeys(
                    new[] { new GradientColorKey(_ink.BevelTop, 0f), new GradientColorKey(_ink.BevelClear, 0.34f), new GradientColorKey(_ink.BevelBottom, 1f) },
                    new[] { new GradientAlphaKey(_ink.BevelTop.a, 0f), new GradientAlphaKey(_ink.BevelClear.a, 0.34f), new GradientAlphaKey(_ink.BevelBottom.a, 1f) });
                painter.strokeFillGradient = FillGradient.MakeLinearGradient(_bevel, new Vector2(0f, yTop), new Vector2(0f, yBottom), AddressMode.Clamp);
                painter.lineWidth = 1.6f;
                painter.BeginPath();
                Shapes.Polygon(painter, top, 6, Vector2.zero);
                painter.Stroke();
                painter.strokeFillGradient = default;
            }
        }
    }
}
