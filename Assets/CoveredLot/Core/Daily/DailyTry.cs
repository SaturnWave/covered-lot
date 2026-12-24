using CoveredLot.Core.Online;
using CoveredLot.Core.Session;
using PuzzleCore;
using PuzzleCore.Jam;
using PuzzleCore.Records;
using SharedClient;

namespace CoveredLot.Core.Daily
{
    /// <summary>
    /// The player's first try at a day's lot, the only one the server counts (Q9), from the moment it served the board. Of
    /// the later tries the phone keeps the best one's result alone, beside this one (<see cref="DailyBook.BestLater"/>).
    /// Closed set.
    /// </summary>
    public abstract class DailyTry
    {
        private DailyTry(DailyLot lot) => Lot = lot;

        public DailyLot Lot { get; }

        public UtcDay Day => Lot.Day;

        /// <summary>How the try ended; None while it is open.</summary>
        public abstract Option<DailyResult> Ending { get; }

        /// <summary>The try is open: in play, or left to go on with.</summary>
        public sealed class Open : DailyTry
        {
            internal Open(DailyLot lot, KeptAttempt soFar)
                : base(lot) => SoFar = soFar;

            public KeptAttempt SoFar { get; }

            public override Option<DailyResult> Ending => Option.None<DailyResult>();
        }

        /// <summary>The try has ended, and its record waits for the server to count it.</summary>
        public sealed class Ended : DailyTry
        {
            internal Ended(DailyLot lot, ActionRecord<Exit> record, DailyResult result)
                : base(lot)
            {
                Record = record;
                Result = result;
            }

            public ActionRecord<Exit> Record { get; }

            /// <summary>The result by the phone's own count, as the server's will be.</summary>
            public DailyResult Result { get; }

            public override Option<DailyResult> Ending => Option.Some(Result);
        }

        /// <summary>The server took the try's record, so that everyone's figures hold it.</summary>
        public sealed class Counted : DailyTry
        {
            internal Counted(DailyLot lot, DailyResult result, DailyTally figures)
                : base(lot)
            {
                Result = result;
                Figures = figures;
            }

            public DailyResult Result { get; }

            /// <summary>Everyone's figures of the day, as the server last gave them.</summary>
            public DailyTally Figures { get; }

            public override Option<DailyResult> Ending => Option.Some(Result);
        }

        /// <summary>The server refused the try's record, which is not sent again: the result stands on this phone alone.</summary>
        public sealed class Refused : DailyTry
        {
            internal Refused(DailyLot lot, DailyResult result)
                : base(lot) => Result = result;

            public DailyResult Result { get; }

            public override Option<DailyResult> Ending => Option.Some(Result);
        }

        /// <summary>The player had all that the servers held of them deleted, this try with it (Q115): the result stands on this phone alone.</summary>
        public sealed class Deleted : DailyTry
        {
            internal Deleted(DailyLot lot, DailyResult result)
                : base(lot) => Result = result;

            public DailyResult Result { get; }

            public override Option<DailyResult> Ending => Option.Some(Result);
        }
    }
}
