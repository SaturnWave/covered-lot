using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Session;
using CoveredLotCloud;
using PuzzleCore;
using PuzzleCore.Packs;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests.Support
{
    /// <summary>
    /// Boards of the hidden pools for the tests, made from the levels the game ships, so that no board's text is
    /// written into a test (tools/scan-before-push.sh refuses one outside the places the game keeps its levels'
    /// texts).
    /// </summary>
    internal static class PoolBoards
    {
        /// <summary>Found once for all the tests, as the search tries every play of the levels that miss a number of stars.</summary>
        private static readonly Lazy<PoolBoard> CoveredBoard = new(() => Board(ShippedCatalogue.Listed().ToList().FindIndex(listed =>
            listed.Entry.Level.Vehicles.Any(vehicle => new GameSession(listed.Entry).IsShownCovered(vehicle.Id))
            && new[] { StarRating.One, StarRating.Two, StarRating.Three }.All(stars => WinningOrders.HasOneWith(stars, listed.Entry)))));

        /// <summary>The level text the game ships for a listed level, and the listing.</summary>
        public static (string Text, PresentationLevel Listed) Shipped(int index)
        {
            PresentationLevel listed = ShippedLevels.Listed()[index];
            return (ShippedLevels.Text(listed.Level.Value), listed);
        }

        /// <summary>The board of the shipped level at the index, with the par its listing gives.</summary>
        public static PoolBoard Board(int index)
        {
            (string text, PresentationLevel listed) = Shipped(index);
            return PoolBoard.Of(text, ParOf(listed));
        }

        /// <summary>The board of the first shipped level that has a covered vehicle and can be won with one star, with two and with three.</summary>
        public static PoolBoard WithACover() => CoveredBoard.Value;

        /// <summary>The boards of the first shipped levels, one per level, in their order.</summary>
        public static IReadOnlyList<PoolBoard> Boards(int count) => Enumerable.Range(0, count).Select(Board).ToList();

        public static PeakPar ParOf(PresentationLevel listed) =>
            listed.Grade.Plan.PeakPar.TryGet(out CapacityCount bays)
                ? new PeakPar(bays)
                : throw new XunitException(listed.Level.Value + " is listed with no par.");

        public static PeakPar Par(int bays) => new(new CapacityCount(bays));
    }
}
