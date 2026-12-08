using System;
using System.Collections.Generic;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Session;
using PuzzleCore;
using PuzzleCore.Jam;
using PuzzleCore.Rules;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests.Support
{
    /// <summary>Tap orders that lose a level, for the tests of what a fail offers.</summary>
    internal static class LosingOrders
    {
        /// <summary>The most sessions the search plays before it gives up.</summary>
        private const int MostTries = 20_000;

        /// <summary>
        /// A tap order that loses the entry's level: the first, depth first with the vehicles in their order, after which the
        /// engine fails the level. A level with none within the search throws.
        /// </summary>
        public static IReadOnlyList<PieceId> For(CatalogueEntry entry) => From(entry, _ => { });

        /// <summary>
        /// A tap order that loses the entry's level from where <paramref name="start"/> takes a new session of it (an
        /// attempt that went on from a fail, say): the first, depth first as <see cref="For"/>. None within the search throws.
        /// </summary>
        public static IReadOnlyList<PieceId> From(CatalogueEntry entry, Action<GameSession> start)
        {
            var path = new List<PieceId>();
            int tries = 0;
            return Search(entry, start, path, ref tries) ? path : throw new XunitException("No losing order was found for " + CatalogueDescriptions.Entry(entry) + ".");
        }

        /// <summary>Plays the order on the session, one tap a vehicle.</summary>
        public static void Play(GameSession session, IReadOnlyList<PieceId> order)
        {
            foreach (PieceId piece in order)
            {
                _ = session.Tap(piece);
            }
        }

        private static bool Search(CatalogueEntry entry, Action<GameSession> start, List<PieceId> path, ref int tries)
        {
            foreach (Vehicle vehicle in entry.Level.Vehicles)
            {
                if (++tries > MostTries)
                {
                    return false;
                }

                var probe = new GameSession(entry);
                start(probe);
                Play(probe, path);
                if (!(probe.Tap(vehicle.Id) is TapFeedback.Moved))
                {
                    continue;
                }

                path.Add(vehicle.Id);
                if (probe.Outcome is Outcome.Failed || (probe.Outcome is Outcome.InPlay && Search(entry, start, path, ref tries)))
                {
                    return true;
                }

                path.RemoveAt(path.Count - 1);
            }

            return false;
        }
    }
}
