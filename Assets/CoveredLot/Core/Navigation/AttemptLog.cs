using CoveredLot.Core.Session;
using SharedClient.Analytics;

namespace CoveredLot.Core.Navigation
{
    /// <summary>
    /// What the navigator tells about attempts (P12 item 8): each attempt it starts, and how each one ends, so the Client can
    /// log them with the moment it reads from the clock. Telling changes nothing the navigator shows: it tells once its
    /// screen has changed, and a log must not throw, as a tap or a button would fail with it. An attempt left in the app
    /// (the app sent to the background and stopped there) never ends here; its level_start with no level_end before the
    /// next level_start tells the analysis so. An attempt still in play when a new game session starts goes on, and its
    /// level_end goes into the new session's batch: the analysis reads a tester's batches in the order of their sessions.
    /// </summary>
    public interface IAttemptLog
    {
        /// <summary>The session's attempt has started; the level's carried-over Insight, if any, is already shown.</summary>
        void Started(GameSession session);

        /// <summary>An attempt has ended at the tap that won its level, once its win has paid its gold and is kept.</summary>
        void Won(WonAttempt won);

        /// <summary>
        /// The session's attempt has ended without a win: failed, once the player retries or leaves the fail; given up, in
        /// play or on its fail (a concede, P12 item 6); or left in play (Retry or Restart, or the level left for the list,
        /// the home screen, another level or the other form). Each attempt ends at most once, here or in
        /// <see cref="Won"/>; one still in play, or on its fail, when the app stops never does.
        /// </summary>
        void Ended(GameSession session, EndedBy endedBy);

        /// <summary>
        /// The session's fail shows its card with these facts of the fail screen (P12 item 5): the log may work out the rest
        /// of the fail's facts, its cause, while the player chooses, and log them at the fail (shared §2, Q23), whatever the
        /// player then chooses. An attempt that goes on from it, with the spare or a rewind, fails again, if at all, at
        /// another fail, which shows its own card.
        /// </summary>
        void FailShown(GameSession session, OfferFacts facts);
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

        public void Won(WonAttempt won)
        {
        }

        public void Ended(GameSession session, EndedBy endedBy)
        {
        }

        public void FailShown(GameSession session, OfferFacts facts)
        {
        }
    }
}
