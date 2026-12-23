using CoveredLot.Core.Session;

namespace CoveredLot.Core.Duels
{
    /// <summary>The player's own try in a duel, in play.</summary>
    public sealed class DuelGame
    {
        internal DuelGame(DuelLot lot, GameSession session)
        {
            Lot = lot;
            Session = session;
        }

        public DuelLot Lot { get; }

        public GameSession Session { get; }
    }
}
