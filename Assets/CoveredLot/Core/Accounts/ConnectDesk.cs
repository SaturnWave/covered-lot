using System;
using CoveredLot.Core.Online;
using CoveredLot.Core.Progress;
using PuzzleCore;

namespace CoveredLot.Core.Accounts
{
    /// <summary>
    /// Connects the player's Google Play Games when they ask for it (Q114, Q195, docs/play-games.md): from then on it is linked
    /// with their account online, by which their other phones find it.
    /// <list type="bullet">
    /// <item><description>A phone without an account is signed in to the one that Google Play Games is linked with, or to a new
    /// one.</description></item>
    /// <item><description>An account of the phone's is linked, or was already.</description></item>
    /// <item><description>When Google Play Games is linked with another account, from an earlier phone, one of the two goes. The
    /// one that has a name stays; when both have one the player says which (<see cref="Switch"/>), and when neither has, the
    /// earlier one stays.</description></item>
    /// </list>
    /// The progress is lost in none of these: what the phone has stays on it, and what is kept in an account that goes is
    /// brought into the one that stays before. A wish that had no answer on the way goes on from there when the player asks again.
    /// </summary>
    public sealed class ConnectDesk
    {
        /// <summary>How often one wish settles which of two accounts stays. Once is enough, unless another phone links one just then.</summary>
        private const int MostTimesSettled = 2;

        private readonly IPlayGames _playGames;
        private readonly ILinkServer _server;
        private readonly AccountDesk _account;
        private readonly CallGate _gate;

        /// <summary>Who hears what the wish on its way came to; None while there is none.</summary>
        private Option<Action<ConnectEnd>> _ended = Option.None<Action<ConnectEnd>>();

        private int _timesSettled;

        /// <param name="playGames">Google Play Games on the phone.</param>
        /// <param name="server">The game's servers.</param>
        /// <param name="account">The phone's account.</param>
        /// <param name="gate">The gate by which every other call to the servers goes out.</param>
        public ConnectDesk(IPlayGames playGames, ILinkServer server, AccountDesk account, CallGate gate)
        {
            _playGames = playGames;
            _server = server;
            _account = account;
            _gate = gate;
        }

        /// <summary>What to do once Google Play Games is connected: the copy of the progress begins. Nothing by default.</summary>
        public Action Connected { get; set; } = () => { };

        /// <summary>Whether a wish is on its way.</summary>
        public bool IsConnecting => _ended.HasValue;

        /// <summary>
        /// The player wants Google Play Games connected. Says what it came to. While such a wish or a deletion of their data is on
        /// its way it changes nothing.
        /// </summary>
        public void Connect(Action<ConnectEnd> ended)
        {
            if (Begins(ended))
            {
                AskGoogle(Link, orElse: new ConnectEnd.NotSignedIn());
            }
        }

        /// <summary>
        /// The player, who has two names (<see cref="ConnectEnd.TwoNames"/>), goes on as the one they had before: the phone's
        /// account is deleted, as at their wish in the settings, and the phone is signed in to the other.
        /// </summary>
        public void Switch(Action<ConnectEnd> ended)
        {
            if (Begins(ended))
            {
                GoThere();
            }
        }

        private bool Begins(Action<ConnectEnd> ended)
        {
            if (IsConnecting || _account.IsDeleting)
            {
                return false;
            }

            _ended = Option.Some(ended);
            _timesSettled = 0;
            return true;
        }

        private void End(ConnectEnd end)
        {
            Action<ConnectEnd> ended = _ended.TryGet(out Action<ConnectEnd>? hears) ? hears : throw new InvalidOperationException("A wish ends once.");
            _ended = Option.None<Action<ConnectEnd>>();
            if (end is ConnectEnd.Connected)
            {
                Connected();
            }

            ended(end);
        }

        /// <summary>Goes on with a new code of the player's: each is good for one sign-in.</summary>
        private void AskGoogle(Action<PlayGamesCode> goOn, ConnectEnd orElse) => _playGames.SignIn(given =>
        {
            if (given.TryGet(out PlayGamesCode? code))
            {
                goOn(code);
            }
            else
            {
                End(orElse);
            }
        });

