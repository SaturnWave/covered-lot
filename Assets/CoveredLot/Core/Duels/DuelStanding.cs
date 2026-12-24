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
            /// <param name="lines">Whether the player has the ready-made lines switched on.</param>
            internal Over(DuelResult result, bool isKept, LinesSwitch lines)
            {
                Result = result;
                _isKept = isKept;
                Talk = lines == LinesSwitch.On && result is DuelResult.Played { HasTwoToTalk: true } played && (played.Talk.Said.HasValue || !played.Talk.IsBlocked)
                    ? Option.Some(played.Talk)
                    : Option.None<DuelTalk>();
            }

            public DuelResult Result { get; }

            /// <summary>
            /// What the two have said to each other, for the duel's page to show (Q232). None with the lines switched off, in a duel
            /// with a try that was never sent, once the opponent has left the game, and when the player has blocked them without
            /// having said anything.
            /// </summary>
            public Option<DuelTalk> Talk { get; }

            /// <summary>Whether the player can say a line to the opponent: they have said none yet, and have not blocked them.</summary>
            public bool CanSayALine => Talk.TryGet(out DuelTalk talk) && !talk.Said.HasValue;

            /// <summary>
            /// Whether the duel's page shows the same with the other standing of the duel. What came of a duel that is over does not
            /// change; its opponent can leave the game, and the two can say something.
            /// </summary>
            internal bool ShowsTheSameAs(Over other) =>
                !(Result is DuelResult.Played mine && other.Result is DuelResult.Played theirs) || (mine.Opponent == theirs.Opponent && mine.Talk == theirs.Talk);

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
