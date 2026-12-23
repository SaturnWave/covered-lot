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

        /// <summary>What even breaks ask of the last line: two words, however short it is; or to be as long as the others.</summary>
        private enum LastLine
        {
            HoldsTwoWords,
            CountsAsTheOthers,
        }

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
            Option<List<int>> even = Evened(paragraph, line, first, LastLine.HoldsTwoWords);
            if (!even.TryGet(out List<int>? evened))
            {
                return ReadOnlyArray.CopyOf(breaks);
            }

            breaks.RemoveRange(kept, breaks.Count - kept);
            breaks.AddRange(evened);
            return ReadOnlyArray.CopyOf(breaks);
        }

        /// <summary>
        /// The same for a text the design sets with <c>text-wrap: balance</c>: every line fits, and all of them, the last one
        /// too, are as even as can be, the sum of the squares of the room each leaves being the least (the earliest breaks win
        /// a tie). Checked against the pictures of the design's pages for a friend's code (LineBreaksTests). With a word wider
        /// than the line, each line takes as many words as fit.
        /// </summary>
        public static ReadOnlyArray<int> Balanced(ILineWidths paragraph, TextWidth line)
        {
            List<int> breaks = Filled(paragraph, line);
            if (breaks.Count == 0)
            {
                return ReadOnlyArray.CopyOf(breaks);
            }

            return ReadOnlyArray.CopyOf(Evened(paragraph, line, 0, LastLine.CountsAsTheOthers).Or(breaks));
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
        /// The breaks of the words from <paramref name="first"/> on that fit every line and make the least sum of the squared
        /// room on the lines before the last, which holds two words or more, or on all of them; none when no such breaks exist.
        /// </summary>
        private static Option<List<int>> Evened(ILineWidths paragraph, TextWidth line, int first, LastLine lastLine)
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

                    long? candidate = end == count
                        ? CostOfTheLast(lastLine, line, width, end - start)
                        : SquaredRoom(line, width) + cost[end];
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

        /// <summary>What a last line this wide costs; none when it cannot be the last one.</summary>
        private static long? CostOfTheLast(LastLine rule, TextWidth line, long width, int words) => rule switch
        {
            LastLine.HoldsTwoWords => words >= 2 ? 0L : (long?)null,
            LastLine.CountsAsTheOthers => SquaredRoom(line, width),
            _ => throw new ArgumentOutOfRangeException(nameof(rule), "A last line is held to one of these rules."),
        };

        private static long SquaredRoom(TextWidth line, long width)
        {
            long room = line.SixtyFourths - width;
            return room * room;
        }
    }
}
