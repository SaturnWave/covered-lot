using System;
using System.Globalization;

namespace CoveredLot.Core.Online
{
    /// <summary>
    /// A place in a league group's standings, from 1 for the most points (<see cref="LeagueRules.PlacesOf"/>), or on the
    /// duels' rating board, from 1 for the highest rating (<see cref="DuelRules.PlacesOf"/>). A type of its own, so that a
    /// place cannot take the place of points, of a rating or of a count of players. default(LeaguePlace) is no place:
    /// <see cref="LeagueRules.BandOf"/> refuses it.
    /// </summary>
    public readonly struct LeaguePlace : IEquatable<LeaguePlace>
    {
        public LeaguePlace(int value)
        {
            if (value < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(value), "A place counts from 1.");
            }

            Value = value;
        }

        public int Value { get; }

        public bool Equals(LeaguePlace other) => Value == other.Value;

        public override bool Equals(object? obj) => obj is LeaguePlace other && Equals(other);

        public override int GetHashCode() => Value;

        public static bool operator ==(LeaguePlace left, LeaguePlace right) => left.Equals(right);

        public static bool operator !=(LeaguePlace left, LeaguePlace right) => !left.Equals(right);

        /// <summary>The place in invariant digits, as test messages and logs show them.</summary>
        public override string ToString() => Value.ToString(CultureInfo.InvariantCulture);
    }
}
