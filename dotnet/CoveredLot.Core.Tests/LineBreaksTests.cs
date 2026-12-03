using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Tests.Support;
using PuzzleCore;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// Where a paragraph's lines break (<see cref="LineBreaks.Pretty"/>), against Chrome's own breaks of the design's
    /// paragraphs under <c>text-wrap: pretty</c>, measured in the prototype at every width from 100 to 320 units
    /// (<see cref="ChromePrettyBreaks"/>): the same lines at every one of those widths, among them the breaks the fidelity
    /// review asked for (docs/design-v2/compare/fidelity-review.md, issue 11), where filling each line would leave a lone
    /// word on the last; and the edges no design paragraph reaches: no words, a word wider than the line, a lone last
    /// word wider than a third of the line, and a last line that no breaking can give two words.
    /// </summary>
    public sealed class LineBreaksTests
    {
        /// <summary>The rule cards' text column, the fail card's inside and the mark sheet's title, in units.</summary>
        private const int RuleText = 260;
        private const int FailCard = 280;

        [Fact]
        public void Every_design_paragraph_breaks_as_Chrome_breaks_it_at_every_width_from_100_to_320_units()
        {
            var wrong = new List<string>();
            int widths = 0;
            foreach (ChromePrettyBreaks.Paragraph paragraph in ChromePrettyBreaks.Paragraphs)
            {
                foreach (ChromePrettyBreaks.Run run in paragraph.Runs)
                {
                    for (int width = run.From; width <= run.To; width++)
                    {
                        widths++;
                        int[] breaks = LineBreaks.Pretty(Words(paragraph), Units(width)).ToArray();
                        if (!breaks.SequenceEqual(run.Breaks))
                        {
                            wrong.Add(paragraph.Name + " at " + width + ": Chrome [" + string.Join(",", run.Breaks) + "], got [" + string.Join(",", breaks) + "]");
                        }
                    }
                }
            }

            Assert.Equal(13 * 221 - 1, widths);
            Assert.True(wrong.Count == 0, string.Join("; ", wrong));
        }

        [Fact]
        public void The_rules_and_the_fail_card_break_as_the_prototype_shows_them_with_no_lone_word_on_a_last_line()
        {
            Assert.Equal(
                new[] { "Drag a piece out the way its nose", "points. It goes only if nothing is in", "its way." },
                Lines(Paragraph("Rule2"), RuleText));
            Assert.Equal(
                new[]
                {
                    "Press and hold a tarp to mark the",
                    "colours it could be. Tap a colour",
                    "under \"Still covered\" to outline the",
                    "tarps with no marks or marked with",
                    "that colour.",
                },
                Lines(Paragraph("Rule7"), RuleText));
            Assert.Equal(new[] { "\"Most bays used\" counts the most", "bays full at once. Match the par for", "3 stars." }, Lines(Paragraph("Rule8"), RuleText));
            Assert.Equal(new[] { "Three of one colour leave the", "bays together." }, Lines(Paragraph("FailBody"), FailCard));
        }

        [Fact]
        public void A_lone_last_word_wider_than_a_third_of_the_line_stays_where_filling_the_lines_put_it()
        {
            // "Each piece that leaves waits in one of the bays below." at 100 units leaves "below." alone, at 44% of the line.
            Assert.Equal(new[] { "Each piece", "that leaves", "waits in one of", "the bays", "below." }, Lines(Paragraph("Rule3"), 100));
        }

        [Fact]
        public void No_words_make_one_line_and_a_word_wider_than_the_line_stands_on_a_line_of_its_own()
        {
            var none = new ParagraphWords(ReadOnlyArray.Empty<TextWidth>(), Units(3));

            Assert.Empty(LineBreaks.Pretty(none, Units(100)));
            Assert.Equal(new[] { 1 }, LineBreaks.Pretty(Words(Units(150), Units(40)), Units(100)).ToArray());
            Assert.Equal(new[] { 1, 2 }, LineBreaks.Pretty(Words(Units(40), Units(150), Units(40)), Units(100)).ToArray());
        }

        [Fact]
        public void A_lone_short_last_word_stays_when_no_breaking_can_give_the_last_line_two_words()
        {
            // The last two words never fit on one line together, so the lone 20-unit word stays alone.
            Assert.Equal(new[] { 1 }, LineBreaks.Pretty(Words(Units(90), Units(20)), Units(100)).ToArray());
        }

        [Fact]
        public void A_lone_short_last_word_takes_the_word_before_it_when_that_is_the_only_fix()
        {
            // 60 + 3 + 30 = 93 fits, + 3 + 20 = 116 does not: filled, the last line is "20" alone, a fifth of the line.
            Assert.Equal(new[] { 1 }, LineBreaks.Pretty(Words(Units(60), Units(30), Units(20)), Units(100)).ToArray());
        }

        private static ChromePrettyBreaks.Paragraph Paragraph(string name) =>
            ChromePrettyBreaks.Paragraphs.Single(paragraph => paragraph.Name == name);

        private static ParagraphWords Words(ChromePrettyBreaks.Paragraph paragraph) =>
            new(ReadOnlyArray.CopyOf(paragraph.Words.Select(width => new TextWidth(width))), new TextWidth(paragraph.Space));

        /// <summary>Words of these widths with a space of 3 units between two.</summary>
        private static ParagraphWords Words(params TextWidth[] words) => new(ReadOnlyArray.CopyOf(words), Units(3));

        private static TextWidth Units(int units) => new(units * TextWidth.PerUnit);

        private static string[] Lines(ChromePrettyBreaks.Paragraph paragraph, int width)
        {
            string[] words = paragraph.Text.Split(' ');
            int[] breaks = LineBreaks.Pretty(Words(paragraph), Units(width)).ToArray();
            int[] starts = new[] { 0 }.Concat(breaks).ToArray();
            int[] ends = breaks.Concat(new[] { words.Length }).ToArray();
            return starts.Zip(ends, (start, end) => string.Join(" ", words, start, end - start)).ToArray();
        }
    }
}
