using System;
using PuzzleCore;

namespace CoveredLot.Core.Online
{
    /// <summary>
    /// A duel's id (docs/duel-server.md section 1): 32 lowercase hexadecimal digits, which the module draws at random when
    /// it opens the duel, so that two duels never share an item. The duel's item, its level's pack
    /// (<see cref="DuelLevel"/>) and every answer about the duel carry it; nothing in it says who plays the duel.
    /// </summary>
    public sealed class DuelId : IEquatable<DuelId>
    {
        /// <summary>How many hexadecimal digits an id has.</summary>
        public const int Length = 32;

        /// <summary>How many of the leading digits the hash code takes: seven, four bits each, which an int holds.</summary>
        private const int HashedDigits = 7;

        private DuelId(string hex) => Hex = hex;

        /// <summary>The id's 32 digits, each 0-9 or a-f.</summary>
        public string Hex { get; }

        /// <summary>The id the text writes; None unless it is 32 digits, each 0-9 or a-f.</summary>
        public static Option<DuelId> Parse(string text) => IsId(text) ? Option.Some(new DuelId(text)) : Option.None<DuelId>();

        public bool Equals(DuelId? other) => other != null && string.Equals(Hex, other.Hex, StringComparison.Ordinal);

        public override bool Equals(object? obj) => obj is DuelId other && Equals(other);

        /// <summary>The value of the leading digits: an id's digits are drawn at random, so these spread the ids alone.</summary>
        public override int GetHashCode()
        {
            int hash = 0;
            for (int index = 0; index < HashedDigits; index++)
            {
                hash = (hash << 4) | ValueOf(Hex[index]);
            }

            return hash;
        }

        /// <summary>The id's digits, as logs and test messages show it.</summary>
        public override string ToString() => Hex;

        private static bool IsId(string text)
        {
            if (text.Length != Length)
            {
                return false;
            }

            for (int index = 0; index < text.Length; index++)
            {
                char digit = text[index];
                if (!((digit >= '0' && digit <= '9') || (digit >= 'a' && digit <= 'f')))
                {
                    return false;
                }
            }

            return true;
        }

        private static int ValueOf(char digit) => digit <= '9' ? digit - '0' : digit - 'a' + 10;
    }
}
