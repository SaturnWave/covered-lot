namespace CoveredLot.Core.Development
{
    /// <summary>A fail that something can still save, whose card the picked design draws (<see cref="FailSamples"/>). Closed set.</summary>
    public enum FailSample
    {
        /// <summary>One more bay, a rewind of up to three moves and an ad can still win, and the player's gold pays for either.</summary>
        EveryRescue,

        /// <summary>The same with too little gold for either.</summary>
        TooLittleGold,

        /// <summary>One more bay wins nothing here; a rewind of up to two moves does, and an ad brings one.</summary>
        RewindAlone,

        /// <summary>The same fail, whose ad brings the rewind once it has played.</summary>
        EarnedRewind,

        /// <summary>One of the free bays of the first levels.</summary>
        FreeBay,
    }
}
