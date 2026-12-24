using CoveredLot.Client.Chrome;
using CoveredLot.Client.Drawing;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Session;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>
    /// The rubber stamp over a day's date or across a duel's halves (docs/design-q198/pick/a.css, ".stamp"): a word in a frame
    /// with cut corners, turned a little, under the word the win's stars, and under them a second line. The frame's colour, line
    /// and corner come from the sheet, which has them for each size of the paper.
    /// </summary>
    public sealed class StampFigure : VisualElement
    {
        /// <summary>
        /// How much less than the frame's outer corner the line's middle is cut, as a fraction of the line's width: half of
        /// what the inner corner loses against the outer one, two less the root of two.
        /// </summary>
        private const float CutLostAtMiddle = 0.293f;

        /// <summary>The stars' outline on their 24-unit square, as the design's SVG gives it.</summary>
        private const float StarStroke = 1.8f;

        private static readonly CustomStyleProperty<Color> ColourProperty = new("--cl-stamp-colour");
        private static readonly CustomStyleProperty<float> LineProperty = new("--cl-stamp-line");
        private static readonly CustomStyleProperty<float> CornerProperty = new("--cl-stamp-corner");

        private readonly Vector2[] _frame = new Vector2[8];
        private Color _colour = Color.clear;
        private float _line;
        private float _corner;

        private StampFigure(params string[] words)
        {
            AddToClassList(StyleNames.Stamp);
            pickingMode = PickingMode.Ignore;
            foreach (string word in words)
            {
                Label print = Classed.Label(StyleNames.StampWord, PickingMode.Ignore);
                print.text = word;
                Add(print);
            }

            generateVisualContent += Draw;
            RegisterCallback<CustomStyleResolvedEvent>(ReadStyle);
        }

        /// <summary>The red stamp of a win, with the stars it earned.</summary>
        public static StampFigure WithStars(string word, StarRating earned)
        {
            var stamp = new StampFigure(word);
            VisualElement row = Classed.Element(StyleNames.StampStars, PickingMode.Ignore);
            for (int star = 1; star <= (int)StarRating.Three; star++)
            {
                var figure = new StarFigure(StarStroke, LineJoin.Miter);
                figure.Show(won: star <= (int)earned);
                row.Add(figure);
            }

            stamp.Add(row);
            return stamp;
        }

        /// <summary>The same with a second line under the stars.</summary>
        public static StampFigure WithStars(string word, StarRating earned, string under)
        {
            StampFigure stamp = WithStars(word, earned);
            stamp.Add(LineUnder(under));
            return stamp;
        }

        /// <summary>The red stamp with no stars: a word, and a second line under it.</summary>
        public static StampFigure Saying(string word, string under)
        {
            var stamp = new StampFigure(word);
            stamp.Add(LineUnder(under));
            return stamp;
        }

        /// <summary>The stamp of a day not solved: its word alone, in the dull ink.</summary>
        public static StampFigure Quiet(string word)
        {
            var stamp = new StampFigure(word);
            stamp.AddToClassList(StyleNames.StampQuiet);
            return stamp;
        }

        /// <summary>The stamp of a duel: red for a win, in the dull ink for any other end; its words in one line, or one under the other.</summary>
        public static StampFigure Of(DuelStampPicture duel, bool inOneLine)
        {
            StampFigure stamp = inOneLine ? new StampFigure(duel.Word) : new StampFigure(duel.Parts.ToArray());
            stamp.EnableInClassList(StyleNames.StampQuiet, !duel.IsLoud);
            stamp.EnableInClassList(StyleNames.StampLong, duel.IsLong);
            return stamp;
        }

        private static Label LineUnder(string words)
        {
            Label line = Classed.Label(StyleNames.StampUnder, PickingMode.Ignore);
            line.text = words;
            return line;
        }

        private void ReadStyle(CustomStyleResolvedEvent resolved)
        {
            ICustomStyle custom = resolved.customStyle;
            _colour = custom.TryGetValue(ColourProperty, out Color colour) ? colour : Color.clear;
            _line = custom.TryGetValue(LineProperty, out float line) ? line : 0f;
            _corner = custom.TryGetValue(CornerProperty, out float corner) ? corner : 0f;
            MarkDirtyRepaint();
        }

        private void Draw(MeshGenerationContext context)
        {
            float width = layout.width;
            float height = layout.height;
            if (_colour.a <= 0f || !(width > _line) || !(height > _line))
            {
                return;
            }

            float half = _line / 2f;
            Shapes.Octagon(_frame, half, half, width - _line, height - _line, _corner - (CutLostAtMiddle * _line));
            Shapes.FillStroke(context.painter2D, _frame, _frame.Length, _line, LineJoin.Miter, _colour);
        }
    }
}
