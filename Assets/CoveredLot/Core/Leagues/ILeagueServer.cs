using System;
using CoveredLot.Core.Online;
using PuzzleCore;

namespace CoveredLot.Core.Leagues
{
    /// <summary>
    /// The game's module on Unity Cloud, as the league's desk asks it (docs/league-server.md). Each call answers once, on
    /// the game's thread, and may take seconds; no answer comes when the phone is offline, the sign-in failed or a service
    /// did.
    /// </summary>
    public interface ILeagueServer
    {
        /// <summary>
        /// Asks for the player's table of the week, and of the month too when it is wanted, with the results of closed
        /// periods they were not given before. It puts the player into this period's groups once a Daily Lot of theirs has
        /// counted, so it is never asked for a player who is not in the league. None is no answer.
        /// </summary>
        void GetLeague(bool withMonth, Action<Option<LeagueAnswer>> answered);

        /// <summary>Takes the player out of their groups; says whether it was done.</summary>
        void LeaveLeague(Action<bool> answered);

        /// <summary>Keeps the sign beside the player's name, or none; says whether it was done. The others in the league see it from the player's next table on.</summary>
        void ChooseSign(Option<PlayerSign> sign, Action<bool> answered);
    }
}
