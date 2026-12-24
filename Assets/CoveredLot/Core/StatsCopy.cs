using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Languages;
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
        public static string StatsHeading => Say("Stats");

        /// <summary>Under how many of the covered levels won were won without Insight, on two lines.</summary>
        internal static ReadOnlyArray<string> StatsWithoutInsightLines => SayLines("COVERED LEVELS\nWITHOUT INSIGHT");

        /// <summary>The heading over the bays that hold the wins at par, those one bay over it and the rest.</summary>
        public static string StatsMostBaysUsed => Say("MOST BAYS USED");

        /// <summary>Under the rest; the first two have the league's words.</summary>
        public static string StatsMore => Say("MORE");

        /// <summary>Beside the days that the first try solved, on two lines.</summary>
        internal static ReadOnlyArray<string> StatsFirstTryLines => SayLines("ON THE\nFIRST TRY");

        /// <summary>Beside the longest run of days, on two lines.</summary>
        internal static ReadOnlyArray<string> StatsBestStreakLines => SayLines("BEST\nSTREAK");

        /// <summary>While no day is solved: the two parts of one sentence, each kept whole.</summary>
        internal static ReadOnlyArray<string> StatsNoDayLines => SayLines("No day\nsolved yet.");

        /// <summary>Under the number of levels won: "LEVELS PASSED".</summary>
        internal static string LevelsPassed(int levels) => PassedAfterACount.For(levels);

        /// <summary>The words alone, under a number of levels that stands large over them.</summary>
        private static CountedText PassedAfterACount => SayCounted("LEVEL PASSED", "LEVELS PASSED");

        /// <summary>A figure of the stats in digits.</summary>
        internal static string StatsNumber(int value) => Number(value);

        /// <summary>"9 OF 12"</summary>
        internal static string WithoutInsightOf(CoveredWins covered) => Filled(SoManyOfAll, Number(covered.WithoutInsight), Number(covered.Levels));

        /// <summary>How many of the covered levels the player has won were won without Insight.</summary>
        private static string SoManyOfAll => Say("{0} OF {1}");

        /// <summary>What opens the Daily Lot, in two parts of one sentence: "Opens when you" "pass level 20."</summary>
        internal static ReadOnlyArray<string> DailyOpensLines(LevelNumber opensAt) => LinesOf(Filled(DailyOpensAtALevel, Number(opensAt.Value)));

        /// <summary>{0} is a level's number.</summary>
        private static string DailyOpensAtALevel => Say("Opens when you\npass level {0}.");
    }
}
