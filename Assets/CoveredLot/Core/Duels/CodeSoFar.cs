using System;
using System.Collections.Generic;
using CoveredLot.Core.Online;
using PuzzleCore;

namespace CoveredLot.Core.Duels
{
    /// <summary>A friend's code as far as the player has typed it: up to <see cref="FriendCode.Length"/> of a code's characters. Immutable.</summary>
    public sealed class CodeSoFar
    {
        /// <summary>How the codes are printed, in two groups: how long a group is.</summary>
        internal const int GroupLength = 4;

        private CodeSoFar(string letters) => Letters = letters;

        /// <summary>Nothing typed yet.</summary>
        public static CodeSoFar Empty { get; } = new(string.Empty);

        /// <summary>The characters typed, in order.</summary>
        public string Letters { get; }

        /// <summary>The code, once its last character is typed; None before.</summary>
        public Option<FriendCode> Whole => FriendCode.Parse(Letters);

        /// <summary>This with the character after the others; as it is when it is whole, or no code holds the character.</summary>
        internal CodeSoFar With(char letter) =>
            Letters.Length < FriendCode.Length && FriendCode.Alphabet.Contains(letter, StringComparison.Ordinal) ? new CodeSoFar(Letters + letter) : this;

        /// <summary>This without its last character; as it is when nothing is typed.</summary>
        internal CodeSoFar WithoutTheLast() => Letters.Length == 0 ? this : new CodeSoFar(Letters.Substring(0, Letters.Length - 1));

        /// <summary>
        /// The code in a text the player copied, whole; None when it has none. The text is the code itself, in any letter case and
        /// with any spaces or dashes in it, or a message that names it: a word of eight of a code's characters, or its two groups
        /// of four one after the other. No English word is taken for one, since a code's characters have no vowel.
        /// </summary>
        internal static Option<CodeSoFar> In(string copied)
        {
            if (FriendCode.Typed(copied).TryGet(out FriendCode? itself))
            {
                return Option.Some(new CodeSoFar(itself.Text));
            }

            IReadOnlyList<string> words = WordsOf(copied);
            for (int at = 0; at < words.Count; at++)
            {
                bool startsAGroup = words[at].Length == GroupLength && at + 1 < words.Count;
                if (FriendCode.Typed(startsAGroup ? words[at] + words[at + 1] : words[at]).TryGet(out FriendCode? code))
                {
                    return Option.Some(new CodeSoFar(code.Text));
                }
            }

            return Option.None<CodeSoFar>();
        }

        /// <summary>The runs of letters and digits in a text.</summary>
        private static IReadOnlyList<string> WordsOf(string text)
        {
            var words = new List<string>();
            int start = 0;
            for (int at = 0; at <= text.Length; at++)
            {
                if (at < text.Length && char.IsLetterOrDigit(text[at]))
                {
                    continue;
                }

                if (at > start)
                {
                    words.Add(text.Substring(start, at - start));
                }

                start = at + 1;
            }

            return words;
        }
    }
}
