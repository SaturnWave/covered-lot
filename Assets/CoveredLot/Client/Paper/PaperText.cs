using System.Collections.Generic;
using System.Linq;
using CoveredLot.Client.Chrome;
using CoveredLot.Core.Pictures;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>The print of the paper tickets: captions, figures, sentences that break by themselves, and lines kept whole.</summary>
    internal static class PaperText
    {
        /// <summary>A small caption in capitals.</summary>
        public static Label Caption(string text) => Print(StyleNames.PaperCaption, text);

        /// <summary>A figure among captions.</summary>
        public static Label Figure(string text) => Print(StyleNames.PaperFigure, text);

        /// <summary>One line of print with this class.</summary>
        public static Label Print(string className, string text)
        {
            Label label = Classed.Label(className, PickingMode.Ignore);
            label.text = text;
            return label;
        }

        /// <summary>
        /// One line of print with an amount of the player's money in it, which is as long as their currency makes it: where its
        /// box is narrower it is drawn as much smaller, as a line in another language is, and in English too.
        /// </summary>
        public static Label Money(string className, string text)
        {
            var label = new TranslatedLabel { text = text, pickingMode = PickingMode.Ignore };
            label.AddToClassList(className);
            return label;
        }

        /// <summary>A line that is drawn smaller when what stands beside it leaves it less room than it needs.</summary>
        public static VisualElement Fitted(string className, string line)
        {
            var label = new FittedLabel(className);
            label.Show(line);
            return Classed.Box(StyleNames.PaperRoom, label);
        }

        /// <summary>A sentence that breaks its lines at the width of its place, in the paper's print and with this class.</summary>
        public static Paragraph Sentence(string className, string text) => Sentence(className, new Paragraph(text));

        /// <summary>The same, its lines about as long as each other.</summary>
        public static Paragraph Balanced(string className, string text) => Sentence(className, new Paragraph(text, TextWrap.Balance));

        /// <summary>Parts of a sentence that each stay on one line, all in one size, under or beside each other as this class lays them out.</summary>
        public static VisualElement Lines(string className, IEnumerable<string> parts)
        {
            Label[] printed = parts.Select(part => Print(StyleNames.Line, part)).ToArray();
            TranslatedLabel.SetAlike(printed);

            return Classed.Box(className, printed);
        }

        private static Paragraph Sentence(string className, Paragraph sentence)
        {
            sentence.AddToClassList(StyleNames.PaperSay);
            sentence.AddToClassList(className);
            return sentence;
        }
    }
}
