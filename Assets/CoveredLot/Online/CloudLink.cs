using System;
using System.Collections;
using CoveredLot.Core.Accounts;
using CoveredLot.Core.Online;
using CoveredLot.Core.Progress;
using PuzzleCore;
using UnityEngine;

namespace CoveredLot.Online
{
    /// <summary>
    /// The game's servers for the link of the player's account with their Google Play Games (docs/play-games.md): Unity's sign-in
    /// service, which keeps the link, and the game's module, which keeps a copy of the progress for each account. The phone's own
    /// account is the installation's player's (<see cref="InstallationPlayer"/>), and the one there is reached beside it
    /// (<see cref="OtherCloudPlayer"/>). Each call runs as a coroutine the game starts, and answers once, on the game's thread.
    /// What went wrong is logged as a warning, which names no token and no code.
    /// </summary>
    public sealed class CloudLink : ILinkServer
    {
        private const string Unended = "A call of the link's ended without an outcome.";

        private readonly InstallationPlayer _installation;

        /// <summary>The account that was looked at there, until the phone leaves it.</summary>
        private Option<OtherCloudPlayer> _there = Option.None<OtherCloudPlayer>();

        public CloudLink(InstallationPlayer installation) => _installation = installation;

        /// <summary>Whether the phone still has the way to the account it looked at there.</summary>
        internal bool IsThere => _there.HasValue;

        public void Link(PlayGamesCode code, Action<LinkAnswer> answered) => _installation.Run(Linking(code, answered));

        public void LookHere(Action<Option<SeenAccount>> answered) => _installation.Run(LookingHere(answered));

        public void LookThere(PlayGamesCode code, Action<Option<SeenAccount>> answered) => _installation.Run(LookingThere(code, answered));

        public void BringHere(ProgressCopy copy, Action<bool> answered) => _installation.Run(BringingHere(copy, answered));

        public void DeleteThere(Action<bool> answered) => _installation.Run(DeletingThere(answered));

        public void LeaveThere() => _there = Option.None<OtherCloudPlayer>();

        private IEnumerator Linking(PlayGamesCode code, Action<LinkAnswer> answered)
        {
            CloudOutcome<Option<CloudPlayer>> own = new CloudOutcome<Option<CloudPlayer>>.Failed(Unended);
            yield return CloudPlayer.SignInIfKnown(_installation.Module, ended => own = ended);
            CloudOutcome<LinkAnswer> link = new CloudOutcome<LinkAnswer>.Failed(Unended);
            switch (own)
            {
                case CloudOutcome<Option<CloudPlayer>>.Done done when done.Value.TryGet(out CloudPlayer? player):
                    _installation.IsSignedInAs(player);
                    yield return player.LinkPlayGames(code, ended => link = ended);
                    break;
                case CloudOutcome<Option<CloudPlayer>>.Failed failed:
                    link = new CloudOutcome<LinkAnswer>.Failed(failed.Reason);
                    break;
                default:
                    yield return CloudPlayer.SignInWithPlayGames(_installation.Module, code, ended => link = LinkedAs(ended));
                    break;
            }

            answered(ValueOf(link).TryGet(out LinkAnswer answer) ? answer : LinkAnswer.NoAnswer);
        }

        private CloudOutcome<LinkAnswer> LinkedAs(CloudOutcome<CloudPlayer> signIn)
        {
            switch (signIn)
            {
                case CloudOutcome<CloudPlayer>.Done done:
                    _installation.IsSignedInAs(done.Value);
                    return new CloudOutcome<LinkAnswer>.Done(LinkAnswer.Linked);
                case CloudOutcome<CloudPlayer>.Failed failed:
                    return new CloudOutcome<LinkAnswer>.Failed(failed.Reason);
                default:
                    throw new ArgumentOutOfRangeException(nameof(signIn), signIn, "A sign-in reports done or failed.");
            }
        }

