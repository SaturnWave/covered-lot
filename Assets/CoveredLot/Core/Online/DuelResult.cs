using PuzzleCore;

namespace CoveredLot.Core.Online
{
    /// <summary>
    /// A duel of the player's that is over, as SubmitDuel and GetDuels show it (Q192 to Q194, Q196). Closed set: played, with
    /// both plays, the outcome they give (<see cref="DuelRules.Compare"/>), the opponent's badge and a rated duel's change to
    /// the rating; or void, which changes no rating, because no second player took it within 7 days, or withdrawn, because the
    /// opponent deleted their online data before it ended. Only <see cref="DuelAnswerJson"/> makes one, from Cloud Code's
    /// reply or from the phone's book.
    /// </summary>
    public abstract class DuelResult
    {
        private DuelResult(DuelId duel, DuelKind kind, DuelPlay mine, string at, bool isNew)
        {
            Duel = duel;
            Kind = kind;
            Mine = mine;
            At = at;
            IsNew = isNew;
        }

        public DuelId Duel { get; }

        public DuelKind Kind { get; }

        /// <summary>The player's own play.</summary>
        public DuelPlay Mine { get; }

        /// <summary>When the duel ended or went void: a UTC time written <c>yyyy-MM-ddTHH:mm:ssZ</c>, by the server's clock.</summary>
        public string At { get; }

        /// <summary>Whether the answer shows the result for the first time; in the phone's book, whether the player has not been shown it yet.</summary>
        public bool IsNew { get; }

        /// <summary>The same result, new or not.</summary>
        internal abstract DuelResult Marked(bool isNew);

        /// <summary>Both players' attempts are in: the outcome, the opponent's play and badge, the change to the rating, and what the two have said since.</summary>
        public sealed class Played : DuelResult
        {
            internal Played(
                DuelId duel, DuelKind kind, DuelPlay mine, string at, bool isNew, DuelPlay theirs, Option<PlayerBadge> opponent, Option<DuelRatingChange> rating,
                DuelTalk talk)
                : base(duel, kind, mine, at, isNew)
            {
                Theirs = theirs;
                Opponent = opponent;
                Rating = rating;
                Talk = talk;
            }

            /// <summary>The outcome for the player: the comparison of their play with the opponent's (Q192).</summary>
            public DuelOutcome Outcome => DuelRules.Compare(Mine, Theirs);

            public DuelPlay Theirs { get; }

            /// <summary>The opponent's badge, as it was when their attempt opened; None when they have deleted their data.</summary>
            public Option<PlayerBadge> Opponent { get; }

            /// <summary>How the duel changed the player's rating; None for a friend duel, which changes none (Q196).</summary>
            public Option<DuelRatingChange> Rating { get; }

            /// <summary>What the player and the opponent have said to each other since (Q232).</summary>
            public DuelTalk Talk { get; }

            /// <summary>Whether the two are there to say a line to each other: both have sent a try, and the opponent has not left the game.</summary>
            internal bool HasTwoToTalk => Opponent.HasValue && DuelRules.BothPlayed(Mine, Theirs);

            internal override DuelResult Marked(bool isNew) => new Played(Duel, Kind, Mine, At, isNew, Theirs, Opponent, Rating, Talk);

            internal Played With(DuelTalk talk) => new(Duel, Kind, Mine, At, IsNew, Theirs, Opponent, Rating, talk);
        }

        /// <summary>No second player took the duel within 7 days: it is void, and no rating changes (Q193).</summary>
        public sealed class Voided : DuelResult
        {
            internal Voided(DuelId duel, DuelKind kind, DuelPlay mine, string at, bool isNew)
                : base(duel, kind, mine, at, isNew)
            {
            }

            internal override DuelResult Marked(bool isNew) => new Voided(Duel, Kind, Mine, At, isNew);
        }

        /// <summary>
        /// The opponent deleted their online data before the duel ended: it is void, and no rating changes (Q115). The player's
        /// play is their result when they had sent one, and an attempt not sent when theirs was still open.
        /// </summary>
        public sealed class Withdrawn : DuelResult
        {
            internal Withdrawn(DuelId duel, DuelKind kind, DuelPlay mine, string at, bool isNew)
                : base(duel, kind, mine, at, isNew)
            {
            }

            internal override DuelResult Marked(bool isNew) => new Withdrawn(Duel, Kind, Mine, At, isNew);
        }
    }
}
