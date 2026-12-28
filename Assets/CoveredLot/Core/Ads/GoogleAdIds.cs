namespace CoveredLot.Core.Ads
{
    /// <summary>
    /// What Google knows the game's ads by (P15 item 5): the app's id at AdMob, and those of its two ad units. The game's own are
    /// of the user's account there, so this repository does not hold them: a release build with Google's ads gets them from the
    /// file of the user's details (tools/fill-blanks.sh). Any other build has Google's for trying ads out, which bring ads that
    /// are marked as tests, that nobody pays for and that may be pressed.
    /// </summary>
    public sealed partial class GoogleAdIds
    {
        private static readonly GoogleAdIds ForTests =
            new("ca-app-pub-3940256099942544~3347511713", "ca-app-pub-3940256099942544/1033173712", "ca-app-pub-3940256099942544/5224354917");

        private GoogleAdIds(string app, string betweenLevels, string rewarded)
        {
            App = app;
            BetweenLevels = betweenLevels;
            Rewarded = rewarded;
        }

        /// <summary>This build's.</summary>
        public static GoogleAdIds OfThisBuild { get; } = Read();

        /// <summary>The app's id, which the build's manifest must name: without it Google's library stops the game at its start.</summary>
        public string App { get; }

        /// <summary>The unit of the ads that come between two levels.</summary>
        public string BetweenLevels { get; }

        /// <summary>The unit of the ads that the player chooses to watch.</summary>
        public string Rewarded { get; }

        /// <summary>Whether they are Google's for trying ads out, and not the game's own.</summary>
        public bool AreForTests => ReferenceEquals(this, ForTests);

        private static GoogleAdIds Read()
        {
            string app = string.Empty;
            string betweenLevels = string.Empty;
            string rewarded = string.Empty;
            Fill(app: ref app, betweenLevels: ref betweenLevels, rewarded: ref rewarded);
            return app.Length > 0 && betweenLevels.Length > 0 && rewarded.Length > 0 ? new GoogleAdIds(app, betweenLevels, rewarded) : ForTests;
        }

        /// <summary>Puts the game's own in place, as <see cref="Copy"/>'s does the details of the texts: the same C# file holds both.</summary>
        static partial void Fill(ref string app, ref string betweenLevels, ref string rewarded);
    }
}
