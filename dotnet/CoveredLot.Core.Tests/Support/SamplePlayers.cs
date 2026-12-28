using CoveredLot.Core.Daily;
using CoveredLot.Core.Development;
using CoveredLot.Core.Lives;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Session;
using CoveredLot.Core.Shop;
using CoveredLot.Core.Tags;
using CoveredLot.Core.Testing;
using PuzzleCore;

namespace CoveredLot.Core.Tests.Support
{
    /// <summary>
    /// The player the picked design is drawn for, at home, with the captures' samples of the Daily Lot, the league beside it and
    /// the duels, of the shop, of the Daily Lot's prizes, of their lives, of their Insight, of their stats, or before one of the
    /// fails something can still save, or a level with a new kind of tag.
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
        public static Navigator InTheShop(TestSave save, ShopSample sample) =>
            Over(save, Desks.None.With(ShopSamples.DeskOf(sample)).With(ShopSamples.DailyOf(sample, new DiskLevelTexts())));

        /// <summary>The same over a shop of the test's own, without a Daily Lot.</summary>
        public static Navigator InTheShop(TestSave save, ShopDesk shop) => Over(save, Desks.None.With(shop));

        /// <summary>The player at home whose way to the Daily Lot's page leads past the card of a ground just earned.</summary>
        public static Navigator WithAPrize(PrizeSample sample) => Over(DailySamples.Save, PrizeSamples.DesksOf(sample, new DiskLevelTexts()));

        /// <summary>The player at home before the level the sample loses, with the shop whose store says what gold is worth.</summary>
        public static Navigator BeforeAFail(FailSample sample) => Over(FailSamples.SaveOf(sample), Desks.None.With(ShopSamples.DeskOf(ShopSample.Page)));

        /// <summary>The player at home before the sample's level, who knows every other kind of tag.</summary>
        public static Navigator BeforeANewTag(NewTagSample sample) =>
            Over(NewTagSamples.SaveOf(sample), Desks.None.With(NewTagSamples.DeskOf(sample)));

        internal static Navigator Over(TestSave save, Desks desks) => new(
            new MemorySaves(save),
            new RecordingCatalogues().Load,
            OwnerCode.Shipped,
            StoppedClock.Instance,
            NoAttemptLog.Instance,
            NoOfferBook.Instance,
            AnalystOnTheSpot.Instance,
            desks);

        public static Navigator WithLives(LivesSample sample) => WithLives(LivesSamples.DeskOf(sample));

        public static Navigator WithLives(LivesDesk lives) => new(
            new MemorySaves(LivesSamples.Save),
            new RecordingCatalogues().Load,
            OwnerCode.Shipped,
            StoppedClock.Instance,
            NoAttemptLog.Instance,
            NoOfferBook.Instance,
            AnalystOnTheSpot.Instance,
            Desks.None.With(lives));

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
