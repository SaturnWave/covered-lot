using System;
using System.Linq;
using CoveredLot.Core.Insights;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Session;
using CoveredLot.Core.Testing;
using PuzzleCore;
using PuzzleCore.Jam;

namespace CoveredLot.Core.Development
{
    /// <summary>
    /// The Insight of the player the picked design is drawn for (docs/design-q198/pick/insight.html, Q229), for the captures run
    /// and the screens' tests: Level 28 next, the first covered level that teaches Insight as it begins. A sample's desk keeps
    /// its book in memory.
    /// </summary>
    public static class InsightSamples
    {
        private const int LevelInPlay = 28;

        /// <summary>The save of the design's player with every level before it won.</summary>
        public static TestSave Save { get; } = DailySamples.SaveUpTo(LevelInPlay - 1);

        /// <summary>The player's Insight in the sample, before what <see cref="Open"/> does.</summary>
        public static InsightDesk DeskOf(InsightSample sample) => DeskOver(BookOf(sample));

        /// <summary>A desk that keeps its book in memory, this one at first, for the stats' samples.</summary>
        internal static InsightDesk DeskOver(InsightBook book) => new(new Books(book));

        /// <summary>Opens the level from the owner's home, and lifts a cover where the sample has one lifted.</summary>
        public static void Open(InsightSample sample, Navigator navigator)
        {
            navigator.Play();
            if (sample == InsightSample.UsedHere && navigator.Screen is AppScreen.Playing playing)
            {
                GameSession session = playing.Session;
                _ = navigator.UseInsight(session.Entry.Level.Vehicles.First(vehicle => session.IsShownCovered(vehicle.Id)).Id);
            }
        }

        /// <summary>The vehicles of the session's level in an order that wins it at its par, for a run that plays it out.</summary>
        public static ReadOnlyArray<PieceId> WinningOrder(GameSession session)
        {
            LotLevel level = session.Entry.Level;

            return LotSolver.PeakPar(level, level.Bays.AsCapacity, LotBudgets.PeakPar) is PeakParResult.Found found
                ? ReadOnlyArray.CopyOf(found.Path.Select(exit => exit.Piece))
                : throw new InvalidOperationException("The engine finds no winning order for the sample's level.");
        }

        private static InsightBook BookOf(InsightSample sample) => sample switch
        {
            InsightSample.Due => InsightBook.Empty,
            InsightSample.UsedHere => InsightBook.Empty.WithStock(InsightStock.WhenTaught),
            InsightSample.NoCharge => Holding(charges: 0),
            InsightSample.OneToEarn => Holding(charges: 1),
            InsightSample.EveryChargeHeld => Holding(charges: InsightStock.Most),
            _ => throw new ArgumentOutOfRangeException(nameof(sample), sample, "There is no book for this sample."),
        };

        /// <summary>The book of a player whose next covered level won is the third toward a charge.</summary>
        private static InsightBook Holding(int charges) => InsightBook.Empty.WithStock(new InsightStock(charges, winsTowardNext: InsightStock.WinsPerCharge - 1));

        private sealed class Books : IInsightBooks
        {
            private InsightBook _book;

            public Books(InsightBook book) => _book = book;

            public Option<InsightBook> Read() => Option.Some(_book);

            public void Write(InsightBook book) => _book = book;
        }
    }
}
