using System;
using System.Security.Cryptography;
using System.Text;
using CoveredLot.Core.Online;
using PuzzleCore;

namespace CoveredLot.Core.Accounts
{
    /// <summary>
    /// The short code of a player's account online (Q115), which SETTINGS shows them: a player who asks on the website that
    /// their data be deleted gives it, and the account is found by it. It is worked out from the account's id, so nothing is
    /// kept for it anywhere: whoever has the list of the accounts finds the one whose code it is, and the code tells nobody
    /// the id. It is two characters longer than a friend duel's, so that neither is taken for the other.
    /// </summary>
    public sealed class PlayerCode : IEquatable<PlayerCode>
    {
        /// <summary>A code's length: among a million accounts, two have the same one about once in 600 such millions.</summary>
        public const int Length = 10;

        /// <summary>How many characters stand together in the code as it is shown, in two groups.</summary>
        private const int GroupLength = 5;

        /// <summary>How many bytes of the id's hash the characters are drawn from.</summary>
        private const int BytesDrawnFrom = 8;

        private PlayerCode(string text) => Text = text;

        /// <summary>The code's ten characters (<see cref="CodeLetters.All"/>), as the phone keeps them.</summary>
        public string Text { get; }

        /// <summary>The code as the player reads it, in two groups.</summary>
        public string Shown => Text.Substring(0, GroupLength) + "-" + Text.Substring(GroupLength);

        /// <summary>
        /// The code of the account with this id: the first eight bytes of the SHA-256 of the id's UTF-8 bytes, read as one
        /// number, the first byte the greatest, whose lowest ten digits in the base of the characters, the lowest first, are
        /// the code.
        /// </summary>
        public static PlayerCode Of(string playerId)
        {
            ulong left = 0;
            using (SHA256 sha256 = SHA256.Create())
            {
                byte[] hash = sha256.ComputeHash(Encoding.UTF8.GetBytes(playerId));
                for (int index = 0; index < BytesDrawnFrom; index++)
                {
                    left = (left << 8) | hash[index];
                }
            }

            ulong letters = (ulong)CodeLetters.All.Length;
            var text = new StringBuilder(Length);
            for (int index = 0; index < Length; index++)
            {
                text.Append(CodeLetters.All[(int)(left % letters)]);
                left /= letters;
            }

            return new PlayerCode(text.ToString());
        }

        /// <summary>The code the text writes, as the phone keeps it; None unless it is ten characters of a code.</summary>
        public static Option<PlayerCode> Parse(string text) =>
            CodeLetters.Spell(text, Length) ? Option.Some(new PlayerCode(text)) : Option.None<PlayerCode>();

        /// <summary>
        /// The code a player wrote down or copied: in either case, with any spaces, dashes and invisible characters of
        /// formatted text taken out (<see cref="TypedCode"/>); None when what is left is no code.
        /// </summary>
        public static Option<PlayerCode> Typed(string typed) => Parse(TypedCode.Normalized(typed));

        public bool Equals(PlayerCode? other) => other is not null && string.Equals(Text, other.Text, StringComparison.Ordinal);

        public override bool Equals(object? obj) => Equals(obj as PlayerCode);

        public override int GetHashCode() => StringComparer.Ordinal.GetHashCode(Text);

        public override string ToString() => Shown;
    }
}
