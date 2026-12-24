using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Session;
using PuzzleCore;
using PuzzleCore.Jam;
using PuzzleCore.Rules;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests.Support
{
    /// <summary>Tap orders that win a level with a given number of stars, for the tests of what the stars bring.</summary>
    internal static class WinningOrders
    {
        /// <summary>The most positions the search looks at before it gives up.</summary>
        private const int MostPositions = 200_000;

        /// <summary>
        /// A tap order that wins the entry's level with exactly these stars: with par's bays in use at most for three, and one
        /// or two bays more for two or for one. A level with none within the search throws.
        /// </summary>
        public static IReadOnlyList<PieceId> With(StarRating stars, CatalogueEntry entry)
        {
            Search search = For(stars, entry);
            return search.FindsAWin()
                ? search.Order
                : throw new XunitException("No order was found that wins " + CatalogueDescriptions.Entry(entry) + " with the stars " + stars + ".");
        }

        /// <summary>Whether the search finds an order that wins the entry's level with exactly these stars: a par close to the bays leaves no room for one star.</summary>
        public static bool HasOneWith(StarRating stars, CatalogueEntry entry) => For(stars, entry).FindsAWin();

        private static Search For(StarRating stars, CatalogueEntry entry) => new(entry.Level, entry.PeakPar.Bays.Value + (StarRating.Three - stars));

        /// <summary>A depth-first search for an order that has so many bays in use at some time, never more, and wins.</summary>
        private sealed class Search
        {
            private readonly JamRules _rules;
            private readonly int _peak;
            private readonly List<PieceId> _order = new();

            /// <summary>The positions looked at, by the vehicles gone, which alone settle the bays, and whether the peak was reached.</summary>
            private readonly HashSet<(uint Exited, bool IsReached)> _seen = new();

            public Search(LotLevel level, int peak)
            {
                _rules = new JamRules(level);
                _peak = peak;
            }

            public IReadOnlyList<PieceId> Order => _order;

            public bool FindsAWin() => WinsFrom(_rules.Start, isReached: false);

            private bool WinsFrom(LotState state, bool isReached)
            {
                if (_rules.Evaluate(state) is Outcome.Won)
                {
                    return isReached;
                }

                if (_seen.Count == MostPositions || !_seen.Add((state.Exited, isReached)))
                {
                    return false;
                }

                int inUse = state.OccupiedSlots + 1;
                bool isReachedNow = isReached || inUse == _peak;
                foreach ((PieceId piece, LotState next) in MovesFrom(state, fillsFirst: !isReached))
                {
                    _order.Add(piece);
                    if (inUse <= _peak && WinsFrom(next, isReachedNow))
                    {
                        return true;
                    }

                    _order.RemoveAt(_order.Count - 1);
                }

                return false;
            }

            /// <summary>The moves that do not lose at once: those that leave the most bays in use first, to come to the peak, or the least.</summary>
            private IEnumerable<(PieceId Piece, LotState Next)> MovesFrom(LotState state, bool fillsFirst)
            {
                var exits = new List<Exit>();
                _rules.AppendLegalMoves(state, exits);
                List<(PieceId Piece, LotState Next)> moves = exits
                    .Select(exit => (exit.Piece, Next: After(state, exit)))
                    .Where(move => _rules.Evaluate(move.Next) is not Outcome.Failed)
                    .ToList();

                return moves.OrderBy(move => fillsFirst ? -move.Next.OccupiedSlots : move.Next.OccupiedSlots);
            }

            private LotState After(LotState state, Exit exit) =>
                _rules.TryApply(state, exit) is MoveResult<LotState, ExitRejection>.Applied applied
                    ? applied.Next
                    : throw new XunitException("The engine refuses a move it lists.");
        }
    }
}
