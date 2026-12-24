using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Stats;
using PuzzleCore;

namespace CoveredLot.Core
{
    /// <summary>
    /// The words of the player's stats (Q101), as docs/design-q198/STATES-Q228.md, 2.3, has them, beside those their page shares
    /// with the home, the Daily Lot and the league.
    /// </summary>
    public static partial class Copy
    {
        /// <summary>The page's heading, which the plate in SETTINGS that opens it shows too.</summary>
        public const string StatsHeading = "Stats";

        /// <summary>Under the number of levels won, and under a single one.</summary>
        public const string StatsLevelsPassed = "LEVELS PASSED";

        public const string StatsLevelPassed = "LEVEL PASSED";

        /// <summary>Under how many of the covered levels won were won without Insight, on two lines.</summary>
        public const string StatsCoveredLevels = "COVERED LEVELS";

        public const string StatsWithoutInsight = "WITHOUT INSIGHT";

        /// <summary>The heading over the bays that hold the wins at par, those one bay over it and the rest.</summary>
        public const string StatsMostBaysUsed = "MOST BAYS USED";

        /// <summary>Under the rest; the first two have the league's words.</summary>
        public const string StatsMore = "MORE";

        /// <summary>Beside the days that the first try solved, on two lines.</summary>
        public const string StatsOnThe = "ON THE";

        public const string StatsFirstTry = "FIRST TRY";

        /// <summary>The second line beside the longest run, whose first is the Daily Lot's own.</summary>
        public const string StatsStreak = "STREAK";

        /// <summary>The first part of the sentence before the Daily Lot opens, kept whole.</summary>
        public const string StatsOpensWhenYou = "Opens when you";

        /// <summary>While no day is solved: the two parts of one sentence, each kept whole.</summary>
        public const string StatsNoDay = "No day";

        public const string StatsSolvedYet = "solved yet.";

        /// <summary>"LEVELS PASSED"</summary>
        internal static string LevelsPassed(int levels) => levels == 1 ? StatsLevelPassed : StatsLevelsPassed;

        /// <summary>A figure of the stats in digits.</summary>
        internal static string StatsNumber(int value) => Number(value);

        /// <summary>"9 OF 12"</summary>
        internal static string WithoutInsightOf(CoveredWins covered) => Number(covered.WithoutInsight) + " OF " + Number(covered.Levels);

        /// <summary>What opens the Daily Lot, in two parts of one sentence: "Opens when you" "pass level 20."</summary>
        internal static ReadOnlyArray<string> DailyOpensLines(LevelNumber opensAt) => ReadOnlyArray.Of(StatsOpensWhenYou, "pass level " + Number(opensAt.Value) + ".");
    }
}
