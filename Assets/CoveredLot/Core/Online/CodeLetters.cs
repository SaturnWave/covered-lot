using System;

namespace CoveredLot.Core.Online
{
    /// <summary>
    /// What the game's short codes are spelt in: a friend duel's (<see cref="FriendCode"/>) and a player's own
    /// (<see cref="Accounts.PlayerCode"/>).
    /// </summary>
    internal static class CodeLetters
    {
        /// <summary>
        /// Digits and capital letters, without 0, 1, I, L and O, which readers confuse, and without the other vowels, A, E and
        /// U, so that no code spells a word.
        /// </summary>
        internal const string All = "23456789BCDFGHJKMNPQRSTVWXYZ";

        /// <summary>Whether the text is a code of the length: as many of these characters, and nothing else.</summary>
        internal static bool Spell(string text, int length)
        {
            if (text.Length != length)
            {
                return false;
            }

            foreach (char character in text)
            {
                if (All.IndexOf(character, StringComparison.Ordinal) < 0)
                {
                    return false;
                }
            }

            return true;
        }
    }
}
