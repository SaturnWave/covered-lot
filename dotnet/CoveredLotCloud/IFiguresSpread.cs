using System;

namespace CoveredLotCloud
{
    /// <summary>
    /// How a call's writes of the day's figures spread out (Q185): the part it writes first, the part it moves to when
    /// another call wrote that part first, and how long it waits before that next try. <see cref="RandomFiguresSpread"/> is
    /// the module's; the tests set their own.
    /// </summary>
    public interface IFiguresSpread
    {
        /// <summary>The part a call writes first.</summary>
        FiguresPartNumber FirstPart();

        /// <summary>The part a call writes next when another call wrote the given part first: never the same part.</summary>
        FiguresPartNumber PartAfter(FiguresPartNumber busy);

        /// <summary>How long a call waits before its next try, after the given number of conflicts, counted from 1.</summary>
        TimeSpan PauseAfter(int conflicts);
    }
}
