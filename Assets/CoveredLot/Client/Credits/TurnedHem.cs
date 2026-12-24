using System.Collections.Generic;

namespace CoveredLot.Client.Credits
{
    /// <summary>Where a lot's big tarp is turned back, and how far its turned half then reaches: the kinks of its hem.</summary>
    internal sealed class TurnedHem
    {
        /// <param name="fold">Where the fold crosses the lot half way down, in cells from the lot's left.</param>
        /// <param name="kinks">From the fold's head to its foot: how far down the fold each one is, as a share of it, and how far back from it, in cells.</param>
        public TurnedHem(float fold, params (float Down, float Back)[] kinks)
        {
            Fold = fold;
            Kinks = kinks;
        }

        public float Fold { get; }

        public IReadOnlyList<(float Down, float Back)> Kinks { get; }
    }
}
