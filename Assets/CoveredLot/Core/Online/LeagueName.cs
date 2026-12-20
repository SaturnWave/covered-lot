using System;
using System.Globalization;

namespace CoveredLot.Core.Online
{
    /// <summary>
    /// A player's name in the league and the duels (Q101, docs/league-server.md, docs/duel-server.md): two numbers, each the
    /// place of a word in a list that comes with the user's screens, so that no name is text a player typed and nothing needs
    /// a filter. The phone shows each list's word at the number modulo the list's length, in the player's language (Q117);
    /// until the lists come, the tests show the numbers. The module draws a player's name at their first join or duel and
    /// keeps it in their league record.
    /// </summary>
    public readonly struct LeagueName : IEquatable<LeagueName>
    {
        /// <summary>How many values each number can take: from 0 up to this, which it never reaches.</summary>
        public const int NumberCount = 1 << 16;

        public LeagueName(int first, int second)
        {
            First = InRange(first, nameof(first));
            Second = InRange(second, nameof(second));
        }

        /// <summary>The first word's number.</summary>
        public int First { get; }

        /// <summary>The second word's number.</summary>
        public int Second { get; }

        public bool Equals(LeagueName other) => First == other.First && Second == other.Second;

        public override bool Equals(object? obj) => obj is LeagueName other && Equals(other);

        /// <summary>Both numbers in one: each takes 16 bits.</summary>
        public override int GetHashCode() => (First << 16) | Second;

        public static bool operator ==(LeagueName left, LeagueName right) => left.Equals(right);

        public static bool operator !=(LeagueName left, LeagueName right) => !left.Equals(right);

        /// <summary>The two numbers in invariant digits, as test messages and logs show them.</summary>
        public override string ToString() => First.ToString(CultureInfo.InvariantCulture) + " " + Second.ToString(CultureInfo.InvariantCulture);

        private static int InRange(int number, string name) =>
            number >= 0 && number < NumberCount ? number : throw new ArgumentOutOfRangeException(name, "A name's number is from 0 up to 65,536.");
    }
}
