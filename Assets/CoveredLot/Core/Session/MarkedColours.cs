using System;
using System.Collections.Generic;
using PuzzleCore;

namespace CoveredLot.Core.Session
{
    /// <summary>
    /// The colours a player has marked on one cover with the pencil (CoveredLot.md, "Pencil marks"; P12 item 4): the
    /// candidates the player keeps for it, none at first. Marks are free and belong to the attempt, so a retry, which
    /// starts a new session, clears them (Q42).
    /// </summary>
    public readonly struct MarkedColours : IEquatable<MarkedColours>
    {
        /// <summary>One bit for each colour id, bit n for colour n (1 to 15).</summary>
        private readonly ushort _bits;

        private MarkedColours(ushort bits) => _bits = bits;

        /// <summary>No colour marked.</summary>
        public static MarkedColours None => default;

        public bool IsEmpty => _bits == 0;

        /// <summary>The marks as the phone keeps them: one bit for each colour id, bit n for colour n.</summary>
        internal int Bits => _bits;

        /// <summary>The marked colours in ascending order of their ids.</summary>
        public ReadOnlyArray<ColourId> Colours
        {
            get
            {
                var colours = new List<ColourId>();
                for (byte value = ColourId.MinValue; value <= ColourId.MaxValue; value++)
                {
                    if ((_bits & BitOf(value)) != 0)
                    {
                        colours.Add(new ColourId(value));
                    }
                }

                return ReadOnlyArray.CopyOf(colours);
            }
        }

        public bool Contains(ColourId colour) => (_bits & BitOf(colour.Value)) != 0;

        /// <summary>The marks these bits stand for (<see cref="Bits"/>); None when one of them is no colour id's.</summary>
        internal static Option<MarkedColours> OfBits(long bits)
        {
            long colours = 0;
            for (byte value = ColourId.MinValue; value <= ColourId.MaxValue; value++)
            {
                colours |= (long)BitOf(value);
            }

            return (bits & ~colours) == 0 ? Option.Some(new MarkedColours((ushort)bits)) : Option.None<MarkedColours>();
        }

        /// <summary>The marks with the colour added, or taken out when it was marked.</summary>
        public MarkedColours Toggled(ColourId colour) => new((ushort)(_bits ^ BitOf(colour.Value)));

        public bool Equals(MarkedColours other) => _bits == other._bits;

        public override bool Equals(object? obj) => obj is MarkedColours other && Equals(other);

        public override int GetHashCode() => _bits;

        public static bool operator ==(MarkedColours left, MarkedColours right) => left.Equals(right);

        public static bool operator !=(MarkedColours left, MarkedColours right) => !left.Equals(right);

        private static int BitOf(byte value) => 1 << value;
    }
}
