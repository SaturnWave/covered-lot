using System;
using CoveredLot.Core.Accounts;
using CoveredLot.Core.Progress;
using CoveredLot.Core.Testing;
using PuzzleCore;

namespace CoveredLot.Core.Navigation
{
    /// <summary>
    /// The player's Google Play Games, which they can connect in the settings (Q114, docs/play-games.md, <see cref="ConnectDesk"/>):
    /// once it is, their phones share a copy of their progress (<see cref="ProgressDesk"/>). Whoever plays something else than
    /// the campaign has no copy, and so nothing to connect.
    /// </summary>
    public sealed partial class Navigator
    {
        /// <summary>The desk that connects it; None for a navigator made without one.</summary>
        private readonly Option<ConnectDesk> _connect;

        /// <summary>How it stands with the player's Google Play Games; None for a game or a player that has nothing to connect.</summary>
        public Option<PlayGamesLink> PlayGames
        {
            get
            {
                if (!OpenConnect.TryGet(out ConnectDesk? connect) || !OpenProgress.TryGet(out ProgressDesk? progress))
                {
                    return Option.None<PlayGamesLink>();
                }

                PlayGamesLink link = progress.IsLinked ? PlayGamesLink.Connected : PlayGamesLink.NotConnected;
                return Option.Some(connect.IsConnecting ? PlayGamesLink.OnItsWay : link);
            }
        }

        /// <summary>
        /// Connects the player's Google Play Games, and says what it came to. While that is on its way already, while their online
        /// data is deleted, or where there is nothing to connect, it changes nothing.
        /// </summary>
        public void ConnectPlayGames(Action<ConnectEnd> ended)
        {
            if (OpenConnect.TryGet(out ConnectDesk? desk))
            {
                desk.Connect(ended);
            }
        }

        /// <summary>
        /// The player, whom the wish to connect has found to have two names (<see cref="ConnectEnd.TwoNames"/>), goes on as the one
        /// they had before. The name they have on this phone goes, with its duels and its league points.
        /// </summary>
        public void GoOnAsBefore(Action<ConnectEnd> ended)
        {
            if (OpenConnect.TryGet(out ConnectDesk? desk))
            {
                desk.Switch(ended);
            }
        }

        private Option<ConnectDesk> OpenConnect => OpenProgress.HasValue ? _connect : Option.None<ConnectDesk>();

        /// <summary>Whether the player's account is being linked, when nothing else may change it.</summary>
        private bool IsConnecting => _connect.TryGet(out ConnectDesk? desk) && desk.IsConnecting;

        private void Follow(ConnectDesk desk) => desk.Connected = () =>
        {
            if (OpenProgress.TryGet(out ProgressDesk? progress) && SaveNow.TryGet(out TestSave? save))
            {
                Unasked(() => progress.Linked(save));
            }
        };
    }
}
