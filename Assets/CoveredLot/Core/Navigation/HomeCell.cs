namespace CoveredLot.Core.Navigation
{
    /// <summary>How the home's strip shows a level's cell (Q181). Closed set.</summary>
    public enum HomeCell
    {
        /// <summary>The next level's cream cell, which a press plays, as PLAY does.</summary>
        Next,

        /// <summary>A level the player has passed, with the stars its wins earned, which a press plays again.</summary>
        Passed,

        /// <summary>A level the player has not reached, with a lock in its stars' place.</summary>
        Locked,
    }
}
