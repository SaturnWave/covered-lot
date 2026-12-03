using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using PuzzleCore;
using PuzzleCore.Records;
using SharedClient.Analytics;

namespace CoveredLot.Core.Data
{
    /// <summary>
    /// The attempts started at each level, which the schema's attempt_index counts (1 for a level's first, per level) and
    /// which survive the app's restarts (P12 item 8). Kept by level id, as the pc-records name levels, in the ordinal order
    /// of the ids. Immutable.
    /// </summary>
    public sealed class AttemptCounts
    {
        private const string FormatLine = "covered-lot-greybox-attempts 1";

        /// <summary>The most attempts a level counts: far more than any player makes, and far from an int's end.</summary>
        public const int MostAttempts = 1_000_000;

        /// <summary>The most digits a count may have: <see cref="MostAttempts"/>'s.</summary>
        private const int MostCountDigits = 7;

        /// <summary>The attempts at each level started so far, by the level id's text; never changed once made.</summary>
        private readonly SortedDictionary<string, int> _started;

        private AttemptCounts(SortedDictionary<string, int> started) => _started = started;

        /// <summary>No attempt started yet.</summary>
        public static AttemptCounts None { get; } = new AttemptCounts(new SortedDictionary<string, int>(StringComparer.Ordinal));

        /// <summary>The attempts at <paramref name="level"/> started so far: 0 before the first.</summary>
        public int StartedAt(LevelId level) => _started.TryGetValue(level.Value, out int count) ? count : 0;

        /// <summary>The counts with one more attempt at <paramref name="level"/>, and that attempt's index; at most <see cref="MostAttempts"/>.</summary>
        public AttemptCounts WithOneMore(LevelId level, out AttemptIndex index)
        {
            if (level == default)
            {
                throw new ArgumentException("An attempt is at a level with an id.", nameof(level));
            }

            int count = Math.Min(MostAttempts, StartedAt(level) + 1);
            index = new AttemptIndex(count);
            return new AttemptCounts(new SortedDictionary<string, int>(_started, StringComparer.Ordinal) { [level.Value] = count });
        }

        /// <summary>
        /// The counts as text: the format line "covered-lot-greybox-attempts 1", then one line per level in the ordinal order
        /// of its id, such as "greybox-jam-1-a-0012 3", each ending with LF.
        /// </summary>
        public string ToText()
        {
            var text = new StringBuilder(FormatLine).Append('\n');
            foreach (KeyValuePair<string, int> level in _started)
            {
                text.Append(level.Key).Append(' ').Append(level.Value.ToString(CultureInfo.InvariantCulture)).Append('\n');
            }

            return text.ToString();
        }

        /// <summary>
        /// The counts the text holds; None for anything but the form <see cref="ToText"/> writes: levels out of the ordinal
        /// order of their ids or twice, a count of 0 or over <see cref="MostAttempts"/>, a leading zero or a sign included.
        /// </summary>
        public static Option<AttemptCounts> Read(string text)
        {
            // Lines each ending with LF split into one more part than there are lines, the last of them empty.
            string[] lines = text.Split('\n');
            if (lines.Length < 2 || lines[0] != FormatLine || lines[lines.Length - 1].Length != 0)
            {
                return Option.None<AttemptCounts>();
            }

            var started = new SortedDictionary<string, int>(StringComparer.Ordinal);
            for (int index = 1; index < lines.Length - 1; index++)
            {
                string[] words = lines[index].Split(' ');
                bool isInOrder = index == 1 || string.CompareOrdinal(lines[index - 1].Split(' ')[0], words[0]) < 0;
                if (!(words.Length == 2 && isInOrder && LevelId.Parse(words[0]).HasValue && CountOf(words[1]).TryGet(out int count)))
                {
                    return Option.None<AttemptCounts>();
                }

                started.Add(words[0], count);
            }

            return Option.Some(new AttemptCounts(started));
        }

        /// <summary>A count of at least 1, as plain digits with no leading zero; None otherwise.</summary>
        private static Option<int> CountOf(string digits)
        {
            bool isPlain = digits.Length > 0 && digits.Length <= MostCountDigits && digits[0] != '0';
            foreach (char digit in digits)
            {
                isPlain &= digit >= '0' && digit <= '9';
            }

            return isPlain && int.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out int count) && count <= MostAttempts
                ? Option.Some(count)
                : Option.None<int>();
        }
    }
}
