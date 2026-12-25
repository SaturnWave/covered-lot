using System;
using CoveredLot.Core.Accounts;
using CoveredLot.Core.Daily;
using CoveredLot.Core.Duels;
using CoveredLot.Core.Leagues;
using CoveredLot.Core.Online;
using CoveredLot.Core.Progress;
using PuzzleCore;
using SharedClient.Analytics;

namespace CoveredLot.Core.Navigation
{
    /// <summary>
    /// The player's account online (Q114): the settings show its code, by which it is found when the player asks for the
    /// deletion of their data outside the game, and can have all that the servers hold of them deleted (Q115,
    /// <see cref="DeleteOnlineData"/>). What the phone counts itself, the levels, the gold and the days, stays.
    /// </summary>
    public sealed partial class Navigator
    {
        /// <summary>The player's account online; None for a navigator made without one.</summary>
        private readonly Option<AccountDesk> _account;

        /// <summary>What the phone knows of an update that the servers wait for; None for a navigator made without one.</summary>
        private readonly Option<UpdateDesk> _update;

        /// <summary>The code of the player's account online; None while the servers hold nothing of them, when the settings have nothing to delete.</summary>
        public Option<PlayerCode> OnlineCode => _account.TryGet(out AccountDesk? desk) ? desk.Code : Option.None<PlayerCode>();

        /// <summary>
        /// Whether the servers no longer have what this version of the game asks for: every page that needs them then waits for
        /// an update.
        /// </summary>
        public bool NeedsUpdate => _update.TryGet(out UpdateDesk? desk) && desk.IsNeeded;

        /// <summary>Whether a deletion of the player's online data is on its way.</summary>
        public bool IsDeletingOnlineData => _account.TryGet(out AccountDesk? desk) && desk.IsDeleting;

        /// <summary>
        /// Deletes all that the servers hold of the player, and says whether it is gone. A deletion that had no answer on the way
        /// may have deleted a part, and goes on from there when the player asks again; it is never asked for without them. While
        /// one is on its way, while their Google Play Games is being connected, or for a navigator with no account, it changes
        /// nothing.
        /// </summary>
        public void DeleteOnlineData(Action<bool> answered)
        {
            if (_account.TryGet(out AccountDesk? desk) && !IsConnecting)
            {
                desk.Delete(answered);
            }
        }

        private void Follow(AccountDesk desk)
        {
            desk.DataDeleted = OnlineDataDeleted;
            desk.CanBeginAnew = () => Screen is AppScreen.Home;
        }

        /// <summary>The player comes to the game, which looks whether their account is still there.</summary>
        private void ComesToTheAccount()
        {
            if (_account.TryGet(out AccountDesk? desk))
            {
                desk.ComesToTheFront();
            }
        }

        /// <summary>The player is home, where what the phone keeps of an account can begin anew when it was found to be no more.</summary>
        private void ComesHomeToTheAccount()
        {
            if (_account.TryGet(out AccountDesk? desk))
            {
                desk.BeginAnewIfItIsGone();
            }
        }

        /// <summary>Makes calls that no step of the player's asked for, which make no account for them (<see cref="AccountDesk.CallUnasked"/>).</summary>
        private void Unasked(Action calls)
        {
            if (_account.TryGet(out AccountDesk? desk))
            {
                desk.CallUnasked(calls);
            }
            else
            {
                calls();
            }
        }

        /// <summary>
        /// The servers hold nothing of the player any more, at a wish they told the game or outside it: the desks that play over
        /// them begin anew, and home's tickets with them.
        /// </summary>
        private void OnlineDataDeleted()
        {
            if (_daily.TryGet(out DailyDesk? daily))
            {
                daily.OnlineDataDeleted();
            }

            if (_league.TryGet(out LeagueDesk? league))
            {
                league.OnlineDataDeleted();
            }

            if (_duels.TryGet(out DuelDesk? duels))
            {
                duels.OnlineDataDeleted();
            }

            if (_progress.TryGet(out ProgressDesk? progress))
            {
                progress.OnlineDataDeleted();
            }

            // The settings lie over the home screen, or over the owner's level list, which shows nothing of it.
            if (Screen is AppScreen.Home)
            {
                Show(HomeScreen(), EndedBy.Quit);
                ScreenUpdated();
            }
        }
    }
}
