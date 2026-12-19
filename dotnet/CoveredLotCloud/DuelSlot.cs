using System;
using System.Globalization;

namespace CoveredLotCloud
{
    /// <summary>
    /// A numbered slot of the duels' pool, from 0 up (docs/duel-server.md section 1): the place of one board, under its own
    /// key in the Private custom item of its two thousand (<see cref="DuelPoolItems"/>). The pool's count hands the slots
    /// out, each of its parts the numbers of its own residue: part p the slots p, p + 8, p + 16 and on (<see cref="Of"/>),
    /// so that two calls that write different parts never get the same slot.
    /// </summary>
    public readonly struct DuelSlot : IEquatable<DuelSlot>, IComparable<DuelSlot>
    {
        public DuelSlot(int number)
        {
            if (number < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(number), number, "A slot's number is 0 or more.");
            }

            Number = number;
        }

        public int Number { get; }

        /// <summary>The part of the pool's count that hands this slot out.</summary>
        public PartNumber Part => PartNumber.Of(Number % PartNumber.Count);

        /// <summary>The slot the part hands out after the given number of slots it has handed out already.</summary>
        public static DuelSlot Of(PartNumber part, int handedOut)
        {
            if (handedOut < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(handedOut), handedOut, "A part has handed out 0 slots or more.");
            }

            return new DuelSlot(checked((handedOut * PartNumber.Count) + part.Value));
        }

        public bool Equals(DuelSlot other) => Number == other.Number;

        public override bool Equals(object? obj) => obj is DuelSlot other && Equals(other);

        public override int GetHashCode() => Number;

        public int CompareTo(DuelSlot other) => Number.CompareTo(other.Number);

        /// <summary>The slot's number in invariant digits, as its key ends with it.</summary>
        public override string ToString() => Number.ToString(CultureInfo.InvariantCulture);

        public static bool operator ==(DuelSlot left, DuelSlot right) => left.Equals(right);

        public static bool operator !=(DuelSlot left, DuelSlot right) => !left.Equals(right);

        public static bool operator <(DuelSlot left, DuelSlot right) => left.CompareTo(right) < 0;

        public static bool operator <=(DuelSlot left, DuelSlot right) => left.CompareTo(right) <= 0;

        public static bool operator >(DuelSlot left, DuelSlot right) => left.CompareTo(right) > 0;

        public static bool operator >=(DuelSlot left, DuelSlot right) => left.CompareTo(right) >= 0;
    }
}
