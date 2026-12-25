namespace CoveredLotCloud
{
    /// <summary>
    /// How the names of all that the module stores begin (docs/live-server.md). The same code is built into two modules:
    /// CoveredLotCloud, the tests', whose names begin with "test-", and CoveredLotLive, the players', whose names begin with
    /// "live-". So no test meets what a player did, and no player meets a bot. One account can have data in both: a tester's,
    /// whose trial build and store version are linked with the same Google Play Games.
    /// </summary>
    public static class StoredNames
    {
#if COVEREDLOT_LIVE
        /// <summary>The start of every name of this module's.</summary>
        public const string Start = "live-";

        /// <summary>The start of every name of the other module's.</summary>
        public const string OtherStart = "test-";

        /// <summary>
        /// The start of the keys that an index searches. An index goes over the items of both modules, so each module searches
        /// keys of its own.
        /// </summary>
        public const string IndexedStart = Start;
#else
        /// <summary>The start of every name of this module's.</summary>
        public const string Start = "test-";

        /// <summary>The start of every name of the other module's.</summary>
        public const string OtherStart = "live-";

        /// <summary>
        /// The start of the keys that an index searches. An index goes over the items of both modules, so each module searches
        /// keys of its own. The tests' have none: they are from before there was a second module.
        /// </summary>
        public const string IndexedStart = "";
#endif
    }
}
