namespace CoveredLot.Core.Development
{
    /// <summary>Whose stats a sample shows (<see cref="StatsSamples"/>). Closed set.</summary>
    public enum StatsSample
    {
        /// <summary>The design's player: 33 levels passed, 12 of them covered, and 23 days solved.</summary>
        Player,

        /// <summary>A player of eight levels, to whom no covered level and no Daily Lot has come yet.</summary>
        NewPlayer,

        /// <summary>The design's player had they never solved a Daily Lot.</summary>
        NoDaySolved,
    }
}
