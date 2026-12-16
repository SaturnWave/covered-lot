using PuzzleCore;
using PuzzleCore.Rules;

namespace CoveredLot.Core.Session
{
    /// <summary>
    /// The most bays in use at once in an attempt, the peak that earns the stars (design section 8.3): counted when a
    /// vehicle parks, before its set leaves. The engine parks a vehicle in the leftmost free bay, so a vehicle that parks in
    /// bay i, counted from 0, makes i + 1 bays in use. default(Peak), no bays, is the peak before any move. A type of its
    /// own, so that a peak cannot take the place of a par or of any other count of bays.
    /// </summary>
    public readonly struct Peak
    {
        public Peak(CapacityCount bays) => Bays = bays;

        /// <summary>The bays in use at the peak.</summary>
        public CapacityCount Bays { get; }

        /// <summary>
        /// The peak once these events have happened, from this one: each vehicle that exited parked in the bay its Exited
        /// event names, and every other kind of event leaves the peak as it is. The session folds in each move's events as it
        /// is played, and the Cloud Code module a replayed record's events (Q171), so the phone and the server count one
        /// peak; only a move makes an Exited event, so the two folds see the same exits. Every kind is named, so that a kind
        /// a later engine adds reaches the discard arm instead of passing unseen; the pin tests catch it at the next sync
        /// first.
        /// </summary>
        public Peak After(ReadOnlyArray<PuzzleEvent> events)
        {
            Peak after = this;
            foreach (PuzzleEvent item in events)
            {
                after = item switch
                {
                    PuzzleEvent.Exited exited => after.Including(exited.Slot),
                    PuzzleEvent.CoverLifted or PuzzleEvent.SetCleared or PuzzleEvent.SpareAdded or PuzzleEvent.Rewound
                        or PuzzleEvent.Won or PuzzleEvent.Failed => after,
                    var other => throw new UnknownEngineCaseException(other),
                };
            }

            return after;
        }

        /// <summary>The peak once a vehicle has parked in <paramref name="bay"/>: this one, or the bays then in use if they are more.</summary>
        private Peak Including(SlotIndex bay)
        {
            var inUse = new CapacityCount(bay.Value + 1);
            return inUse > Bays ? new Peak(inUse) : this;
        }
    }
}
