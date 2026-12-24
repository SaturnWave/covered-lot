using CoveredLot.Core.Daily;
using CoveredLot.Core.Development;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Session;
using CoveredLot.Core.Shop;
using CoveredLot.Core.Testing;
using PuzzleCore;

namespace CoveredLot.Core.Tests.Support
{
    /// <summary>
    /// The player the picked design is drawn for, at home, with the captures' samples of the Daily Lot, the league beside it and
    /// the duels, of the shop, of their lives, of their Insight, or of their stats.
    /// </summary>
    internal static class SamplePlayers
    {
        public static Navigator With(DailySample daily, DuelSample duels)
        {
            DailyDesk desk = DailySamples.DeskOf(daily, new DiskLevelTexts());
            return new Navigator(
                new MemorySaves(DailySamples.Save),
                new RecordingCatalogues().Load,
                OwnerCode.Shipped,
                StoppedClock.Instance,
                NoAttemptLog.Instance,
                NoOfferBook.Instance,
                AnalystOnTheSpot.Instance,
                Desks.None.With(desk).With(LeagueSamples.DeskBeside(daily, desk)).With(DuelSamples.DeskOf(duels, new DiskLevelTexts())));
        }

        public static Navigator InTheShop(ShopSample sample) => InTheShop(ShopSamples.SaveOf(sample), sample);

        /// <summary>The same with another save.</summary>
        public static Navigator InTheShop(TestSave save, ShopSample sample) => InTheShop(save, ShopSamples.DeskOf(sample));

        /// <summary>The same over a shop of the test's own.</summary>
        public static Navigator InTheShop(TestSave save, ShopDesk shop) => new(
            new MemorySaves(save),
            new RecordingCatalogues().Load,
            OwnerCode.Shipped,
            StoppedClock.Instance,
            NoAttemptLog.Instance,
            NoOfferBook.Instance,
            AnalystOnTheSpot.Instance,
            Desks.None.With(shop));

        public static Navigator WithLives(LivesSample sample) => new(
            new MemorySaves(LivesSamples.Save),
            new RecordingCatalogues().Load,
            OwnerCode.Shipped,
            StoppedClock.Instance,
            NoAttemptLog.Instance,
            NoOfferBook.Instance,
            AnalystOnTheSpot.Instance,
            Desks.None.With(LivesSamples.DeskOf(sample)));

        public static Navigator WithInsight(InsightSample sample) => new(
            new MemorySaves(InsightSamples.Save),
            new RecordingCatalogues().Load,
            OwnerCode.Shipped,
            StoppedClock.Instance,
            NoAttemptLog.Instance,
            NoOfferBook.Instance,
            AnalystOnTheSpot.Instance,
            Desks.None.With(InsightSamples.DeskOf(sample)));

        public static Navigator WithStats(StatsSample sample) => new(
            new MemorySaves(StatsSamples.SaveOf(sample)),
            new RecordingCatalogues().Load,
            OwnerCode.Shipped,
            StoppedClock.Instance,
            NoAttemptLog.Instance,
            NoOfferBook.Instance,
            AnalystOnTheSpot.Instance,
            StatsSamples.DesksOf(sample, new DiskLevelTexts()));
    }
}
