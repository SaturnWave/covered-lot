using System.Collections.Generic;
using System.Runtime.CompilerServices;
using CoveredLot.Core.Languages;
using PuzzleCore;

namespace CoveredLot.Core
{
    /// <summary>
    /// How the copy speaks more than one language (Q117, docs/localisation.md). Every text a player can meet is a property
    /// without parameters that says its English here, and its own name is the key by which a language's table has it
    /// (<see cref="WordTable"/>): a line, lines that a design breaks by hand with a line feed between them, a pattern with
    /// places for what the game puts in, or a text whose words go by a count or by a colour. No text is put together from
    /// parts of a sentence, as those stand in another order in another language. What stays a constant is not translated: the
    /// game's name, names and licences in the credits, glyphs, and the lines only testers or development builds see.
    /// </summary>
    public static partial class Copy
    {
        private static IWords _words = EnglishWords.Instance;

        /// <summary>The language the game speaks now.</summary>
        public static Language Language => _words.Language;

        /// <summary>Has the copy speak these words from now on. What a screen has printed stays as it is: the caller has them printed anew.</summary>
        public static void Speak(IWords words) => _words = words;

        private static string Say(string english, [CallerMemberName] string key = "") => _words.TextOf(key, english);

        /// <summary>A text that stands on several lines, broken by hand where the English has its line feeds.</summary>
        private static ReadOnlyArray<string> SayLines(string english, [CallerMemberName] string key = "") => LinesOf(_words.TextOf(key, english));

        private static CountedText SayCounted(string one, string other, [CallerMemberName] string key = "") => CountedText.Of(_words, key, one, other);

        /// <summary>What ends the number of a place, which goes by the number: "1ST", "2ND", "3RD" and "4TH" in English.</summary>
        private static OrdinalText SayOrdinal(string first, string second, string third, string other, [CallerMemberName] string key = "") =>
            OrdinalText.Of(_words, key, first, second, third, other);

        /// <summary>A sentence about a colour, whose name stands at {colour} in the English.</summary>
        private static ColouredText SayOfColour(string english, [CallerMemberName] string key = "") => ColouredText.Of(_words, key, english);

        private static ColouredCountedText SayCountedOfColour(string one, string other, [CallerMemberName] string key = "") =>
            ColouredCountedText.Of(_words, key, one, other);

        /// <summary>A pattern with the parts in its places: "Level {0} of {1}".</summary>
        private static string Filled(string pattern, params string[] parts) => Pattern.Fill(pattern, parts);

        /// <summary>The lines of a text, one for each of its line feeds and one more.</summary>
        private static ReadOnlyArray<string> LinesOf(string text) => ReadOnlyArray.CopyOf((IEnumerable<string>)text.Split('\n'));
    }
}
