namespace CoveredLot.Core.Development
{
    /// <summary>
    /// Why a golden record did not replay as the engine pins it, in the order <see cref="EngineSmoke"/> checks: the first
    /// that holds is the record's. Closed set.
    /// </summary>
    public enum SmokeFailure
    {
        /// <summary>The Example, the board every golden record plays, did not read or load.</summary>
        ExampleNotLoaded,

        /// <summary>The host holds no text for the record.</summary>
        RecordMissing,

        /// <summary>The text is not a pc-record the engine reads.</summary>
        RecordUnreadable,

        /// <summary>The record names another pack, level or level text than the Example's.</summary>
        OtherLevel,

        /// <summary>The replay gives another verdict.</summary>
        VerdictDiffers,

        /// <summary>The replay gives the verdict, but another number of events.</summary>
        EventsDiffer,

        /// <summary>The replay gives the verdict and the events, but ends in another state.</summary>
        FinalStateDiffers,
    }
}
