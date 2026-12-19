using CoveredLot.Core.Online;

namespace CoveredLotCloud
{
    /// <summary>
    /// A player of a duel as its item keeps them (<see cref="DuelState"/>): their player id, which no answer carries; the
    /// generated name the other player sees; and their rating when their attempt opened, its deviation grown to that moment,
    /// against which the other player's rating changes (docs/duel-server.md section 3).
    /// </summary>
    public sealed record DuelSide(string Player, LeagueName Name, DuelRating Rating);
}
