using CoveredLot.Core.Online;
using PuzzleCore;

namespace CoveredLot.Core.Navigation
{
    /// <summary>
    /// The player choosing the sign beside their name, over the league's page: their own row, as the others see it, and the
    /// sign they have picked so far. Nothing is kept until they are done.
    /// </summary>
    public sealed class SignChoice
    {
        internal SignChoice(LeagueRow you, Option<PlayerSign> picked)
        {
            You = you;
            Picked = picked;
        }

        /// <summary>The player's row in the table that shows under the choice.</summary>
        public LeagueRow You { get; }

        /// <summary>The sign picked; None for none.</summary>
        public Option<PlayerSign> Picked { get; }
    }
}
