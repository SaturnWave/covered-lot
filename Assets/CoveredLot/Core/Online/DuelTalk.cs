using System;
using PuzzleCore;

namespace CoveredLot.Core.Online
{
    /// <summary>
    /// What has passed between the two players of a duel since both have played it (Q232): the one line each can say to the
    /// other, and whether the player has blocked the opponent, whose line is then shown no more and to whom none is said.
    /// </summary>
    public readonly struct DuelTalk : IEquatable<DuelTalk>
    {
        internal DuelTalk(Option<DuelLine> said, Option<DuelLine> heard, bool isBlocked)
        {
            Said = said;
            Heard = heard;
            IsBlocked = isBlocked;
        }

        /// <summary>Nothing has been said, and nobody is blocked.</summary>
        internal static DuelTalk Silence => default;

        /// <summary>The player's line to the opponent; None while they have said none.</summary>
        public Option<DuelLine> Said { get; }

        /// <summary>The opponent's line to the player; None while they have said none, and once the player has blocked them.</summary>
        public Option<DuelLine> Heard { get; }

        /// <summary>Whether the player has blocked the opponent.</summary>
        public bool IsBlocked { get; }

        internal DuelTalk Saying(DuelLine line) => new(Option.Some(line), Heard, IsBlocked);

        internal DuelTalk Blocking() => new(Said, Option.None<DuelLine>(), isBlocked: true);

        /// <summary>
        /// This, as the server has just told it, after what the phone knew: a line the player has said and an opponent they have
        /// blocked since the server was asked stay.
        /// </summary>
        internal DuelTalk After(DuelTalk before)
        {
            var told = new DuelTalk(Said.HasValue ? Said : before.Said, Heard, IsBlocked);
            return before.IsBlocked ? told.Blocking() : told;
        }

        public bool Equals(DuelTalk other) => Said == other.Said && Heard == other.Heard && IsBlocked == other.IsBlocked;

        public override bool Equals(object? obj) => obj is DuelTalk other && Equals(other);

        public override int GetHashCode() => (((Said.GetHashCode() * 31) + Heard.GetHashCode()) * 31) + (IsBlocked ? 1 : 0);

        public static bool operator ==(DuelTalk left, DuelTalk right) => left.Equals(right);

        public static bool operator !=(DuelTalk left, DuelTalk right) => !left.Equals(right);
    }
}
