namespace CoveredLot.Core.Online
{
    /// <summary>
    /// GetDaily's answer as the phone reads it (Q182). Closed set: today's board with the player's counted attempt open,
    /// today's board with that attempt counted, or no board today. Only <see cref="DailyAnswerJson"/> makes one, from Cloud
    /// Code's reply. A failed call, when a service the module needs failed or the network did, is no answer: the phone says
    /// the daily is unavailable and asks again later, and the rest of the game works.
    /// </summary>
    public abstract class DailyAnswer
    {
        private DailyAnswer()
        {
        }

        /// <summary>
        /// Today's board, and the counted attempt is open: play it, or resume it after a crash. The player's first GetDaily
        /// of the day opened it.
        /// </summary>
        public sealed class Open : DailyAnswer
        {
            internal Open(ServedBoard board) => Board = board;

            public ServedBoard Board { get; }
        }

        /// <summary>Today's board, and the counted attempt is counted: its result and the day's figures. Further tries are practice.</summary>
        public sealed class Counted : DailyAnswer
        {
            internal Counted(ServedBoard board, DailyResult result, DailyTally figures)
            {
                Board = board;
                Result = result;
                Figures = figures;
            }

            public ServedBoard Board { get; }

            public DailyResult Result { get; }

            public DailyTally Figures { get; }
        }

        /// <summary>The pool holds no board for today.</summary>
        public sealed class NoBoard : DailyAnswer
        {
            internal NoBoard()
            {
            }
        }
    }
}
