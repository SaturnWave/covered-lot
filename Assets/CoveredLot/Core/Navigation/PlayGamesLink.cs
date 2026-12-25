namespace CoveredLot.Core.Navigation
{
    /// <summary>How it stands with the player's Google Play Games, as the settings show it. Closed set.</summary>
    public enum PlayGamesLink
    {
        /// <summary>It is not connected, and the player can have it so.</summary>
        NotConnected,

        /// <summary>The player has asked for it, and it is on its way.</summary>
        OnItsWay,

        /// <summary>It is connected, and keeps up a copy of their progress.</summary>
        Connected,
    }
}
