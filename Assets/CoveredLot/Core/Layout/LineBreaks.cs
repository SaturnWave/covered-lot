using System;
using System.Collections.Generic;
using PuzzleCore;

namespace CoveredLot.Core.Layout
{
    /// <summary>
    /// Where a paragraph's lines break, as the design's browser breaks the text it sets with <c>text-wrap: pretty</c> (the
    /// prototype's rules, ticket, fail card and mark sheet). Each line first takes as many words as fit. When that leaves
    /// a single word on the last line, and the word is no wider than a third of the line, the words of the last four lines
    /// are broken again: the last line then holds two words or more, every line fits, and the lines before the last are as
    /// even as can be, the sum of the squares of the room each leaves being the least (the earliest breaks win a tie).
    /// Checked against Chrome on the design's paragraphs at every width from 100 to 320 units (CoveredLot.Core.Tests,
    /// LineBreaksTests). A word wider than the line stands on a line of its own, wider than the line.
    /// </summary>
    public static class LineBreaks
    {
        /// <summary>How many lines, counted back from the last, are broken again to take a lone word off the last line.</summary>
        private const int LinesBrokenAgain = 4;

        /// <summary>A word on the last line counts as lone only when it is no wider than this share of the line.</summary>
        private const int LoneWordShare = 3;

        /// <summary>The index of the first word of each line after the first, in order; none for a paragraph of one line.</summary>
        public static ReadOnlyArray<int> Pretty(ILineWidths paragraph, TextWidth line)
        {
            List<int> breaks = Filled(paragraph, line);
            if (!EndsOnALoneWord(paragraph, line, breaks))
            {
                return ReadOnlyArray.CopyOf(breaks);
            }

            int kept = Math.Max(0, breaks.Count + 1 - LinesBrokenAgain);
            int first = kept == 0 ? 0 : breaks[kept - 1];
            Option<List<int>> even = Evened(paragraph, line, first);
            if (!even.TryGet(out List<int>? evened))
            {
                return ReadOnlyArray.CopyOf(breaks);
            }

            breaks.RemoveRange(kept, breaks.Count - kept);
            breaks.AddRange(evened);
            return ReadOnlyArray.CopyOf(breaks);
        }

        /// <summary>The breaks when each line takes as many words as fit, and always at least one.</summary>
        private static List<int> Filled(ILineWidths paragraph, TextWidth line)
        {
            var breaks = new List<int>();
            int start = 0;
            for (int word = 1; word < paragraph.WordCount; word++)
            {
                if (paragraph.RunWidth(start, word + 1 - start).SixtyFourths > line.SixtyFourths)
                {
                    breaks.Add(word);
                    start = word;
                }
            }

            return breaks;
        }

        private static bool EndsOnALoneWord(ILineWidths paragraph, TextWidth line, List<int> breaks)
        {
            if (breaks.Count == 0)
            {
                return false;
            }

            int last = breaks[breaks.Count - 1];
            return last == paragraph.WordCount - 1
                && (long)LoneWordShare * paragraph.RunWidth(last, 1).SixtyFourths <= line.SixtyFourths;
        }

        /// <summary>
        /// The breaks of the words from <paramref name="first"/> on that leave two words or more on the last line, fit every
        /// line and make the least sum of the squared room on the lines before the last; none when no such breaks exist.
        /// </summary>
        private static Option<List<int>> Evened(ILineWidths paragraph, TextWidth line, int first)
        {
            int count = paragraph.WordCount;
            var cost = new long?[count + 1];
            var next = new int[count + 1];
            for (int start = count - 1; start >= first; start--)
            {
                for (int end = start + 1; end <= count; end++)
                {
                    long width = paragraph.RunWidth(start, end - start).SixtyFourths;
                    if (width > line.SixtyFourths)
                    {
                        break;
                    }

                    long? candidate = Cost(line, width, end == count, end - start, cost[end]);
                    if (candidate.HasValue && (!cost[start].HasValue || candidate.Value < cost[start]!.Value))
                    {
                        cost[start] = candidate;
                        next[start] = end;
                    }
                }
            }

            if (!cost[first].HasValue)
            {
                return Option.None<List<int>>();
            }

            var breaks = new List<int>();
            for (int at = next[first]; at < count; at = next[at])
            {
                breaks.Add(at);
            }

            return Option.Some(breaks);
        }

        /// <summary>
        /// The cost of a line this wide followed by the best of the words after it (<paramref name="after"/>, none when they
        /// cannot be broken): nothing for a last line of two words or more, which is all it asks; otherwise the square of the
        /// room the line leaves. None when the line cannot be a part of the breaks.
        /// </summary>
        private static long? Cost(TextWidth line, long width, bool last, int wordsOnLine, long? after)
        {
            if (last)
            {
                return wordsOnLine >= 2 ? 0L : (long?)null;
            }

            if (!after.HasValue)
            {
                return null;
            }

            long room = line.SixtyFourths - width;
            return (room * room) + after.Value;
        }
    }
}
