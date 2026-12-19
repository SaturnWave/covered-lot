using PuzzleCore;

namespace CoveredLot.Core.Online
{
    /// <summary>
    /// GetDuels' answer as the phone reads it: the player's shown rating and whether it is still provisional (Q194), their
    /// open attempt, the results of theirs that wait for opponents, and their last results, the newest first, those not shown
    /// before marked new. Only <see cref="DuelAnswerJson"/> makes one, from Cloud Code's reply.
    /// </summary>
    public sealed class DuelsAnswer
    {
        internal DuelsAnswer(int rating, bool isProvisional, Option<DuelAttempt> open, ReadOnlyArray<DuelWaiting> waiting, ReadOnlyArray<DuelResult> results)
        {
            Rating = rating;
            IsProvisional = isProvisional;
            Open = open;
            Waiting = waiting;
            Results = results;
        }

        /// <summary>The player's rating as it is shown: a whole number of points.</summary>
        public int Rating { get; }

        /// <summary>Whether the rating is still provisional, which the phone shows with a "?" (Q194).</summary>
        public bool IsProvisional { get; }

        /// <summary>The player's open attempt; None when they have none.</summary>
        public Option<DuelAttempt> Open { get; }

        /// <summary>The player's results that wait for opponents, the oldest first.</summary>
        public ReadOnlyArray<DuelWaiting> Waiting { get; }

        /// <summary>The player's last results (Q193: at most 100), the newest first.</summary>
        public ReadOnlyArray<DuelResult> Results { get; }
    }
}
