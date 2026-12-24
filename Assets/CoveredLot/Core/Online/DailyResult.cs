using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Session;
using PuzzleCore;

namespace CoveredLot.Core.Online
{
    /// <summary>
    /// A counted attempt's result, as the module keeps it and both ends read it: how the attempt ended, its peak, the most
    /// bays in use at once (<see cref="Session.Peak"/>), and the board's par, so that a win's stars follow from the result
    /// alone.
    /// </summary>
    public sealed class DailyResult
    {
        public DailyResult(DailyEnd end, Peak peak, PeakPar par)
        {
            End = end;
            Peak = peak;
            Par = par;
        }

        public DailyEnd End { get; }

        public Peak Peak { get; }

        public PeakPar Par { get; }

        /// <summary>The win's stars; None for an attempt that did not solve the board.</summary>
        public Option<StarRating> Stars => End == DailyEnd.Won ? Option.Some(Session.Stars.For(Peak, Par)) : Option.None<StarRating>();

        /// <summary>Whether this attempt earned more stars than the other: one that solved the board has more than one that did not.</summary>
        public bool HasMoreStarsThan(DailyResult other) =>
            Stars.TryGet(out StarRating mine) && !(other.Stars.TryGet(out StarRating theirs) && theirs >= mine);
    }
}
