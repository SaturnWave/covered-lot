using System;
using System.Globalization;

namespace CoveredLot.Core.Catalogue
{
    /// <summary>
    /// One part of a pack that is too large to load as a whole: 25 of its levels, which follow one another by their numbers.
    /// Part 0 holds Level 1 to 25 and part 1 Level 26 to 50; the last part holds what is left.
    /// </summary>
    public readonly struct PackPart : IEquatable<PackPart>
    {
        /// <summary>How many levels a part holds, the last one at most.</summary>
        public const int Levels = 25;

        public PackPart(int number)
        {
            if (number < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(number), number, "Parts are counted from 0.");
            }

            Number = number;
        }

        public int Number { get; }

        /// <summary>The part that holds the level.</summary>
        public static PackPart Of(LevelNumber level) => new((level.Value - 1) / Levels);

        /// <summary>The level's place among the levels of its part, from 0.</summary>
        public static int PlaceOf(LevelNumber level) => (level.Value - 1) % Levels;

        /// <summary>How many parts a pack of this many levels has.</summary>
        public static int CountFor(int levels) => (levels + Levels - 1) / Levels;

        public static bool operator ==(PackPart left, PackPart right) => left.Equals(right);

        public static bool operator !=(PackPart left, PackPart right) => !left.Equals(right);

        public bool Equals(PackPart other) => other.Number == Number;

        public override bool Equals(object? obj) => obj is PackPart other && Equals(other);

        public override int GetHashCode() => Number;

        /// <summary>The number as the part's files carry it, in two digits or more: "03".</summary>
        public override string ToString() => Number.ToString("00", CultureInfo.InvariantCulture);
    }
}
