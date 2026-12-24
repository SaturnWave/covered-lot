namespace CoveredLot.Core.Development
{
    /// <summary>How the lives of the design's player stand in a sample of the home screen (<see cref="LivesSamples"/>). Closed set.</summary>
    public enum LivesSample
    {
        /// <summary>Four of the six, with no card open.</summary>
        FourHeld,

        /// <summary>None, the next back in 25 minutes, and the player asked for their next level: the card offers an ad.</summary>
        NoneHeld,

        /// <summary>The same once no ad can be offered.</summary>
        NoAdLeft,

        /// <summary>One came back while the card was open.</summary>
        OneBack,
    }
}
