namespace CoveredLot.Client
{
    /// <summary>The kind of build the game runs in (design section 9, U32). Closed set.</summary>
    public enum BuildKind
    {
        /// <summary>The version the store gives everyone.</summary>
        Release,

        /// <summary>
        /// The whole game as the store's players are to have it, in an APK the user hands to a few people before the store has
        /// it all: the store it sells through takes no money, and its ads only say that one would play, or are Google's for tests.
        /// </summary>
        Trial,

        /// <summary>The owner's, the only kind that shows the development line, the level list's culture button and the problem screen's lines.</summary>
        Development,
    }
}
