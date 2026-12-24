using System;
using CoveredLot.Client.Chrome;
using CoveredLot.Client.Drawing;
using CoveredLot.Core.Pictures;
using PuzzleCore;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Tags
{
    /// <summary>
    /// What tags say, as the prototype sets it: each part in a run of its own, its words, or a colour's token and letter, so that a
    /// long line breaks only between runs. All of a tag's words have one size, in another language as well.
    /// </summary>
    internal static class TagWords
    {
        /// <param name="token">How large a colour's token is.</param>
        public static VisualElement Of(Ink ink, ReadOnlyArray<TagPart> parts, float token)
        {
            VisualElement words = Classed.Element(StyleNames.TagWords, PickingMode.Ignore);
            foreach (TagPart part in parts)
            {
                words.Add(RunOf(ink, part, token));
            }

            TranslatedLabel.SetAlike(words.Query<Label>().ToList());

            return words;
        }

        /// <summary>
        /// One run. A space it ends with ("not ") is a margin of a space's width, so that the run measures the same however much
        /// room its line has.
        /// </summary>
        private static VisualElement RunOf(Ink ink, TagPart part, float token)
        {
            VisualElement run = Classed.Element(StyleNames.TagRun, PickingMode.Ignore);
            string text;
            switch (part)
            {
                case TagPart.Words words:
                    text = words.Text;
                    break;
                case TagPart.Colour colour:
                    var swatch = new SwatchToken(ink, token, 0f);
                    swatch.Show(colour.Swatch);
                    run.AddToClassList(StyleNames.TagColour);
                    run.Add(swatch);
                    text = colour.Letter;
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(part), "The tags have no look for this kind of part.");
            }

            Label print = Classed.Label(PickingMode.Ignore);
            print.text = text.TrimEnd(' ');
            run.Add(print);
            run.EnableInClassList(StyleNames.TagSpace, text.EndsWith(' '));

            return run;
        }
    }
}
