using CoveredLot.Core.Online;

namespace CoveredLotCloud
{
    /// <summary>A player's counted attempt of one day, as their daily record keeps it (<see cref="PlayerDaily"/>). Closed set.</summary>
    public abstract record DailyAttempt
    {
        private DailyAttempt()
        {
        }

        /// <summary>Opened by the player's first GetDaily of the day and not counted yet: SubmitDaily takes its record.</summary>
        public sealed record Opened : DailyAttempt;

        /// <summary>Counted, with its result. Later tries are practice.</summary>
        public sealed record Counted(DailyResult Result) : DailyAttempt;
    }
}
