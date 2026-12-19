using CoveredLot.Core.Session;
using PuzzleCore;

namespace CoveredLot.Core.Online
{
    /// <summary>
    /// What one player's attempt of a duel came to: the counted result of a sent attempt, judged as a daily's is, or an
    /// attempt not sent within its 24 hours, which counts as a concession (Q193) and has neither a peak nor a replay. Closed.
    /// </summary>
    public abstract class DuelPlay
    {
        private DuelPlay()
        {
        }

        /// <summary>The peak of a won attempt, the only peak a comparison reads (Q192); none for any other play.</summary>
        public abstract Option<Peak> WinningPeak { get; }

        /// <summary>A sent attempt's counted result: a win, a fail or a concession, with its peak.</summary>
        public sealed class Counted : DuelPlay
        {
            public Counted(DailyResult result) => Result = result;

            public DailyResult Result { get; }

            public override Option<Peak> WinningPeak =>
                Result.End == DailyEnd.Won ? Option.Some(Result.Peak) : Option.None<Peak>();
        }

        /// <summary>An attempt not sent within its 24 hours: a concession with no record, so no peak and no replay (Q193).</summary>
        public sealed class Unsent : DuelPlay
        {
            public override Option<Peak> WinningPeak => Option.None<Peak>();
        }
    }
}
