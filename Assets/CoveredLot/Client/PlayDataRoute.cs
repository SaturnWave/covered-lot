using System;
using CoveredLot.Core.Data;
using PuzzleCore;
using SharedClient.Analytics;

namespace CoveredLot.Client
{
    /// <summary>
    /// The way that the play data of a build's players goes: where to, how often on a day, and at what moments. A build has
    /// one: a tester's play data goes to the test's own destination, as the app goes to the background (P12 item 8), and that
    /// of a player who shares how they play to Unity's statistics (Q112).
    /// </summary>
    public sealed class PlayDataRoute
    {
        private PlayDataRoute(IAnalyticsSink sink, DailyWriteCap writesPerDay, bool goesInFront, Func<Option<TesterId>, bool> holdsAnyoneBut, Func<TesterId> newPlayer)
        {
            Sink = sink;
            WritesPerDay = writesPerDay;
            GoesInFront = goesInFront;
            HoldsAnyoneBut = holdsAnyoneBut;
            NewPlayer = newPlayer;
        }

        public IAnalyticsSink Sink { get; }

        public DailyWriteCap WritesPerDay { get; }

        /// <summary>
        /// Whether it also goes while the game is in front: at its start, as it comes back, and as an attempt starts, when the
        /// player looks at a new lot. An answer over the web comes only then, since Unity stands still in the background.
        /// </summary>
        public bool GoesInFront { get; }

        /// <summary>
        /// Whether the destination holds play data of somebody other than this player, None when nobody shares theirs: it is
        /// to be deleted then. A destination that can't tell says no.
        /// </summary>
        public Func<Option<TesterId>, bool> HoldsAnyoneBut { get; }

        /// <summary>Makes the id of a player who chooses to share.</summary>
        public Func<TesterId> NewPlayer { get; }

        /// <summary>The greybox test's, under the testers' codes.</summary>
        public static PlayDataRoute OfTheTest(IAnalyticsSink sink) => new(
            sink,
            PlayData.WritesPerDay,
            goesInFront: false,
            _ => false,
            () => throw new InvalidOperationException("The test's play data goes under a tester's code."));

        /// <summary>That of the players who share, under an id that <paramref name="newPlayer"/> makes for each.</summary>
        public static PlayDataRoute ToTheStatistics(StatisticsSink statistics, Func<TesterId> newPlayer) =>
            new(statistics, PlayData.SharedWritesPerDay, goesInFront: true, statistics.HoldsAnyoneBut, newPlayer);
    }
}
