using System;
using System.Globalization;
using CoveredLot.Core.Session;

namespace CoveredLot.Core.Online
{
    /// <summary>
    /// League points (Q184): a day's, by the star rule, or a league period's, its best days' added up
    /// (<see cref="LeagueRules.TotalOf"/>). A type of its own, so that points cannot take the place of a place, a count of
    /// days or any other number. default(LeaguePoints) is none.
    /// </summary>
    public readonly struct LeaguePoints : IEquatable<LeaguePoints>
    {
        public LeaguePoints(int value)
        {
            if (value < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(value), "League points are never below zero.");
            }

            Value = value;
        }

        public int Value { get; }

        /// <summary>
        /// A day's points by its counted result (Q184): a win scores its stars (<see cref="Stars.For"/>), 3 at par, 2 at
        /// par + 1 and 1 for any other win; a fail or a concession scores none, as a day not played does.
        /// </summary>
        public static LeaguePoints Of(DailyResult result) =>
            result.End == DailyEnd.Won ? new LeaguePoints((int)Stars.For(result.Peak, result.Par)) : default;

        public bool Equals(LeaguePoints other) => Value == other.Value;

        public override bool Equals(object? obj) => obj is LeaguePoints other && Equals(other);

        public override int GetHashCode() => Value;

        public static bool operator ==(LeaguePoints left, LeaguePoints right) => left.Equals(right);

        public static bool operator !=(LeaguePoints left, LeaguePoints right) => !left.Equals(right);

        /// <summary>The points in invariant digits, as test messages and logs show them.</summary>
        public override string ToString() => Value.ToString(CultureInfo.InvariantCulture);
    }
}
