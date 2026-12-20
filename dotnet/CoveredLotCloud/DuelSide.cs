using System;
using CoveredLot.Core.Online;
using PuzzleCore;

namespace CoveredLotCloud
{
    /// <summary>
    /// A player of a duel as its item keeps them (<see cref="DuelState"/>): who they are to the other player, their player id,
    /// which no answer carries, and the generated name the other player sees; and their rating when their attempt opened, its
    /// deviation grown to that moment, against which the other player's rating changes (docs/duel-server.md section 3). Who
    /// they were is None once they deleted their online data (Q115): the rating says nothing of them, and the other player's
    /// change may still need it.
    /// </summary>
    public sealed record DuelSide(Option<DuelOpponent> Who, DuelRating Rating)
    {
        public DuelSide(string player, LeagueName name, DuelRating rating)
            : this(Option.Some(new DuelOpponent(player, name)), rating)
        {
        }

        /// <summary>Whether the side is the player's.</summary>
        public bool IsOf(string player) => Who.TryGet(out DuelOpponent? who) && string.Equals(who.Player, player, StringComparison.Ordinal);
    }
}
