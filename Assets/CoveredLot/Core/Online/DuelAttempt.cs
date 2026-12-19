namespace CoveredLot.Core.Online
{
    /// <summary>
    /// The player's open attempt in a duel (Q193: at most one): the duel's board, the player's seat, and the time by which
    /// the attempt must be sent, after which it counts as a concession.
    /// </summary>
    public sealed class DuelAttempt
    {
        public DuelAttempt(DuelBoard board, DuelSeat seat, string due)
        {
            Board = board;
            Seat = seat;
            Due = due;
        }

        public DuelBoard Board { get; }

        public DuelSeat Seat { get; }

        /// <summary>When the attempt's time runs out: a UTC time written <c>yyyy-MM-ddTHH:mm:ssZ</c>, by the server's clock.</summary>
        public string Due { get; }
    }
}
