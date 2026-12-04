using PuzzleCore.Records;

namespace CoveredLot.Core.Session
{
    /// <summary>
    /// Tells each stall once (P12 item 8; shared-design.md §5's stall): an attempt seen stalled is a stall not yet told
    /// until <see cref="Told"/>, and the same attempt stalls again only after the player touches the level once more and
    /// leaves it untouched for the time again. The Client asks it every frame about the attempt in play.
    /// </summary>
    public sealed class StallWatch
    {
        /// <summary>The session whose stall was told last; null before any.</summary>
        private GameSession? _toldSession;

        /// <summary>That session's last touch when its stall was told.</summary>
        private ElapsedMs _toldTouch;

        /// <summary>Whether the session is stalled since a touch whose stall has not been told.</summary>
        public bool IsUntold(GameSession session) =>
            session.IsStalled && !(ReferenceEquals(session, _toldSession) && session.LastTouch == _toldTouch);

        /// <summary>The session's stall since its last touch is told: it is not told again.</summary>
        public void Told(GameSession session)
        {
            _toldSession = session;
            _toldTouch = session.LastTouch;
        }
    }
}
