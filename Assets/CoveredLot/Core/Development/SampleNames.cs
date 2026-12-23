using System;
using CoveredLot.Core.Leagues;
using CoveredLot.Core.Online;
using PuzzleCore;

namespace CoveredLot.Core.Development
{
    /// <summary>The names of the samples' players, found among the words the game makes every name of.</summary>
    internal static class SampleNames
    {
        /// <summary>The player whose name the game shows as these two words: "Quiet Marten".</summary>
        internal static LeagueName Of(string words)
        {
            int gap = words.IndexOf(' ', StringComparison.Ordinal);
            return new LeagueName(PlaceIn(NameWords.First, words.Substring(0, gap)), PlaceIn(NameWords.Second, words.Substring(gap + 1)));
        }

        private static int PlaceIn(ReadOnlyArray<string> list, string word)
        {
            for (int index = 0; index < list.Count; index++)
            {
                if (string.Equals(list[index], word, StringComparison.Ordinal))
                {
                    return index;
                }
            }

            throw new InvalidOperationException("The game's names have no word " + word + ".");
        }
    }
}
