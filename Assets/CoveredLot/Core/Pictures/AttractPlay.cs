using System.Collections.Generic;
using CoveredLot.Core.Catalogue;
using PuzzleCore;
using PuzzleCore.Jam;
using PuzzleCore.Search;

namespace CoveredLot.Core.Pictures
{
    /// <summary>
    /// The order the home screen's attract lot plays its level in (Covered Lot v2: the prototype's attract, which plays
    /// Level 1 along its par order): the pieces of the winning path the engine's peak-par search finds within its default
    /// budget, so the lot clears at its par every time it plays. None when the search finds no path within the budget.
    /// </summary>
    public static class AttractPlay
    {
        public static Option<ReadOnlyArray<PieceId>> OrderOf(CatalogueEntry entry)
        {
            if (!(LotSolver.PeakPar(entry.Level, entry.Level.Bays.AsCapacity, LotBudgets.PeakPar) is PeakParResult.Found found))
            {
                return Option.None<ReadOnlyArray<PieceId>>();
            }

            var order = new List<PieceId>();
            foreach (Exit exit in found.Path)
            {
                order.Add(exit.Piece);
            }

            return Option.Some(ReadOnlyArray.CopyOf(order));
        }
    }
}
