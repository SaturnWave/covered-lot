namespace CoveredLot.Core.Settings
{
    /// <summary>
    /// How the stage's motions play (U18's reduce motion): in full, the default, or reduced, where a motion lasts at most
    /// 120 ms and the stage fades in place of flights.
    /// </summary>
    public enum Motion
    {
        Full,
        Reduced,
    }
}
