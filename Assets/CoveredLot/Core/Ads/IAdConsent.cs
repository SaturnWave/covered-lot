namespace CoveredLot.Core.Ads
{
    /// <summary>
    /// What the ad network asks of the player before it may show them ads (P15 item 5; K24). In Europe, the United Kingdom and
    /// Switzerland that is Google's own form, in Google's own look; elsewhere it asks nothing. Until the player has answered a
    /// form that is due, the network loads no ad.
    /// </summary>
    public interface IAdConsent
    {
        /// <summary>Whether the network's form waits for the player, ready to show at once.</summary>
        bool FormIsDue { get; }

        /// <summary>Whether the game must offer the player the way back to their answer (<see cref="ShowOptions"/>).</summary>
        bool HasOptions { get; }

        /// <summary>
        /// The game has started, and ads are near: the network asks its servers what this player must be asked, which Google wants
        /// at each start, and loads its ads as soon as it may. Nothing shows, and the network hears nothing of the game before.
        /// </summary>
        void Begin();

        /// <summary>Shows the form that is due, over the whole screen.</summary>
        void ShowForm();

        /// <summary>Shows the form anew, for the player to change their answer.</summary>
        void ShowOptions();
    }
}
