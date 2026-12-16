namespace CoveredLotCloud.Check
{
    /// <summary>
    /// The anonymous test player a live check makes: its id, which the player file keeps so the player can be deleted, and
    /// its token, which stays in memory. The console shows the id cut short and never the token.
    /// </summary>
    public sealed class TestPlayer
    {
        public TestPlayer(string id, string token)
        {
            Id = id;
            Token = token;
        }

        public string Id { get; }

        public string Token { get; }

        /// <summary>The id cut to its first four characters, for the console.</summary>
        public string MaskedId => (Id.Length > 4 ? Id.Substring(0, 4) : Id) + "...";

        /// <summary>The text with this player's id cut short wherever it appears, as in an answer that names the player.</summary>
        public string Mask(string text) => text.Replace(Id, MaskedId, System.StringComparison.Ordinal);

        public override string ToString() => "test player " + MaskedId;
    }
}
