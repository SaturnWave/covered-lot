using System.Linq;
using CoveredLot.Client;
using CoveredLot.Client.Chrome;
using CoveredLot.Client.Paper;
using CoveredLot.Core;
using CoveredLot.Core.Development;
using CoveredLot.Core.Languages;
using CoveredLot.Core.Pictures;
using CoveredLot.Tests.Support;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.UIElements.TestFramework;
using static CoveredLot.Tests.EditMode.DesignDriver;

namespace CoveredLot.Tests.EditMode
{
    /// <summary>
    /// The lines of print in a language other than English (<see cref="TranslatedLabel"/>), which every label the screens make
    /// is there (<see cref="Classed.Label"/>): words longer than their box are drawn as wide as it is, toward the side they are
    /// set from; words that fit keep their size; in a row a line leaves what stands beside it its room, a figure or a colour's
    /// letter keeps its own, and the words stay on the line they stand on together; and lines read together are drawn in one
    /// size. In English the screens' labels are plain ones.
    /// </summary>
    [HostileCulture]
    public sealed class TranslatedLabelTests : UITestFixture
    {
        private const string LongWords = "THE LONGEST WORDS OF THE WHOLE PAGE";
        private const string ShortWords = "OK";
        private const string Figure = "1,586";
        private const string ColoursLetter = "R";
        private const float Room = 100f;

        /// <summary>What a box or a scale may differ by through the layout's rounding to pixels.</summary>
        private const float Rounding = 0.6f;

        [OneTimeSetUp]
        public void UseTheGamesTheme() => themeStyleSheet = GameTheme.Load();

        [SetUp]
        public void SpeakAnotherLanguageOnAPhonesPanel()
        {
            panelSize = new Vector2(360, 800);
            Copy.Speak(LongerWords.Instance);
        }

        [TearDown]
        public void SpeakEnglish() => Copy.Speak(EnglishWords.Instance);

        [Test]
        public void In_English_a_label_is_a_plain_one()
        {
            Copy.Speak(EnglishWords.Instance);

            Label label = PaperText.Caption(LongWords);

            Assert.That(label.GetType(), Is.EqualTo(typeof(Label)));
        }

        [Test]
        public void Words_longer_than_their_box_are_drawn_as_wide_as_it_is()
        {
            Label label = PaperText.Caption(LongWords);

            Show(FlexDirection.Column, label);

            Assert.That(WidthOfWords(label), Is.GreaterThan(Room), "the words at their own size");
            Assert.That(WidthAsDrawn(label), Is.EqualTo(Room).Within(Rounding));
        }

        [Test]
        public void Words_that_fit_keep_their_size()
        {
            Label label = PaperText.Caption(ShortWords);

            Show(FlexDirection.Column, label);

            Assert.That(label.resolvedStyle.scale.value, Is.EqualTo(Vector3.one));
        }

        [Test]
        public void New_words_in_the_same_box_are_fitted_anew()
        {
            Label label = PaperText.Caption(ShortWords);
            Show(FlexDirection.Column, label);

            label.text = LongWords;
            LetItBeLaidOut();
            float longer = WidthAsDrawn(label);
            label.text = ShortWords;
            LetItBeLaidOut();

            Assert.That(longer, Is.EqualTo(Room).Within(Rounding));
            Assert.That(label.resolvedStyle.scale.value, Is.EqualTo(Vector3.one));
        }

        [TestCase(TextAnchor.MiddleLeft, 0f)]
        [TestCase(TextAnchor.MiddleCenter, 0.5f)]
        [TestCase(TextAnchor.MiddleRight, 1f)]
        public void Words_are_drawn_smaller_toward_the_side_they_are_set_from(TextAnchor anchor, float across)
        {
            Label label = PaperText.Caption(LongWords);
            label.style.unityTextAlign = anchor;

            VisualElement box = Show(FlexDirection.Column, label);

            Assert.That(PointAcross(label.worldBound, across), Is.EqualTo(PointAcross(box.worldBound, across)).Within(Rounding));
            Assert.That(label.worldBound.center.y, Is.EqualTo(box.worldBound.yMin + (label.layout.height / 2f)).Within(Rounding), "the middle of the line's height");
        }

