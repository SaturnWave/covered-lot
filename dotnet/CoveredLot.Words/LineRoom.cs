using System.Linq;
using CoveredLot.Core.Development;
using CoveredLot.Core.Languages;

namespace CoveredLot.Words
{
    /// <summary>
    /// How long a line of a text may be: as long as the made-up longer language has it (<see cref="LongerWords"/>), with which
    /// the screens are tried. A sign of Japanese or Korean takes about the room of two letters, so their lines have half as many.
    /// </summary>
    public static class LineRoom
    {
        private const int LettersToAWideSign = 2;

        /// <summary>How many characters each line of the text may have in the language, with its spaces and its places.</summary>
        public static int For(Language language, SaidText text)
        {
            int letters = LongerWords.Instance.TextOf(text.Key, text.English).Split('\n').Max(line => line.Length);
            return language is Language.Japanese or Language.Korean ? (letters + LettersToAWideSign - 1) / LettersToAWideSign : letters;
        }
    }
}
