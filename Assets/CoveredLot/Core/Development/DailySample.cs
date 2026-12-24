namespace CoveredLot.Core.Development
{
    /// <summary>How the day stands for the design's player in a sample of the Daily Lot (<see cref="DailySamples"/>). Closed set.</summary>
    public enum DailySample
    {
        /// <summary>A new player's: no day played, and the page not seen yet.</summary>
        FirstDay,

        /// <summary>The day's lot is not played yet.</summary>
        NotPlayed,

        /// <summary>The first try is open, with no move made.</summary>
        TryOpen,

        /// <summary>The first try solved the lot at par.</summary>
        Solved,

        /// <summary>The first try solved the lot with one bay more than par, for two stars.</summary>
        SolvedOverPar,

        /// <summary>The first try did not solve the lot.</summary>
        NotSolved,

        /// <summary>A later try solved it, with one bay more than par.</summary>
        SolvedLater,

        /// <summary>The day's lot is not played yet, and the phone has no connection.</summary>
        Offline,
    }
}
