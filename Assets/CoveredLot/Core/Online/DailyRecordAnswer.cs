namespace CoveredLot.Core.Online
{
    /// <summary>
    /// SubmitDaily's answer as the phone reads it (Q182). Closed set: the record of the counted attempt counted, with its
    /// result and the day's figures, or refused, with the first check it failed. Only <see cref="DailyAnswerJson"/> makes
    /// one, from Cloud Code's reply. A failed call is no answer: the phone keeps the record and sends it again later, and if
    /// the first sending was counted after all, the module refuses the next as already counted and GetDaily gives the result.
    /// </summary>
    public abstract class DailyRecordAnswer
    {
        private DailyRecordAnswer()
        {
        }

        /// <summary>The counted attempt counts: its result, and the day's figures with it.</summary>
        public sealed class Counted : DailyRecordAnswer
        {
            internal Counted(DailyResult result, DailyTally figures)
            {
                Result = result;
                Figures = figures;
            }

            public DailyResult Result { get; }

            public DailyTally Figures { get; }
        }

        /// <summary>The record changed nothing: the first of the module's checks it failed.</summary>
        public sealed class Refused : DailyRecordAnswer
        {
            internal Refused(DailyRefusal reason) => Reason = reason;

            public DailyRefusal Reason { get; }
        }
    }
}
