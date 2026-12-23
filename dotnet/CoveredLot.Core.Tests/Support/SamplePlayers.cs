using CoveredLot.Core.Daily;
using CoveredLot.Core.Development;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Session;
using CoveredLot.Core.Testing;
using PuzzleCore;

namespace CoveredLot.Core.Tests.Support
{
    /// <summary>The player the picked design is drawn for, at home, with the captures' samples of the Daily Lot, the league beside it and the duels.</summary>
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
                Option.Some(desk),
                Option.Some(LeagueSamples.DeskBeside(daily, desk)),
                Option.Some(DuelSamples.DeskOf(duels, new DiskLevelTexts())));
        }
    }
}
