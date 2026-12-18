using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using PuzzleCore;

namespace CoveredLotCloud
{
    /// <summary>
    /// Which part of a count kept in parts (Q185): 0 to 7. A day's figures and a league period's join count are each kept
    /// in eight stored values, so that a rush of calls seldom writes one value at once. Eight comes from Q185's model of a
    /// rush calibrated on piece 3's bots: when 50 first openings come at once, a call writes within about 4 or 5 of its
    /// tries, where one stored value would need 6 to 16 seconds of writes in a row.
    /// </summary>
    public readonly struct PartNumber : IEquatable<PartNumber>
    {
        /// <summary>How many parts a count is kept in.</summary>
        public const int Count = 8;

        private PartNumber(int value) => Value = value;

        /// <summary>The part's number, from 0 up to <see cref="Count"/>, which it never reaches.</summary>
        public int Value { get; }

        /// <summary>Every part, in the order of their numbers.</summary>
        public static IReadOnlyList<PartNumber> All { get; } = Enumerable.Range(0, Count).Select(value => new PartNumber(value)).ToArray();

        /// <summary>The part of the number. Throws when the number is not one of a part.</summary>
        public static PartNumber Of(int value) =>
            value >= 0 && value < Count
                ? new PartNumber(value)
                : throw new ArgumentOutOfRangeException(nameof(value), value, "A count kept in parts has parts 0 to 7.");

        /// <summary>The part a key's text names: one digit of a part, as <see cref="ToString"/> writes it; None for any other text.</summary>
        public static Option<PartNumber> Parse(string text) =>
            text.Length == 1 && text[0] >= '0' && text[0] - '0' < Count
                ? Option.Some(new PartNumber(text[0] - '0'))
                : Option.None<PartNumber>();

        /// <summary>The part the given number of steps after this one, going round after the last part.</summary>
        public PartNumber Plus(int steps) => new((((Value + steps) % Count) + Count) % Count);

        public bool Equals(PartNumber other) => Value == other.Value;

        public override bool Equals(object? obj) => obj is PartNumber other && Equals(other);

        public override int GetHashCode() => Value;

        /// <summary>The part's number in invariant digits, as the part's key ends with it.</summary>
        public override string ToString() => Value.ToString(CultureInfo.InvariantCulture);

        public static bool operator ==(PartNumber left, PartNumber right) => left.Equals(right);

        public static bool operator !=(PartNumber left, PartNumber right) => !left.Equals(right);
    }
}