        private IEnumerator LookingHere(Action<Option<SeenAccount>> answered)
        {
            Option<CloudPlayer> own = Option.None<CloudPlayer>();
            yield return OwnAccount(found => own = found);
            Option<SeenAccount> seen = Option.None<SeenAccount>();
            if (own.TryGet(out CloudPlayer? player))
            {
                CloudOutcome<ProgressAnswer> kept = new CloudOutcome<ProgressAnswer>.Failed(Unended);
                yield return player.GetProgress(ended => kept = ended);
                seen = Seen(PlayerCode.Of(player.Id), kept);
            }

            answered(seen);
        }

        private IEnumerator LookingThere(PlayGamesCode code, Action<Option<SeenAccount>> answered)
        {
            CloudOutcome<OtherCloudPlayer> signIn = new CloudOutcome<OtherCloudPlayer>.Failed(Unended);
            yield return OtherCloudPlayer.SignIn(_installation.Module, code, ended => signIn = ended);
            _there = ValueOf(signIn);
            Option<SeenAccount> seen = Option.None<SeenAccount>();
            if (_there.TryGet(out OtherCloudPlayer? player))
            {
                player.GameIsTooOld = () => _installation.GameIsTooOld();
                CloudOutcome<ProgressAnswer> kept = new CloudOutcome<ProgressAnswer>.Failed(Unended);
                yield return player.GetProgress(ended => kept = ended);
                seen = Seen(player.Code, kept);
            }

            answered(seen);
        }

        private IEnumerator BringingHere(ProgressCopy copy, Action<bool> answered)
        {
            Option<CloudPlayer> own = Option.None<CloudPlayer>();
            yield return OwnAccount(found => own = found);
            CloudOutcome<ProgressAnswer> kept = new CloudOutcome<ProgressAnswer>.Failed("The phone has no account to bring a copy of the progress to.");
            if (own.TryGet(out CloudPlayer? player))
            {
                yield return player.KeepProgress(copy, ended => kept = ended);
            }

            answered(ValueOf(kept).HasValue);
        }

        /// <summary>The data goes first and the account last, as everywhere (Q115): an account that is left can still be asked for again.</summary>
        private IEnumerator DeletingThere(Action<bool> answered)
        {
            CloudOutcome deletion = new CloudOutcome.Failed("No other account was looked at that could be deleted.");
            if (_there.TryGet(out OtherCloudPlayer? player))
            {
                yield return player.DeleteMyData(ended => deletion = ended);
                if (deletion is CloudOutcome.Done)
                {
                    yield return player.DeleteAccount(ended => deletion = ended);
                }
            }

            if (deletion is CloudOutcome.Failed failed)
            {
                Debug.LogWarning(failed.Reason);
            }

            answered(deletion is CloudOutcome.Done);
        }

        /// <summary>The phone's own account, signed in; None when it has none or did not reach it. None is made.</summary>
        private IEnumerator OwnAccount(Action<Option<CloudPlayer>> report)
        {
            CloudOutcome<Option<CloudPlayer>> own = new CloudOutcome<Option<CloudPlayer>>.Failed(Unended);
            yield return CloudPlayer.SignInIfKnown(_installation.Module, ended => own = ended);
            Option<CloudPlayer> known = ValueOf(own).TryGet(out Option<CloudPlayer> found) ? found : Option.None<CloudPlayer>();
            if (known.TryGet(out CloudPlayer? player))
            {
                _installation.Follow(player);
            }

            report(known);
        }

        private static Option<SeenAccount> Seen(PlayerCode code, CloudOutcome<ProgressAnswer> kept) =>
            ValueOf(kept).TryGet(out ProgressAnswer? answer) ? Option.Some(new SeenAccount(code, answer)) : Option.None<SeenAccount>();

        /// <summary>What a call brought; None when it failed, which is logged.</summary>
        private static Option<T> ValueOf<T>(CloudOutcome<T> outcome)
            where T : notnull
        {
            if (outcome is CloudOutcome<T>.Failed failed)
            {
                Debug.LogWarning(failed.Reason);
            }

            return outcome is CloudOutcome<T>.Done done ? Option.Some(done.Value) : Option.None<T>();
        }
    }
}
