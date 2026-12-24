using CoveredLot.Core.Session;
using PuzzleCore;
using PuzzleCore.Jam;
using PuzzleCore.Rules;
using Xunit;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests.Support
{
    /// <summary>Plays of a whole lot, for the tests of what comes of one.</summary>
    internal static class LotPlays
    {
        private static readonly NodeBudget Budget = new(500_000);

        /// <summary>A winning order of the level that has no more bays in use at once than its par.</summary>
        public static ReadOnlyArray<Exit> ParPathOf(LotLevel level) =>
            LotSolver.PeakPar(level, level.Bays.AsCapacity, Budget) is PeakParResult.Found found
                ? found.Path
                : throw new XunitException("The engine finds no winning order.");

        /// <summary>Plays the session on along its level's par path, from as many moves as it has made of it, to the win.</summary>
        public static void WinAtPar(GameSession session)
        {
            ReadOnlyArray<Exit> path = ParPathOf(session.Entry.Level);
            for (int move = session.MovesMade.Value; move < path.Count; move++)
            {
                _ = session.Tap(path[move].Piece);
            }

            Assert.IsType<Outcome.Won>(session.Outcome);
        }

        /// <summary>Plays a session that has made no move to a win with exactly these stars.</summary>
        public static void WinWith(StarRating stars, GameSession session)
        {
            foreach (PieceId piece in WinningOrders.With(stars, session.Entry))
            {
                Assert.IsType<TapFeedback.Moved>(session.Tap(piece));
            }

            Assert.IsType<Outcome.Won>(session.Outcome);
            Assert.Equal(stars, Stars.For(session.Peak, session.Entry.PeakPar));
        }

        /// <summary>Plays the first moves of the level's par path on a session that has made none.</summary>
        public static void PlayTheFirst(int moves, GameSession session)
        {
            ReadOnlyArray<Exit> path = ParPathOf(session.Entry.Level);
            for (int move = 0; move < moves; move++)
            {
                Assert.IsType<TapFeedback.Moved>(session.Tap(path[move].Piece));
            }
        }

        /// <summary>Plays a session that has made no move to the level's loss.</summary>
        public static void Lose(GameSession session)
        {
            LosingOrders.Play(session, LosingOrders.For(session.Entry));
            Assert.IsType<Outcome.Failed>(session.Outcome);
        }
    }
}
