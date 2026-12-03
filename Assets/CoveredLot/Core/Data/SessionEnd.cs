using System;
using SharedClient;

namespace CoveredLot.Core.Data
{
    /// <summary>
    /// A game session that ended, and when play in it stopped (P12 item 8): the moment the app went to the background, or,
    /// when it was stopped without going there, its last event (shared §7, Q44). Its session_end goes into its batch.
    /// </summary>
    public sealed class SessionEnd
    {
        public SessionEnd(GameSessionNumber session, UtcInstant at)
        {
            Session = session == default ? throw new ArgumentException("A session that ended is a numbered one.", nameof(session)) : session;
            At = at;
        }

        public GameSessionNumber Session { get; }

        public UtcInstant At { get; }
    }
}
