namespace CoveredLot.Core.Development
{
    /// <summary>How a listed level can fail the par-path replay (P12's gate). Closed set.</summary>
    public enum ParPathFailure
    {
        /// <summary>The engine's peak-par search gave no par path: it found the level unwinnable, or its node budget ran out.</summary>
        NoParPath,

        /// <summary>The level's session had not been won once the par path's last tap was played.</summary>
        NotWon,

        /// <summary>The par path won the level, but the most bays it used at once are not the level's par.</summary>
        PeakDiffers,
    }
}
