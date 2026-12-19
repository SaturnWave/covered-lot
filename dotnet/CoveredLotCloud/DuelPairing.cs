using System;

namespace CoveredLotCloud
{
    /// <summary>
    /// The rated duels' rating window (Q191, docs/duel-server.md section 2): a waiting result is offered to players whose
    /// rating lies within 200 points of its first player's, either way, and the window widens by 100 points for each whole
    /// hour the result has waited, so that no result waits long when few play. Starting values, to be tuned by the bots and
    /// then by real numbers.
    /// </summary>
    public static class DuelPairing
    {
        private const double WindowAtStart = 200;

        private const double WindowPerHour = 100;

        /// <summary>
        /// Whether a player rated <paramref name="asking"/> may take a result whose first player was rated
        /// <paramref name="waiting"/> and which has waited this long: the two values are at most the window apart. Swapping
        /// the two values gives the same answer.
        /// </summary>
        public static bool InWindow(RatingValue waiting, RatingValue asking, TimeSpan waited) =>
            Math.Abs(waiting.Points - asking.Points) <= WindowAtStart + WindowPerHour * WholeHours(waited);

        /// <summary>The whole hours in the span: none for a span below zero, as a clock behind the result's would give.</summary>
        private static long WholeHours(TimeSpan waited) => Math.Max(0, waited.Ticks / TimeSpan.TicksPerHour);
    }
}