        private void AskGoogleAgain(Action<PlayGamesCode> goOn) => AskGoogle(goOn, orElse: new ConnectEnd.NoAnswer());

        private void Link(PlayGamesCode code)
        {
            Option<PlayerCode> before = _account.Code;
            _gate.Alone(isOver => _server.Link(code, answer =>
            {
                isOver();
                switch (answer)
                {
                    case LinkAnswer.Linked:
                        IsLinked(before);
                        break;
                    case LinkAnswer.LinkedAlready when _timesSettled < MostTimesSettled:
                        _timesSettled++;
                        AskGoogleAgain(LookAtBoth);
                        break;
                    default:
                        End(new ConnectEnd.NoAnswer());
                        break;
                }
            }));
        }

        /// <summary>
        /// The phone is signed in to the account that is linked. When it knew of another before, that one was deleted outside the
        /// game, and what the phone keeps of it begins anew.
        /// </summary>
        private void IsLinked(Option<PlayerCode> before)
        {
            if (before.HasValue && _account.Code != before && _account.CanBeginAnew())
            {
                _account.DataDeleted();
            }

            End(new ConnectEnd.Connected());
        }

        /// <summary>Google Play Games is linked with an account already: the phone's own, or another of the player's.</summary>
        private void LookAtBoth(PlayGamesCode code) => _gate.Alone(isOver =>
        {
            Action<Action> thenDo = next =>
            {
                _server.LeaveThere();
                isOver();
                next();
            };

            _server.LookHere(seenHere => IfAnswered(seenHere, thenDo, here =>
                _server.LookThere(code, seenThere => IfAnswered(seenThere, thenDo, there =>
                    Settle(here, there, thenDo)))));
        });

        private void IfAnswered(Option<SeenAccount> seen, Action<Action> thenDo, Action<SeenAccount> goOn)
        {
            if (seen.TryGet(out SeenAccount? account))
            {
                goOn(account);
            }
            else
            {
                thenDo(() => End(new ConnectEnd.NoAnswer()));
            }
        }

        /// <summary>Which of the two accounts stays, if there are two.</summary>
        private void Settle(SeenAccount here, SeenAccount there, Action<Action> thenDo)
        {
            if (here.Code.Equals(there.Code))
            {
                thenDo(() => End(new ConnectEnd.Connected()));
            }
            else if (!here.Kept.Badge.TryGet(out PlayerBadge nameHere))
            {
                thenDo(GoThere);
            }
            else if (there.Kept.Badge.TryGet(out PlayerBadge nameThere))
            {
                thenDo(() => End(new ConnectEnd.TwoNames(nameHere, nameThere)));
            }
            else
            {
                StayHere(there.Kept.Copy, thenDo);
            }
        }

        /// <summary>
        /// The phone goes on with the account there: its own is deleted, and the next link signs it in to the other. Nothing is
        /// deleted while a page shows what the phone keeps of its account or a lot is played over it
        /// (<see cref="AccountDesk.CanBeginAnew"/>).
        /// </summary>
        private void GoThere()
        {
            if (!_account.CanBeginAnew())
            {
                End(new ConnectEnd.NoAnswer());
                return;
            }

            _account.Delete(LinkOnceItIsGone);
        }

        /// <summary>The phone goes on with its own account: what is kept of the progress there is brought here, and the other is deleted.</summary>
        private void StayHere(Option<ProgressCopy> keptThere, Action<Action> thenDo)
        {
            Action<bool> deleteOnceItIsHere = isHere =>
            {
                if (isHere)
                {
                    _server.DeleteThere(isGone => thenDo(() => LinkOnceItIsGone(isGone)));
                }
                else
                {
                    thenDo(() => End(new ConnectEnd.NoAnswer()));
                }
            };

            if (keptThere.TryGet(out ProgressCopy? copy))
            {
                _server.BringHere(copy, deleteOnceItIsHere);
            }
            else
            {
                deleteOnceItIsHere(true);
            }
        }

        /// <summary>One of the two accounts was to go: when it has gone, nothing stands in the link's way any more.</summary>
        private void LinkOnceItIsGone(bool isGone)
        {
            if (isGone)
            {
                AskGoogleAgain(Link);
            }
            else
            {
                End(new ConnectEnd.NoAnswer());
            }
        }
    }
}
