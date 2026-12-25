namespace CoveredLot.Core.Online
{
    /// <summary>
    /// Whether the player has to update the game to play online again (docs/server-versions.md): some never do, and one day the
    /// servers no longer have what an old version asks for. The phone hears of it from the answer to a call
    /// (<see cref="ModuleRefusal"/>) and remembers it until the game is started again, as an update starts it. The levels need no
    /// server and go on.
    /// </summary>
    public sealed class UpdateDesk
    {
        public bool IsNeeded { get; private set; }

        /// <summary>The servers no longer have what this version of the game asks for.</summary>
        public void GameIsTooOld() => IsNeeded = true;
    }
}
