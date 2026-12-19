using System;
using System.Globalization;

namespace CoveredLotCloud
{
    /// <summary>
    /// A duel rating's deviation: how unsure its value is, in the value's points (<see cref="DuelRating"/>, Q194). High for a
    /// new player and for one long away, lower with each duel. A type of its own, so that it cannot take the place of the
    /// value. Always above zero; default(RatingDeviation) is none, which <see cref="Glicko2"/> refuses.
    /// </summary>
    public readonly struct RatingDeviation : IEquatable<RatingDeviation>
    {
        public RatingDeviation(double points)
        {
            if (!(double.IsFinite(points) && points > 0))
            {
                throw new ArgumentOutOfRangeException(nameof(points), points, "A rating's deviation is a finite number above zero.");
            }

            Points = points;
        }

        public double Points { get; }

        public bool Equals(RatingDeviation other) => Points.Equals(other.Points);

        public override bool Equals(object? obj) => obj is RatingDeviation other && Equals(other);

        public override int GetHashCode() => Points.GetHashCode();

        public static bool operator ==(RatingDeviation left, RatingDeviation right) => left.Equals(right);

        public static bool operator !=(RatingDeviation left, RatingDeviation right) => !left.Equals(right);

        /// <summary>The deviation in invariant digits, as test messages and logs show it.</summary>
        public override string ToString() => Points.ToString("R", CultureInfo.InvariantCulture);
    }
}
