using System;
using System.Collections.Generic;
using CoveredLotCloud;

namespace CoveredLot.Core.Tests.Support
{
    /// <summary>
    /// A spread of the writes of a count kept in parts that a test sets: each call's first part is the next of the parts
    /// given, the last of them once they run out; after a conflict a call moves to the next part in order; and no call
    /// waits. It records the number of conflicts each wait was asked for.
    /// </summary>
    internal sealed class ScriptedPartSpread : IPartSpread
    {
        private readonly Queue<PartNumber> _firstParts;
        private readonly List<int> _pauses = new();
        private PartNumber _last;

        public ScriptedPartSpread(PartNumber first, params PartNumber[] later)
        {
            _last = first;
            _firstParts = new Queue<PartNumber>(later);
        }

        /// <summary>The number of conflicts each wait followed, in the order the calls asked.</summary>
        public IReadOnlyList<int> Pauses => _pauses;

        public PartNumber FirstPart()
        {
            PartNumber first = _last;
            if (_firstParts.Count > 0)
            {
                _last = _firstParts.Dequeue();
            }

            return first;
        }

        public PartNumber PartAfter(PartNumber busy) => busy.Plus(1);

        public TimeSpan PauseAfter(int conflicts)
        {
            _pauses.Add(conflicts);
            return TimeSpan.Zero;
        }
    }
}
