using PuzzleCore;

namespace CoveredLot.Core.Online
{
    /// <summary>
    /// A result of the player's that waits for an opponent (Q193: at most three): the duel, its kind, the player's play,
    /// when it began to wait, and a friend duel's code until a friend takes it. A duel no second player has taken after 7 days
    /// is void.
    /// </summary>
    public sealed class DuelWaiting
    {
        /// <summary><see cref="DuelAnswerJson"/> reads a code only in a friend duel's waiting result.</summary>
        internal DuelWaiting(DuelId duel, DuelKind kind, DuelPlay mine, string since, Option<FriendCode> code)
        {
            Duel = duel;
            Kind = kind;
            Mine = mine;
            Since = since;
            Code = code;
        }

        public DuelId Duel { get; }

        public DuelKind Kind { get; }

        public DuelPlay Mine { get; }

        /// <summary>When the result began to wait: a UTC time written <c>yyyy-MM-ddTHH:mm:ssZ</c>, by the server's clock.</summary>
        public string Since { get; }

        /// <summary>
        /// The code to send a friend, good until the result has waited 7 days (Q196); None in a rated duel, and once a friend
        /// has taken the duel, whose attempt is then open.
        /// </summary>
        public Option<FriendCode> Code { get; }
    }
}
