using CoveredLot.Client.Chrome;
using CoveredLot.Client.Drawing;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Session;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>
    /// What a rubber stamp has left over a day's date, across a duel's halves or at the foot of one
    /// (docs/design-q198/pick/a.css, ".stamp"): a word in a frame with cut corners (<see cref="StampFrame"/>), turned a little,
    /// under the word the win's stars, and under them a second line.
    /// </summary>
    public sealed class StampFigure : VisualElement
    {
        /// <summary>The stars' outline on their 24-unit square, as the design's SVG gives it.</summary>
        private const float StarStroke = 1.8f;

        private readonly Vector2[] _corners = new Vector2[8];
        private StampFrame _frame;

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

        /// <summary>
        /// A ready-made line that one of a duel's two has said to the other (Q232), small, in the dull ink and as large as its
        /// place whatever it says; one of a single word is printed a little larger.
        /// </summary>
        public static StampFigure Of(LinePicture line)
        {
            var stamp = new StampFigure(line.Words.ToArray());
            stamp.AddToClassList(StyleNames.StampQuiet);
            stamp.AddToClassList(StyleNames.LineStamp);
            stamp.EnableInClassList(StyleNames.LineSingle, line.Words.Count == 1);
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
            _frame = StampFrame.Of(resolved.customStyle);
            MarkDirtyRepaint();
        }

        private void Draw(MeshGenerationContext context)
        {
            float width = layout.width;
            float height = layout.height;
            if (!_frame.ShowsIn(width, height))
            {
                return;
            }

            _frame.Write(_corners, width, height);
            Shapes.FillStroke(context.painter2D, _corners, _corners.Length, _frame.Line, LineJoin.Miter, _frame.Colour);
        }
    }
}
