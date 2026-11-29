using PuzzleCore;

namespace CoveredLot.Core.Development
{
    /// <summary>How one golden record replayed in the smoke test: as the engine pins it (no failure), or with the first failure found.</summary>
    public sealed class EngineSmokeCheck
    {
        internal EngineSmokeCheck(GoldenRecord record, Option<SmokeFailure> failure)
        {
            Record = record;
            Failure = failure;
        }

        public GoldenRecord Record { get; }

        /// <summary>None when the record replayed as the engine pins it.</summary>
        public Option<SmokeFailure> Failure { get; }

        public bool Passed => !Failure.HasValue;
    }
}
