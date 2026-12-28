using System;

namespace CoveredLot.EditorTools
{
    /// <summary>What a build may hold of Google's: each part is a library that is left out of every build not asked to hold it (<see cref="GooglePartsInBuild"/>).</summary>
    [Flags]
    public enum GoogleParts
    {
        None = 0,

        /// <summary>Google Play's billing, for the shop (P15 item 6, Q236).</summary>
        Billing = 1,

        /// <summary>Google's ads, with its library that asks for the player's consent (P15 item 5).</summary>
        Ads = 2,

        /// <summary>Google Play Games, for the link of the player's account with it (P15 item 7, Q114).</summary>
        PlayGames = 4,
    }
}
