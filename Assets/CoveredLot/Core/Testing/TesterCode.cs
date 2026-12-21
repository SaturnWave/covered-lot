using System;
using System.Collections.Generic;
using System.Text;
using CoveredLot.Core.Catalogue;
using PuzzleCore;

namespace CoveredLot.Core.Testing
{
    /// <summary>
    /// A tester's code (P12, Q88): the short code each invitation carries, which the tester types at first launch. It is the
    /// tester's pseudonymous id in the data, and it picks the tester's form, so a reinstall with the same code brings the
    /// same form back. Six characters of <see cref="Alphabet"/>: five drawn at random and a check character, which catches
    /// any one wrong character and any two neighbours swapped, as the alphabet's size, 31, is prime. The form is the parity
    /// of the first character's place in the alphabet, which testers cannot see, since the notice does not describe the
    /// forms. Codes are handed out with the forms alternating.
    /// </summary>
    public sealed class TesterCode : IEquatable<TesterCode>
    {
        /// <summary>The characters of a code: digits and capital letters, without 0, 1, I, L and O, which readers confuse.</summary>
        public const string Alphabet = "23456789ABCDEFGHJKMNPQRSTUVWXYZ";

        /// <summary>A code's length, its check character included.</summary>
        public const int Length = 6;

        private TesterCode(string text) => Text = text;

        /// <summary>The code in capitals, as it is written down and logged.</summary>
        public string Text { get; }

        /// <summary>The form the code picks: A when its first character's place in the alphabet is even, B when it is odd.</summary>
        public TestForm Form => PlaceOf(Text[0]) % 2 == 0 ? TestForm.A : TestForm.B;

        /// <summary>
        /// The code a tester typed or pasted, in capitals, with the spaces, dashes and invisible characters of formatted text
        /// taken out; None unless that is six characters of the alphabet whose last is the check character of the five before it.
        /// </summary>
        public static Option<TesterCode> Parse(string typed)
        {
            string text = Normalized(typed);
            bool isWellFormed = text.Length == Length
                && IsOfTheAlphabet(text)
                && text[Length - 1] == CheckCharacterOf(text.Substring(0, Length - 1));
            return isWellFormed ? Option.Some(new TesterCode(text)) : Option.None<TesterCode>();
        }

        /// <summary>
        /// A new code from five places in the alphabet, each from 0 to 30, and their check character: the code a release
        /// build of the closed test makes for a new install, where no invitation hands one out (Q200). The first place picks
        /// the form, as in any code.
        /// </summary>
        public static TesterCode Made(IReadOnlyList<int> places)
        {
            if (places.Count != Length - 1)
            {
                throw new ArgumentException("A code is made from five places in the alphabet.", nameof(places));
            }

            var payload = new StringBuilder(Length);
            foreach (int place in places)
            {
                if (place < 0 || place >= Alphabet.Length)
                {
                    throw new ArgumentOutOfRangeException(nameof(places), "A place in the alphabet is from 0 to 30.");
                }

                payload.Append(Alphabet[place]);
            }

            string text = payload.ToString();
            return new TesterCode(text + CheckCharacterOf(text));
        }

        /// <summary>
        /// The check character of a code's first five characters: the alphabet's character at the sum of each one's place in
        /// the alphabet times its position (1 to 5), modulo 31. The payload must be five characters of the alphabet.
        /// </summary>
        public static char CheckCharacterOf(string payload)
        {
            if (payload.Length != Length - 1 || !IsOfTheAlphabet(payload))
            {
                throw new ArgumentException("A code's payload is five characters of the alphabet.", nameof(payload));
            }

            int sum = 0;
            for (int position = 0; position < payload.Length; position++)
            {
                sum += (position + 1) * PlaceOf(payload[position]);
            }

            return Alphabet[sum % Alphabet.Length];
        }

        /// <summary>
        /// The typed text in capitals (the invariant culture's, so no culture's dotted I applies), without the characters a
        /// code copied from an invitation may carry around or inside it: white space of any kind (no-break spaces, tabs and
        /// line ends too), dashes and the invisible characters of formatted text.
        /// </summary>
        internal static string Normalized(string typed)
        {
            var text = new StringBuilder(typed.Length);
            foreach (char character in typed.ToUpperInvariant())
            {
                if (!char.IsWhiteSpace(character) && !IsDashOrInvisible(character))
                {
                    text.Append(character);
                }
            }

            return text.ToString();
        }

        /// <summary>
        /// The hyphen-minus, the hyphens (U+2010, and the no-break U+2011), the figure, en and em dashes and the horizontal
        /// bar (U+2012 to U+2015), the minus sign (U+2212); the soft hyphen (U+00AD), the zero-width space, non-joiner and
        /// joiner, the left-to-right and right-to-left marks (U+200B to U+200F), the word joiner (U+2060) and the byte-order
        /// mark (U+FEFF).
        /// </summary>
        private static bool IsDashOrInvisible(char character) => character switch
        {
            '-' or '\u2010' or '\u2011' or '\u2012' or '\u2013' or '\u2014' or '\u2015' or '\u2212' => true,
            '\u00AD' or '\u200B' or '\u200C' or '\u200D' or '\u200E' or '\u200F' or '\u2060' or '\uFEFF' => true,
            _ => false,
        };

        public bool Equals(TesterCode? other) => other is not null && string.Equals(Text, other.Text, StringComparison.Ordinal);

        public override bool Equals(object? obj) => Equals(obj as TesterCode);

        public override int GetHashCode() => StringComparer.Ordinal.GetHashCode(Text);

        public override string ToString() => Text;

        private static bool IsOfTheAlphabet(string text)
        {
            foreach (char character in text)
            {
                if (PlaceOf(character) < 0)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>The character's place in the alphabet, from 0; -1 for a character outside it.</summary>
        private static int PlaceOf(char character) => Alphabet.IndexOf(character, StringComparison.Ordinal);
    }
}