        [Test]
        public void In_a_row_a_line_leaves_what_stands_beside_it_its_room()
        {
            const float Beside = 40f;
            Label label = PaperText.Caption(LongWords);
            var beside = new VisualElement();
            beside.style.width = Beside;
            beside.style.flexShrink = 0f;

            VisualElement row = Show(FlexDirection.Row, label, beside);

            Assert.That(beside.worldBound.width, Is.EqualTo(Beside).Within(Rounding));
            Assert.That(beside.worldBound.xMax, Is.LessThanOrEqualTo(row.worldBound.xMax + Rounding));
            Assert.That(WidthAsDrawn(label), Is.EqualTo(Room - Beside).Within(Rounding));
        }

        [TestCase(Figure)]
        [TestCase(ColoursLetter)]
        public void In_a_row_a_figure_or_a_colour_s_letter_keeps_its_size(string alone)
        {
            Label words = PaperText.Caption(LongWords);
            Label beside = PaperText.Caption(alone);

            Show(FlexDirection.Row, words, beside);

            Assert.That(beside.resolvedStyle.scale.value, Is.EqualTo(Vector3.one));
            Assert.That(beside.layout.width, Is.GreaterThanOrEqualTo(WidthOfWords(beside) - Rounding));
            Assert.That(WidthAsDrawn(words), Is.EqualTo(Room - beside.layout.width).Within(Rounding));
        }

        [Test]
        public void In_a_row_set_at_its_foot_words_keep_the_line_they_stand_on()
        {
            Label words = PaperText.Caption(LongWords);

            Show(FlexDirection.Row, Align.FlexEnd, words);

            var onTheLine = new Vector2(0f, (words.layout.height / 2f) + (LineOfPrint.MiddleToBaseline * words.resolvedStyle.fontSize));
            Assert.That(words.resolvedStyle.scale.value.x, Is.LessThan(1f));
            Assert.That(words.LocalToWorld(onTheLine).y, Is.EqualTo(words.parent.LocalToWorld(words.layout.position + onTheLine).y).Within(Rounding));
        }

        [Test]
        public void Lines_read_together_are_drawn_in_one_size()
        {
            VisualElement lines = PaperText.Lines(StyleNames.SlipSentence, new[] { ShortWords, LongWords });

            Show(FlexDirection.Column, lines);

            Label[] printed = lines.Children().Cast<Label>().ToArray();
            Assert.That(printed[1].resolvedStyle.scale.value.x, Is.LessThan(1f));
            Assert.That(printed[0].resolvedStyle.scale.value, Is.EqualTo(printed[1].resolvedStyle.scale.value));
        }

        private static float PointAcross(Rect rect, float across) => Mathf.Lerp(rect.xMin, rect.xMax, across);

        /// <summary>Shows what is given in a box as wide as <see cref="Room"/>, laid out.</summary>
        private VisualElement Show(FlexDirection direction, params VisualElement[] content) => Show(direction, Align.Stretch, content);

        private VisualElement Show(FlexDirection direction, Align setAt, params VisualElement[] content)
        {
            var screen = new VisualElement();
            screen.AddToClassList(StyleNames.Screen);
            var box = new VisualElement();
            box.style.width = Room;
            box.style.flexDirection = direction;
            box.style.alignItems = setAt;
            foreach (VisualElement element in content)
            {
                box.Add(element);
            }

            screen.Add(box);
            rootVisualElement.Add(screen);
            LetItBeLaidOut();

            return box;
        }

        /// <summary>A frame to lay the box out, one for a line that gives way in its row, and one to draw the words at their size.</summary>
        private void LetItBeLaidOut()
        {
            for (int frame = 0; frame < 3; frame++)
            {
                simulate.FrameUpdate();
            }
        }
    }
}
