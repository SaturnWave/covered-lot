using System;
using CoveredLot.Core.Daily;
using CoveredLot.Core.Duels;
using CoveredLot.Core.Leagues;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Testing;
using PuzzleCore;
using SharedClient;

namespace CoveredLot.Core.Tests.Support
{
    /// <summary>The game of an owner whose duels run against the module's own code in memory, with neither a Daily Lot nor a league.</summary>
    internal static class DuelNavigators
    {
        private static readonly OwnerCode TestOwner = new(OwnerCode.Sha256Of("TESTOWNER2345678"));

        /// <summary>The game as it starts with this save, the phone's clock on UTC and at the server's time.</summary>
        /// <param name="books">The phone's book of duels; None for a game that has no duels.</param>
        public static Navigator Started(ModuleDuelServer server, Option<MemoryDuelBooks> books, MemorySaves saves, Action screenUpdated) => new(
            saves,
            new RecordingCatalogues().Load,
            TestOwner,
            new ManualClock(0),
            new RecordingAttemptLog(),
            new RecordingOfferBook(),
            new LaterAnalyst(),
            Option.None<DailyDesk>(),
            Option.None<LeagueDesk>(),
            books.TryGet(out MemoryDuelBooks? kept) ? Option.Some(DeskOver(server, kept)) : Option.None<DuelDesk>())
        {
            ScreenUpdated = screenUpdated,
        };

        private static DuelDesk DeskOver(ModuleDuelServer server, MemoryDuelBooks books) => new(
            books,
            server,
            () => new UtcInstant(server.Now.ToUnixTimeSeconds()),
            moment => new LocalMoment(moment, secondsAheadOfUtc: 0),
            new ManualClock(0));
    }
}
