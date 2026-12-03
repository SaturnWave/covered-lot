using CoveredLot.Core.Session;
using SharedClient.Analytics;

namespace CoveredLot.Core.Navigation
{
    /// <summary>
    /// What the navigator tells about attempts (P12 item 8): each attempt it starts, and how each one ends, so the Client can
    /// log them with the moment it reads from the clock. Telling changes nothing the navigator shows.
    /// </summary>
    public interface IAttemptLog
    {
        /// <summary>The session's attempt has started; the level's carried-over Insight, if any, is already shown.</summary>
        void Started(GameSession session);

        /// <summary>
        /// The session's attempt has ended: won or failed at a tap, or left in play (Retry or Restart, or the level left for
        /// the list, the home screen or another level). Each attempt ends at most once; one still in play when the app
        /// stops never does.
        /// </summary>
        void Ended(GameSession session, EndedBy endedBy);
    }

    /// <summary>A log that keeps nothing: a navigator's made with none, and the tests'.</summary>
    public sealed class NoAttemptLog : IAttemptLog
    {
        private NoAttemptLog()
        {
        }

        public static NoAttemptLog Instance { get; } = new NoAttemptLog();

        public void Started(GameSession session)
        {
        }

        public void Ended(GameSession session, EndedBy endedBy)
        {
        }
    }
}
