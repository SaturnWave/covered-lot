using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using PuzzleCore;

namespace CoveredLotCloud
{
    /// <summary>
    /// Which of a day's figures' parts (Q185): 0 to 7. Eight comes from Q185's model of a rush calibrated on piece 3's bots:
    /// when 50 first openings come at once, a call writes within about 4 or 5 of its tries, where one stored value would
    /// need 6 to 16 seconds of writes in a row.
    /// </summary>
    public readonly struct FiguresPartNumber : IEquatable<FiguresPartNumber>
    {
        /// <summary>How many parts a day's figures are kept in.</summary>
        public const int Count = 8;

        private FiguresPartNumber(int value) => Value = value;

        /// <summary>The part's number, from 0 up to <see cref="Count"/>, which it never reaches.</summary>
        public int Value { get; }

        /// <summary>Every part, in the order of their numbers.</summary>
        public static IReadOnlyList<FiguresPartNumber> All { get; } = Enumerable.Range(0, Count).Select(value => new FiguresPartNumber(value)).ToArray();

        /// <summary>The part of the number. Throws when the number is not one of a part.</summary>
        public static FiguresPartNumber Of(int value) =>
            value >= 0 && value < Count
                ? new FiguresPartNumber(value)
                : throw new ArgumentOutOfRangeException(nameof(value), value, "A day's figures have parts 0 to 7.");

        /// <summary>The part a key's text names: one digit of a part, as <see cref="ToString"/> writes it; None for any other text.</summary>
        public static Option<FiguresPartNumber> Parse(string text) =>
            text.Length == 1 && text[0] >= '0' && text[0] - '0' < Count
                ? Option.Some(new FiguresPartNumber(text[0] - '0'))
                : Option.None<FiguresPartNumber>();

        /// <summary>The part the given number of steps after this one, going round after the last part.</summary>
        public FiguresPartNumber Plus(int steps) => new((((Value + steps) % Count) + Count) % Count);

        public bool Equals(FiguresPartNumber other) => Value == other.Value;

        public override bool Equals(object? obj) => obj is FiguresPartNumber other && Equals(other);

        public override int GetHashCode() => Value;

        /// <summary>The part's number in invariant digits, as the part's key ends with it.</summary>
        public override string ToString() => Value.ToString(CultureInfo.InvariantCulture);

        public static bool operator ==(FiguresPartNumber left, FiguresPartNumber right) => left.Equals(right);

        public static bool operator !=(FiguresPartNumber left, FiguresPartNumber right) => !left.Equals(right);
    }
}
