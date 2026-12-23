using System;
using PuzzleCore.Rules;
using PuzzleMeta;

namespace CoveredLot.Core.Session
{
    /// <summary>
    /// An attempt that won its level, with the test gold its win paid: none for the Example, or for a level won before whose
    /// stars the win does not add to (Q125). The navigator tells its log of it as one, so the Client's log can hand it on
    /// without naming the money's types, which stay in Core.
    /// </summary>
    public sealed class WonAttempt
    {
        /// <exception cref="ArgumentException">The session has not won its level.</exception>
        public WonAttempt(GameSession session, Gold paid)
        {
            if (!(session.Outcome is Outcome.Won))
            {
                throw new ArgumentException("The session has not won its level.", nameof(session));
            }

            Session = session;
            Paid = paid;
        }

        public GameSession Session { get; }

        public Gold Paid { get; }
    }
}
