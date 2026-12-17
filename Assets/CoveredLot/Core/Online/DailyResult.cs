using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Session;

namespace CoveredLot.Core.Online
{
    /// <summary>
    /// A counted attempt's result, as the module keeps it and both ends read it: how the attempt ended, its peak, the most
    /// bays in use at once (<see cref="Session.Peak"/>), and the board's par, so that a win's stars follow from the result
    /// alone (<see cref="Stars.For"/>).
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
    }
}
