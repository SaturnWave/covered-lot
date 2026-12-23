namespace CoveredLot.Client
{
    /// <summary>
    /// Texts that stay in the game: for the tests and the captures run, which must neither read nor change what the person at
    /// the computer has copied.
    /// </summary>
    public sealed class GameOnlySharing : IPhoneSharing
    {
        public string Copied { get; private set; } = string.Empty;

        /// <summary>The text shared last; empty before any is.</summary>
        public string Shared { get; private set; } = string.Empty;

        public void Copy(string text) => Copied = text;

        public void Share(string title, string text) => Shared = text;
    }
}
