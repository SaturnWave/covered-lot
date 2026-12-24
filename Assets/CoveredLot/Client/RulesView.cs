using System;
using System.Collections.Generic;
using CoveredLot.Client.Chrome;
using CoveredLot.Client.Drawing;
using CoveredLot.Core;
using CoveredLot.Core.Drawing;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Settings;
using PuzzleCore;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client
{
    /// <summary>
    /// The rules in the user's design (Covered Lot v2: the prototype's rules screen): Back and "HOW TO PLAY" on top, then a
    /// scrolling column with the picture of a piece, a tarp, a pillar and a token in its bay, and a numbered card for each
    /// line of the rules, which tell how a piece leaves as the player's setting has it (Q211). Back returns to the screen the
    /// rules were opened from, as it was.
    /// </summary>
    public sealed class RulesView : VisualElement
    {
        private readonly Ink _ink;
        private readonly Backdrop _backdrop = new(Drawing.Light.High);
        private readonly VisualElement _column = Classed.Element(StyleNames.Column, PickingMode.Ignore);
        private readonly List<Paragraph> _lines = new();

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
            ReadOnlyArray<string> lines = Copy.RulesLines(PlaySettings.Default.SlideBy);
            ReadOnlyArray<string> numbers = Copy.RuleNumbers(lines);
            for (int index = 0; index < lines.Count; index++)
            {
                var card = new PlateButton(chamfer: 7, depth: 0, null);
                card.SetTone(PlateTone.Panel);
                card.AddToClassList(StyleNames.RuleCard);
                card.pickingMode = PickingMode.Ignore;
                card.Face.pickingMode = PickingMode.Ignore;
                Label number = Classed.Label(StyleNames.RuleNumber, PickingMode.Ignore);
                number.text = numbers[index];
                var text = new Paragraph(lines[index]);
                text.AddToClassList(StyleNames.RuleText);
                _lines.Add(text);
                card.Face.Add(number);
                card.Face.Add(text);
                scroll.Add(card);
            }

            _column.Add(scroll);
            Add(_backdrop);
            Add(_column);
        }

        /// <summary>Tells the rules as these settings have them: a piece leaves by a slide, or by a tap.</summary>
        public void Follow(PlaySettings settings)
        {
            ReadOnlyArray<string> lines = Copy.RulesLines(settings.SlideBy);
            for (int index = 0; index < lines.Count; index++)
            {
                _lines[index].Text = lines[index];
            }
        }

        public void Pad(SafeInsets insets) => ScreenColumns.Pad(_column, insets);

        public void InkResolved() => _backdrop.Paint(_ink);

        /// <summary>The rules' picture, drawn from the prototype's 328 x 116 SVG as it stands.</summary>
        private sealed class Art : VisualElement
        {
            private readonly Ink _ink;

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
                Shapes.FillRect(p, 0f, 6f, 328f, 102f, _ink.Ground.Face);
                Shapes.FillRect(p, 0f, 0f, 328f, 102f, _ink.Ground.Flat);
                Stroke(p, RulesArt.SlabLines, _ink.Ground.Line, 1.5f, LineCap.Butt);

                Fill(context, _ink.Shadow38, 2f, 9f, 46f, 25f, 62f, 25f, 70f, 33f, 70f, 95f, 38f, 95f, 38f, 33f);
                Fill(context, _ink.RulesBlueSide, -8f, 10f, 46f, 15f, 62f, 15f, 70f, 23f, 70f, 85f, 38f, 85f, 38f, 23f);
                Vector2[] blue = Points(-8f, 10f, 46f, 9f, 62f, 9f, 70f, 17f, 70f, 79f, 38f, 79f, 38f, 17f);
                Shapes.FillPolygon(context, blue, 6, Vector2.zero, _ink.TopOf(Swatch.Blue));
                Bevel.Draw(context, blue, blue.Length, Vector2.zero, BevelInk.Of(_ink, GroundFade.None));
                Shapes.FillRect(p, 38f, 70f, 18f, 5.6f, _ink.Mark);
                p.strokeColor = _ink.Cream;
                p.lineWidth = 2.5f;
                p.lineCap = LineCap.Round;
                Shapes.StrokeDashedLine(p, new Vector2(46f, 14f), new Vector2(46f, 2f), 1f, 6f);

                Fill(context, _ink.Shadow38, 2f, 9f, 120f, 19f, 152f, 19f, 152f, 71f, 144f, 79f, 128f, 79f, 120f, 71f);
                Fill(context, _ink.TarpSide, 0f, 0f, 120f, 25f, 152f, 25f, 152f, 77f, 144f, 85f, 128f, 85f, 120f, 77f);
                Fill(context, _ink.Tarp, 0f, 0f, 120f, 19f, 152f, 19f, 152f, 71f, 144f, 79f, 128f, 79f, 120f, 71f);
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

            private static void Fill(MeshGenerationContext context, Color colour, float dx, float dy, params float[] corners) =>
                Shapes.FillPolygon(context, Points(dx, dy, corners), corners.Length / 2, Vector2.zero, colour);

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
        }
    }
}
