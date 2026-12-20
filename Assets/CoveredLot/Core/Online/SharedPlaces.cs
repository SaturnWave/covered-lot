using System.Collections.Generic;
using System.Linq;

namespace CoveredLot.Core.Online
{
    /// <summary>
    /// The places of standings whose equal scores share a place: a league group's points (Q187) and the rating board's ratings
    /// (Q194). A place is one more than how many scores are above it, so the next place counts every player above it, as in
    /// sports: 15, 15 and 12 place 1, 1 and 3.
    /// </summary>
    internal static class SharedPlaces
    {
        /// <summary>The place of each score, in the scores' order.</summary>
        public static IReadOnlyList<LeaguePlace> Of(IReadOnlyCollection<int> scores) =>
            scores.Select(score => new LeaguePlace(1 + scores.Count(other => other > score))).ToList();
    }
}
