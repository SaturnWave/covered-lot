namespace CoveredLotCloud.Check
{
    /// <summary>
    /// The anonymous test player a live check makes: its id, which the player file keeps so the player can be deleted, its
    /// token, and its session token, with which it can be signed in again. Both tokens stay in memory, except the session
    /// token of a player kept for its week's close, which the close file holds (<see cref="KeptPlayers"/>). The console
    /// shows the id cut short and never a token.
    /// </summary>
    public sealed class TestPlayer
    {
        public TestPlayer(string id, string token, string session)
        {
            Id = id;
            Token = token;
            Session = session;
        }

        public string Id { get; }

        public string Token { get; }

        /// <summary>The session token, which signs the player in again (<see cref="UgsRest.SignInAsync"/>).</summary>
        public string Session { get; }

        /// <summary>The id cut to its first four characters, for the console.</summary>
        public string MaskedId => (Id.Length > 4 ? Id.Substring(0, 4) : Id) + "...";

        /// <summary>The text with this player's id cut short wherever it appears, as in an answer that names the player.</summary>
        public string Mask(string text) => text.Replace(Id, MaskedId, System.StringComparison.Ordinal);

        public override string ToString() => "test player " + MaskedId;
    }
}
