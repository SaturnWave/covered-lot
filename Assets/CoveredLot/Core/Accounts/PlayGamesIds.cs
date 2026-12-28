namespace CoveredLot.Core.Accounts
{
    /// <summary>
    /// What Google knows the game by in Google Play Games (P15 item 7, Q114): the game's own id there, and that of the game's
    /// sign-in service, for which Google makes the player's codes. Both are of the user's account at Google, so this repository
    /// does not hold them: a build with Google Play Games gets them from the file of the user's details (tools/fill-blanks.sh).
    /// Google has none for trying it out, so any other build has none, and offers no link.
    /// </summary>
    public sealed partial class PlayGamesIds
    {
        private PlayGamesIds(string app, string server)
        {
            App = app;
            Server = server;
        }

        /// <summary>This build's; null in a build without. Not an Option, as the editor's build code reads it, which knows none of the engine's types.</summary>
        public static PlayGamesIds? OfThisBuild { get; } = Read();

        /// <summary>The game's, which the build's manifest must name: a number, as the Play Console shows it.</summary>
        public string App { get; }

        /// <summary>That of the game's sign-in service, whose secret only that service has.</summary>
        public string Server { get; }

        private static PlayGamesIds? Read()
        {
            string app = string.Empty;
            string server = string.Empty;
            Fill(app: ref app, server: ref server);
            return app.Length > 0 && server.Length > 0 ? new PlayGamesIds(app, server) : null;
        }

        /// <summary>Puts them in place, as <see cref="Copy"/>'s does the details of the texts: the same C# file holds both.</summary>
        static partial void Fill(ref string app, ref string server);
    }
}
