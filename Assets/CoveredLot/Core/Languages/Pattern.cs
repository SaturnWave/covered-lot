using System.Collections.Generic;
using System.Linq;
using System.Text;
using PuzzleCore;

namespace CoveredLot.Core.Languages
{
    /// <summary>
    /// A text with places for what the game puts in: "Level {0} of {1}". The places go by their numbers, so that a language can
    /// have them in an order of its own, and a place is one digit.
    /// </summary>
    internal static class Pattern
    {
        private const int PlaceLength = 3;

        /// <summary>The text with each part in its place: "Level 12 of 91".</summary>
        internal static string Fill(string pattern, IReadOnlyList<string> parts)
        {
            var text = new StringBuilder(pattern.Length);
            int index = 0;
            while (index < pattern.Length)
            {
                if (PlaceAt(pattern, index).TryGet(out int place))
                {
                    text.Append(parts[place]);
                    index += PlaceLength;
                }
                else
                {
                    text.Append(pattern[index]);
                    index++;
                }
            }

            return text.ToString();
        }

        /// <summary>The numbers of the pattern's places, in ascending order, each once.</summary>
        internal static ReadOnlyArray<int> PlacesIn(string pattern)
        {
            var places = new List<int>();
            for (int index = 0; index < pattern.Length; index++)
            {
                if (PlaceAt(pattern, index).TryGet(out int place) && !places.Contains(place))
                {
                    places.Add(place);
                }
            }

            return ReadOnlyArray.CopyOf(places.OrderBy(place => place));
        }

        private static Option<int> PlaceAt(string pattern, int index) =>
            index + PlaceLength <= pattern.Length && pattern[index] == '{' && pattern[index + 1] is >= '0' and <= '9' && pattern[index + 2] == '}'
                ? Option.Some(pattern[index + 1] - '0')
                : Option.None<int>();
    }
}
