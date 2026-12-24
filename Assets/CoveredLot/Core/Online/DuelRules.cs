using System;
using System.Collections.Generic;
using CoveredLot.Core.Session;

namespace CoveredLot.Core.Online
{
    /// <summary>
    /// The duels' rules as the user decided them (docs/duel-server.md): how two results compare (Q192), how many attempts and
    /// waiting results a player holds at once (Q193), how many past duels a player's record sums up, how much of the rating
    /// board a player sees (Q194), and how long the two tries can be watched. They hold no other time and no rating, since
    /// Core reads no clock and holds no floating point: the deadlines, the pairing's rating window and the rating itself are
    /// the module's. The module decides with these, and the phone shows what they gave.
    /// </summary>
    public static class DuelRules
    {
        /// <summary>The most attempts a player has open at once: one (Q193).</summary>
        public const int MostOpenAttempts = 1;

        /// <summary>The most first results a player has waiting at once: 3 (Q193). With 3 waiting, they can still take others'.</summary>
        public const int MostWaiting = 3;

        /// <summary>How many of a player's past duels their record keeps the summary of: the last 100.</summary>
        public const int ResultsKept = 100;

        /// <summary>How many players the rating board shows from the top: 100, with shared places (Q194).</summary>
        public const int BoardTop = 100;

        /// <summary>How many players the board shows just above, and just below, a player's own rating: 5 each way (Q194).</summary>
        public const int BoardNeighbours = 5;

        /// <summary>How many days the server keeps a duel that is over, and both players can watch its tries: 30.</summary>
        public const int ReplayDays = 30;

        /// <summary>
        /// How a duel came out for the player of <paramref name="mine"/> against the player of <paramref name="theirs"/>
        /// (Q168, Q192): a win beats a fail, a concession or an unsent attempt; between two wins the lower peak wins and equal
        /// peaks draw; and two plays that are not wins draw, since a fail's peak is a full lot and says nothing.
        /// </summary>
        public static DuelOutcome Compare(DuelPlay mine, DuelPlay theirs)
        {
            bool iWon = mine.WinningPeak.TryGet(out Peak myPeak);
            bool theyWon = theirs.WinningPeak.TryGet(out Peak theirPeak);
            return (iWon, theyWon) switch
            {
                (true, true) => ByPeaks(myPeak, theirPeak),
                (true, false) => DuelOutcome.Won,
                (false, true) => DuelOutcome.Lost,
                (false, false) => DuelOutcome.Drawn,
            };
        }

        /// <summary>Whether both players sent a try, after which each can say a line to the other (Q232); an attempt not sent in its time leaves nothing to say.</summary>
        public static bool BothPlayed(DuelPlay mine, DuelPlay theirs) => mine is DuelPlay.Counted && theirs is DuelPlay.Counted;

        /// <summary>The same duel's outcome for the other player: a win is their loss, and a draw is theirs too.</summary>
        public static DuelOutcome ForOpponent(DuelOutcome outcome) => outcome switch
        {
            DuelOutcome.Won => DuelOutcome.Lost,
            DuelOutcome.Drawn => DuelOutcome.Drawn,
            DuelOutcome.Lost => DuelOutcome.Won,
            _ => throw new ArgumentOutOfRangeException(nameof(outcome), outcome, "Not an outcome of a duel."),
        };

        /// <summary>
        /// The place of each rating of the board's top, in their order (Q194): one more than how many ratings are above it, so
        /// that equal ratings share a place, as the league's points do (Q187). 1840, 1840 and 1790 place 1, 1 and 3.
        /// </summary>
        public static IReadOnlyList<LeaguePlace> PlacesOf(IReadOnlyList<int> ratings) => SharedPlaces.Of(ratings);

        /// <summary>Two wins: the fewer bays in use at the peak wins, and equal peaks draw (Q168).</summary>
        private static DuelOutcome ByPeaks(Peak mine, Peak theirs) => mine.Bays.Value.CompareTo(theirs.Bays.Value) switch
        {
            < 0 => DuelOutcome.Won,
            0 => DuelOutcome.Drawn,
            _ => DuelOutcome.Lost,
        };
    }
}
