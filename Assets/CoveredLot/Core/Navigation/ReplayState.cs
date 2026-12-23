using CoveredLot.Core.Duels;

namespace CoveredLot.Core.Navigation
{
    /// <summary>What the page of a replay has to show. Closed set.</summary>
    public abstract class ReplayState
    {
        private ReplayState()
        {
        }

        /// <summary>The server is being asked for the duel's tries.</summary>
        public sealed class Asked : ReplayState
        {
            internal Asked()
            {
            }
        }

        /// <summary>No answer came.</summary>
        public sealed class NoAnswer : ReplayState
        {
            internal NoAnswer()
            {
            }
        }

        /// <summary>The try is kept no more: its days are over, or its player has just deleted their data.</summary>
        public sealed class Gone : ReplayState
        {
            internal Gone()
            {
            }
        }

        /// <summary>The player watches the try.</summary>
        public sealed class Given : ReplayState
        {
            internal Given(Watching watching) => Watching = watching;

            public Watching Watching { get; }
        }
    }
}
