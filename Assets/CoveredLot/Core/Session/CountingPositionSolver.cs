using PuzzleCore;
using PuzzleCore.Jam;
using PuzzleCore.Search;

namespace CoveredLot.Core.Session
{
    /// <summary>
    /// Covered Lot's position solver for the fail analysis, counting what it answers (P12 item 10's debug overlay): the
    /// engine's measured solve on one level, whose answer is the game's solver's (LotPositionSolver answers with
    /// LotSolver.SolveFrom, which is SolveFromMeasured's Result), with the solves it ran and the nodes they visited since
    /// the last <see cref="Take"/>; a solve that ran out of its budget counts every node it visited, the budget plus one.
    /// One analysis uses it, on one thread.
    /// </summary>
    public sealed class CountingPositionSolver : IPositionSolver<LotState, Exit>
    {
        private readonly LotLevel _level;
        private int _solves;
        private int _nodes;

        public CountingPositionSolver(LotLevel level) => _level = level;

        public SolveResult<Exit> SolveFrom(in LotState state, NodeBudget budget)
        {
            Measured<SolveResult<Exit>> measured = LotSolver.SolveFromMeasured(_level, state, budget);
            _solves++;
            _nodes += measured.Nodes.Value;
            return measured.Result;
        }

        /// <summary>What the solves since the last take cost; the count starts again from none.</summary>
        public SolveCost Take()
        {
            var cost = new SolveCost(_solves, new NodeCount(_nodes));
            _solves = 0;
            _nodes = 0;
            return cost;
        }
    }
}
