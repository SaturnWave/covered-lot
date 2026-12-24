using System;
using System.Linq;
using System.Text;
using CoveredLot.Core.Languages;

namespace CoveredLot.Core.Development
{
    /// <summary>
    /// A made-up language, which shows what of the screens' print does not fit before anybody is paid for a translation
    /// (docs/localisation.md): each line of a text is its English with accents on the vowels and more of them, longer by a
    /// third, and a short line by three letters, as a German or a French one mostly is; an abbreviation without a vowel gets
    /// one letter more. It counts and sets its numbers as German does.
    /// </summary>
    public sealed class LongerWords : IWords
    {
        /// <summary>A line grows by one letter for each three it has, but by this many at least, and by its own length at most.</summary>
        private const int LeastGrowth = 3;
        private const int LettersToALetterMore = 3;

        private const string Vowels = "AEIOUaeiou";
        private const string Accented = "\u00C4\u00C9\u00CF\u00D6\u00DC\u00E4\u00E9\u00EF\u00F6\u00FC";
        private const string AfterAnAbbreviation = "\u00C9";

        private LongerWords()
        {
        }

        public static LongerWords Instance { get; } = new();

        public Language Language => Language.German;

        public string TextOf(string key, string english) => string.Join("\n", english.Split('\n').Select(Longer));

        /// <summary>The line with every vowel accented and repeated as often as its growth needs: "LEVEL" becomes "L\u00C9EEV\u00C9EL", and "12K" "12K\u00C9".</summary>
        private static string Longer(string line)
        {
            int letters = line.Count(IsLetter);
            int vowels = line.Count(IsVowel);
            if (vowels == 0)
            {
                return letters == 0 ? line : line + AfterAnAbbreviation;
            }

            int growth = Math.Min(letters, Math.Max(LeastGrowth, (letters + LettersToALetterMore - 1) / LettersToALetterMore));
            var longer = new StringBuilder(line.Length + growth);
            int vowel = 0;
            foreach (char letter in line)
            {
                if (IsVowel(letter))
                {
                    longer.Append(Accented[Vowels.IndexOf(letter, StringComparison.Ordinal)]);
                    longer.Append(letter, Share(growth, vowel, vowels));
                    vowel++;
                }
                else
                {
                    longer.Append(letter);
                }
            }

            return longer.ToString();
        }

        /// <summary>How many of the letters a line grows by stand at its vowel of this number: as many at each, and one more at the first ones while they last.</summary>
        private static int Share(int growth, int vowel, int vowels) => (growth / vowels) + (vowel < growth % vowels ? 1 : 0);

        private static bool IsVowel(char letter) => Vowels.Contains(letter, StringComparison.Ordinal);

        private static bool IsLetter(char letter) => letter is (>= 'A' and <= 'Z') or (>= 'a' and <= 'z');
    }
}
