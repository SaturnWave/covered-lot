using System.Collections.Generic;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Session;
using NUnit.Framework;
using PuzzleCore;
using PuzzleCore.Jam;
using PuzzleCore.Rules;

namespace CoveredLot.Tests.EditMode
{
    /// <summary>Tap orders that lose a level, for the screen tests of what a fail offers.</summary>
    internal static class LosingTaps
    {
        /// <summary>The most sessions the search plays before it gives up.</summary>
        private const int MostTries = 20_000;

        /// <summary>
        /// The pieces, in order, whose exits lose the entry's level: the first order, depth first with the vehicles in their
        /// order, after which the engine fails the level. A level with none within the search fails the test.
        /// </summary>
        public static int[] For(CatalogueEntry entry)
        {
            var path = new List<PieceId>();
            int tries = 0;
            Assert.That(Search(entry, path, ref tries), Is.True, "whether a losing order was found");
            return path.ConvertAll(piece => (int)piece.Value).ToArray();
        }

        private static bool Search(CatalogueEntry entry, List<PieceId> path, ref int tries)
        {
            foreach (Vehicle vehicle in entry.Level.Vehicles)
            {
                if (++tries > MostTries)
                {
                    return false;
                }

                var probe = new GameSession(entry);
                foreach (PieceId piece in path)
                {
                    _ = probe.Tap(piece);
                }

                if (!(probe.Tap(vehicle.Id) is TapFeedback.Moved))
                {
                    continue;
                }

                path.Add(vehicle.Id);
                if (probe.Outcome is Outcome.Failed || (probe.Outcome is Outcome.InPlay && Search(entry, path, ref tries)))
                {
                    return true;
                }

                path.RemoveAt(path.Count - 1);
            }

            return false;
        }
    }
}
