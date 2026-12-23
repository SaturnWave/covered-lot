using System;
using CoveredLot.Core.Online;
using PuzzleCore;

namespace CoveredLot.Core.Duels
{
    /// <summary>What has come of a duel once the player's own try in it has ended, as far as the phone knows. Closed set.</summary>
    public abstract class DuelStanding
    {
        private DuelStanding()
        {
        }

        /// <summary>The server is asked to count the try, or, when it would not take it, what became of the duel.</summary>
        public sealed class Sending : DuelStanding
        {
            internal Sending(DuelLot lot, DailyResult result)
            {
                Lot = lot;
                Result = result;
            }

            public DuelLot Lot { get; }

            public DailyResult Result { get; }
        }

        /// <summary>The server gave no answer: the try waits on this phone, which sends it when the player next comes by.</summary>
        public sealed class Unsent : DuelStanding
        {
            internal Unsent(DuelLot lot, DailyResult result, Option<NearMoment> due)
            {
                Lot = lot;
                Result = result;
                Due = due;
            }

            public DuelLot Lot { get; }

            public DailyResult Result { get; }

            /// <summary>When the try must be sent by; None once that day is over, when the server counts it as given up (Q193).</summary>
            public Option<NearMoment> Due { get; }
        }

        /// <summary>The try is counted, and waits for a rival or for a friend.</summary>
        public sealed class Waiting : DuelStanding
        {
            internal Waiting(DuelWaiting result) => Result = result;

            public DuelWaiting Result { get; }
        }

        /// <summary>The duel is over.</summary>
        public sealed class Over : DuelStanding
        {
            private readonly bool _isKept;

            /// <param name="result">What came of the duel.</param>
            /// <param name="isKept">Whether the server still keeps the duel's tries (<see cref="DuelRules.ReplayDays"/>).</param>
            internal Over(DuelResult result, bool isKept)
            {
                Result = result;
                _isKept = isKept;
            }

            public DuelResult Result { get; }

            /// <summary>Whether this side's try can be watched: it was sent, its player has not left the game, and the server still keeps it.</summary>
            public bool CanWatch(DuelSide side) => _isKept && side switch
            {
                DuelSide.Mine => Result.Mine is DuelPlay.Counted,
                DuelSide.Theirs => Result is DuelResult.Played { Theirs: DuelPlay.Counted } played && played.Opponent.HasValue,
                _ => throw new ArgumentOutOfRangeException(nameof(side), side, "A duel has no such side."),
            };
        }

        /// <summary>The server did not take the try, and has the duel among none of the player's.</summary>
        public sealed class Unknown : DuelStanding
        {
            internal Unknown()
            {
            }
        }
    }
}
