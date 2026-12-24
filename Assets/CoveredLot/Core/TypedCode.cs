using System.Text;

namespace CoveredLot.Core
{
    /// <summary>
    /// How a short code a player types or pastes is read, before any kind of code is looked for in it: a tester's
    /// (<see cref="Testing.TesterCode"/>), the owner's (<see cref="Testing.OwnerCode"/>), a friend duel's
    /// (<see cref="Online.FriendCode"/>) and a player's own (<see cref="Accounts.PlayerCode"/>).
    /// </summary>
    internal static class TypedCode
    {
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
    }
}
