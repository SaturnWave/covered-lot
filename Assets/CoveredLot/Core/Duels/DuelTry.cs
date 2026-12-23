using CoveredLot.Core.Online;
using CoveredLot.Core.Session;
using PuzzleCore.Jam;
using PuzzleCore.Records;

namespace CoveredLot.Core.Duels
{
    /// <summary>
    /// The player's own try in a duel, one at a time (Q193), from the moment the server served its board until the server has
    /// answered for its record. Closed set.
    /// </summary>
    public abstract class DuelTry
    {
        private DuelTry(DuelLot lot) => Lot = lot;

        public DuelLot Lot { get; }

        public DuelId Duel => Lot.Duel;

        /// <summary>The try is open: in play, or left to go on with.</summary>
        public sealed class Open : DuelTry
        {
            internal Open(DuelLot lot, KeptAttempt soFar)
                : base(lot) => SoFar = soFar;

            public KeptAttempt SoFar { get; }
        }

        /// <summary>The try has ended, and its record waits for the server to count it.</summary>
        public sealed class Ended : DuelTry
        {
            internal Ended(DuelLot lot, ActionRecord<Exit> record, DailyResult result)
                : base(lot)
            {
                Record = record;
                Result = result;
            }

            public ActionRecord<Exit> Record { get; }

            /// <summary>The result by the phone's own count, as the server's will be.</summary>
            public DailyResult Result { get; }
        }
    }
}
