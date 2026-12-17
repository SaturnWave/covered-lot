using CoveredLot.Core.Online;
using CoveredLot.Core.Session;
using PuzzleCore.Records;

namespace CoveredLotCloud
{
    /// <summary>What the module found for one record. Closed set: accepted, or refused at the first check it failed.</summary>
    public abstract record WinVerdict
    {
        private WinVerdict()
        {
        }

        /// <summary>A won attempt at a level a form lists: the level, the attempt's peak, and the stars of that peak against the level's par.</summary>
        public sealed record Accepted(LevelRef Level, Peak Peak, StarRating Stars) : WinVerdict;

        public sealed record Refused(Refusal Reason) : WinVerdict;
    }
}
