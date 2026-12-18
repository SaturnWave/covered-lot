using System;
using System.Collections.Generic;
using System.Linq;

namespace CoveredLotCloud
{
    /// <summary>
    /// A period's join count as read (Q188, Q189): its <see cref="PartNumber.Count"/> parts, each with the write lock it was
    /// read with, kept in the period's Private custom item (<see cref="LeagueItems.OfPeriod"/>) under the keys
    /// <c>part-0</c> to <c>part-7</c>, so that a rush of arrivals seldom writes one value at once (Q185's way). A part no
    /// call has written reads as zero with no lock, and its first write carries none: two calls that both write a part
    /// first count one arrival between them, and give two players one arrival number, which puts a player more in a
    /// group, as the note allows.
    /// </summary>
    public sealed class JoinParts
    {
        private const string KeyStart = "part-";

        private readonly IReadOnlyList<Stored<JoinPart>> _parts;

        /// <summary>The period's parts as read, in the order of their numbers. Throws when there is not one for each number.</summary>
        public JoinParts(IReadOnlyList<Stored<JoinPart>> parts)
        {
            if (parts.Count != PartNumber.Count)
            {
                throw new ArgumentException("A period's join count is kept in eight parts.", nameof(parts));
            }

            _parts = parts;
        }

        /// <summary>The keys of the parts in the period's item, in the order of their numbers.</summary>
        public static IReadOnlyList<string> Keys { get; } = PartNumber.All.Select(KeyOf).ToList();

        /// <summary>The part as read, with its write lock.</summary>
        public Stored<JoinPart> this[PartNumber part] => _parts[part.Value];

        /// <summary>The arrivals the parts counted, added up.</summary>
        public int Total => PartNumber.All.Sum(number => this[number].Value.Joined);

        /// <summary>
        /// Whether a call has written a part: false for a period that no player joined and the cleanup did not prepare, and
        /// for one whose join item the cleanup deleted.
        /// </summary>
        public bool IsWritten => PartNumber.All.Any(number => this[number].WriteLock is not null);

        public static string KeyOf(PartNumber part) => KeyStart + part.ToString();

        /// <summary>
        /// The arrival number of the call whose write of the part as changed went through: the parts added up, with the
        /// changed part in place of the one read, less one, so that a period's first arrival is number 0.
        /// </summary>
        public int ArrivalWith(PartNumber part, JoinPart changed) =>
            PartNumber.All.Sum(number => number == part ? changed.Joined : this[number].Value.Joined) - 1;
    }
}
