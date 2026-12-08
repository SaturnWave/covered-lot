namespace CoveredLot.Core.Navigation
{
    /// <summary>
    /// What giving up the level in play does to a tester's next level (Q88), which the leave card's line tells them. The
    /// owner, who picks any level from the list, and a tester on a level that is not their next have nothing to be told.
    /// </summary>
    public enum ConcedeNext
    {
        /// <summary>Nothing changes: the owner's level, a level that is not the tester's next, or none that can be given up.</summary>
        Unchanged,

        /// <summary>The tester's next level, another after it: giving it up makes that one next, as a win does.</summary>
        TheLevelAfter,

        /// <summary>The tester's last level: giving it up plays every level, so the test is over, as after a win of it.</summary>
        AllPlayed,
    }
}
