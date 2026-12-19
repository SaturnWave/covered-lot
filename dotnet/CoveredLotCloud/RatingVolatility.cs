using System;
using System.Globalization;

namespace CoveredLotCloud
{
    /// <summary>
    /// A duel rating's volatility: how much its value is expected to move, on Glicko-2's own scale (<see cref="DuelRating"/>).
    /// A type of its own, so that it cannot take the place of a deviation or a value. Always above zero;
    /// default(RatingVolatility) is none, which <see cref="Glicko2"/> refuses.
    /// </summary>
    public readonly struct RatingVolatility : IEquatable<RatingVolatility>
    {
        public RatingVolatility(double value)
        {
            if (!(double.IsFinite(value) && value > 0))
            {
                throw new ArgumentOutOfRangeException(nameof(value), value, "A rating's volatility is a finite number above zero.");
            }

            Value = value;
        }

        public double Value { get; }

        public bool Equals(RatingVolatility other) => Value.Equals(other.Value);

        public override bool Equals(object? obj) => obj is RatingVolatility other && Equals(other);

        public override int GetHashCode() => Value.GetHashCode();

        public static bool operator ==(RatingVolatility left, RatingVolatility right) => left.Equals(right);

        public static bool operator !=(RatingVolatility left, RatingVolatility right) => !left.Equals(right);

        /// <summary>The volatility in invariant digits, as test messages and logs show it.</summary>
        public override string ToString() => Value.ToString("R", CultureInfo.InvariantCulture);
    }
}
