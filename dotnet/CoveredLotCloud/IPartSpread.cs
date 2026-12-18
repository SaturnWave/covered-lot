using System;

namespace CoveredLotCloud
{
    /// <summary>
    /// How a call's writes of a count kept in parts spread out (Q185), the day's figures' or a league period's join
    /// count's: the part it writes first, the part it moves to when another call wrote that part first, and how long it
    /// waits before that next try. <see cref="RandomPartSpread"/> is the module's; the tests set their own.
    /// </summary>
    public interface IPartSpread
    {
        /// <summary>The part a call writes first.</summary>
        PartNumber FirstPart();

        /// <summary>The part a call writes next when another call wrote the given part first: never the same part.</summary>
        PartNumber PartAfter(PartNumber busy);

        /// <summary>How long a call waits before its next try, after the given number of conflicts, counted from 1.</summary>
        TimeSpan PauseAfter(int conflicts);
    }
}
