using System;
using PuzzleCore;

namespace CoveredLot.Core.Session
{
    /// <summary>
    /// What a part of the engine's fail analysis cost (P12 item 10's debug overlay): how many of the level's solves it ran,
    /// and the search nodes they visited, all told. A part that needs no solve ran none and visited none: a near miss with
    /// no spare to add, a rewind reach with no move to take back, a fail cause on the attempt's first move.
    /// </summary>
    public sealed class SolveCost
    {
        public SolveCost(int solves, NodeCount nodes)
        {
            if (solves < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(solves), solves, "A count of solves is never negative.");
            }

            if (solves == 0 && nodes.Value != 0)
            {
                throw new ArgumentException("With no solve, no node is visited.", nameof(nodes));
            }

            Solves = solves;
            Nodes = nodes;
        }

        /// <summary>How many solves ran.</summary>
        public int Solves { get; }

        /// <summary>The search nodes the solves visited, all told.</summary>
        public NodeCount Nodes { get; }
    }
}
