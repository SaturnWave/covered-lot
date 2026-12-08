using System;
using PuzzleCore;
using UnityEngine;

namespace CoveredLot.Client
{
    /// <summary>
    /// The way in to the game bot (CoveredLot.Bot), which the Client does not reference, as the bot's assembly is built only
    /// into the editor and development builds: that assembly gives <see cref="Starter"/> as the app loads, and GameRoot
    /// starts it for a launch that names the bot run (<see cref="Core.Development.DevRun.Bot"/>), before the install's play
    /// data opens, so the bot never touches the install's save or play data. A build without the bot gives none: a bot
    /// launch there logs an error and plays nothing.
    /// </summary>
    internal static class BotLaunch
    {
        /// <summary>What starts a bot run; None in a build that holds no bot.</summary>
        internal static Option<Action> Starter { get; set; } = Option.None<Action>();

        /// <summary>Starts the bot run, or logs an error when the build holds no bot.</summary>
        internal static void Start()
        {
            if (Starter.TryGet(out Action? start))
            {
                start();
                return;
            }

            Debug.LogError("The launch names the bot run, but this build holds no bot (CoveredLot.Bot), so nothing is played.");
        }
    }
}
