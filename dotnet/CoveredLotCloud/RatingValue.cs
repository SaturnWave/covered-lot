using System;
using System.Globalization;

namespace CoveredLotCloud
{
    /// <summary>
    /// A duel rating's value on Glicko's scale, on which a new player starts at 1500 (<see cref="DuelRating"/>, Q194). A type
    /// of its own, so that the value cannot take the place of its deviation, which counts in the same points.
    /// </summary>
    public readonly struct RatingValue : IEquatable<RatingValue>
    {
        public RatingValue(double points)
        {
            if (!double.IsFinite(points))
            {
                throw new ArgumentOutOfRangeException(nameof(points), points, "A rating's value is a finite number.");
            }

            Points = points;
        }

        public double Points { get; }

        public bool Equals(RatingValue other) => Points.Equals(other.Points);

        public override bool Equals(object? obj) => obj is RatingValue other && Equals(other);

        public override int GetHashCode() => Points.GetHashCode();

        public static bool operator ==(RatingValue left, RatingValue right) => left.Equals(right);

        public static bool operator !=(RatingValue left, RatingValue right) => !left.Equals(right);

        /// <summary>The value in invariant digits, as test messages and logs show it.</summary>
        public override string ToString() => Points.ToString("R", CultureInfo.InvariantCulture);
    }
}
