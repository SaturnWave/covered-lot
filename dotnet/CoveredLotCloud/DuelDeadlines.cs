using System;
using CoveredLot.Core.Online;

namespace CoveredLotCloud
{
    /// <summary>
    /// The duels' deadlines and other spans of time, by the server's clock (Q191, Q193, Q194, docs/duel-server.md sections 2
    /// to 4). Nothing ticks during play: they count hours and days between a duel's moments (<see cref="DuelProgress"/>).
    /// </summary>
    public static class DuelDeadlines
    {
        /// <summary>How long an opened attempt has to be sent: 24 hours, or it counts as a concession (Q193).</summary>
        public static TimeSpan AttemptTime { get; } = TimeSpan.FromHours(24);

        /// <summary>How long a first result waits for a second player: 7 days, then the duel is void (Q193).</summary>
        public static TimeSpan WaitTime { get; } = TimeSpan.FromDays(7);

        /// <summary>How long an ended or void duel is kept, its replays with it, before the cleanup deletes it: 30 days, as the phone's pages say.</summary>
        public static TimeSpan KeptAfterEnd { get; } = TimeSpan.FromDays(DuelRules.ReplayDays);

        /// <summary>The shortest time between two pairings of the same two players in rated duels: 24 hours (Q191).</summary>
        public static TimeSpan SamePairGap { get; } = TimeSpan.FromHours(24);

        /// <summary>How recently a player must have duelled to be on the rating board: within 7 days (Q194).</summary>
        public static TimeSpan BoardActivity { get; } = TimeSpan.FromDays(7);
    }
}
