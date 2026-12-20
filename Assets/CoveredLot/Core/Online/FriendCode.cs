using System;
using PuzzleCore;

namespace CoveredLot.Core.Online
{
    /// <summary>
    /// A friend duel's code (Q196, docs/duel-server.md section 5): eight characters of <see cref="Alphabet"/>, which the
    /// duel's first player sends a friend, who types them in to play second. It is good for one friend and 7 days. The module
    /// draws it at random and finds the duel by it; nothing in it says who plays.
    /// </summary>
    public sealed class FriendCode : IEquatable<FriendCode>
    {
        /// <summary>
        /// The characters of a code: digits and capital letters, without 0, 1, I, L and O, which readers confuse, and without
        /// the other vowels, A, E and U, so that no code spells a word.
        /// </summary>
        public const string Alphabet = "23456789BCDFGHJKMNPQRSTVWXYZ";

        /// <summary>A code's length.</summary>
        public const int Length = 8;

        private FriendCode(string text) => Text = text;

        /// <summary>The code's eight characters, as the answers and the server's items write them.</summary>
        public string Text { get; }

        /// <summary>The code the text writes, as it stands; None unless it is eight characters of the alphabet.</summary>
        public static Option<FriendCode> Parse(string text) => IsCode(text) ? Option.Some(new FriendCode(text)) : Option.None<FriendCode>();

        /// <summary>
        /// The code a player typed or pasted: in either case, with any spaces, dashes and invisible characters of formatted
        /// text taken out (<see cref="TypedCode"/>); None when what is left is no code.
        /// </summary>
        public static Option<FriendCode> Typed(string typed) => Parse(TypedCode.Normalized(typed));

        public bool Equals(FriendCode? other) => other is not null && string.Equals(Text, other.Text, StringComparison.Ordinal);

        public override bool Equals(object? obj) => Equals(obj as FriendCode);

        public override int GetHashCode() => StringComparer.Ordinal.GetHashCode(Text);

        public override string ToString() => Text;

        private static bool IsCode(string text)
        {
            if (text.Length != Length)
            {
                return false;
            }

            foreach (char character in text)
            {
                if (Alphabet.IndexOf(character, StringComparison.Ordinal) < 0)
                {
                    return false;
                }
            }

            return true;
        }
    }
}
