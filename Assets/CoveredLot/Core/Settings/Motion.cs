namespace CoveredLot.Core.Settings
{
    /// <summary>
    /// How the game's motions play (U18's reduce motion): in full, or reduced, where a motion lasts at most 120 ms, the stage
    /// fades in place of flights, and pages, cards and toasts fade in place of growing, sliding and dropping in.
    /// </summary>
    public enum Motion
    {
        Full,
        Reduced,
    }
}
