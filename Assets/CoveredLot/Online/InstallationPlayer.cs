using System;
using System.Collections;
using CoveredLot.Core.Accounts;
using CoveredLot.Core.Online;
using PuzzleCore;
using SharedClient;
using UnityEngine;

namespace CoveredLot.Online
{
    /// <summary>
    /// The installation's anonymous player (Q114) as every part of the game that calls the module on Unity Cloud shares it.
    /// The first call that a step of the player's asks for signs them in, making the account when there is none, and a later
    /// call signs them in again once that sign-in has lapsed. One that the game makes by itself makes no account, nor does any
    /// on a phone that knows of one (<see cref="HasAccount"/>), as that one was deleted outside the game: with none the call
    /// answers with nothing, and <see cref="NoAccountFound"/> hears of it. Each call runs as a coroutine the game starts, and
    /// answers once, on the game's thread: with nothing when Unity's services did not start, the sign-in failed, the module
    /// gave no answer or an error, or its answer did not read. Each of those is logged as a warning, which names no token and
    /// holds no lot's text. The server's clock, which each answer's Date header gives, goes to the phone's corrected clock, and
    /// <see cref="GameIsTooOld"/> hears when the module no longer has what this version of the game asks for.
    /// While the player's data is deleted no call goes out but the deletion's own (<see cref="CallGate"/>), and the others
    /// answer with nothing at once.
    /// </summary>
    public sealed class InstallationPlayer
    {
        /// <summary>How long a call waits for another call's sign-in before it signs in itself.</summary>
        private const float SignInWaitSeconds = 35f;

        private readonly Action<IEnumerator> _run;
        private readonly CallGate _gate;
        private readonly Action<UtcInstant> _serverClockRead;

        /// <summary>The player once signed in; None before.</summary>
        private Option<CloudPlayer> _player = Option.None<CloudPlayer>();

        /// <summary>Whether a call is signing the player in, which the others wait for.</summary>
        private bool _signingIn;

        /// <param name="run">Starts a coroutine on the game's object.</param>
        /// <param name="module">The module that this build of the game calls.</param>
        /// <param name="gate">The gate each call but the deletion's goes out by.</param>
        /// <param name="serverClockRead">What to do with the server's clock, as each answer gives it.</param>
        public InstallationPlayer(Action<IEnumerator> run, GameModule module, CallGate gate, Action<UtcInstant> serverClockRead)
        {
            _run = run;
            Module = module;
            _gate = gate;
            _serverClockRead = serverClockRead;
        }

        /// <summary>What becomes of a call when the player has no account. Closed set.</summary>
        private enum WithNoAccount
        {
            /// <summary>It makes the account, and goes out for it.</summary>
            MakesOne,

            HasNoAnswer,

            /// <summary>It is done: what it was to tell is of an account, and there is none.</summary>
            IsDone,
        }

        /// <summary>Whether the phone knows of an account of the player's. By default it knows of none.</summary>
        public Func<bool> HasAccount { get; set; } = () => false;

        /// <summary>What to do with the code of the player's account, each time they are signed in to it. Nothing by default.</summary>
        public Action<PlayerCode> PlayerSignedIn { get; set; } = _ => { };

        /// <summary>What to do when a call that makes no account found none of the player's. Nothing by default.</summary>
        public Action NoAccountFound { get; set; } = () => { };

        /// <summary>
        /// What to do when the answer to any of the player's calls says that the servers no longer have what this version of the
        /// game asks for (docs/server-versions.md). Nothing by default.
        /// </summary>
        public Action GameIsTooOld { get; set; } = () => { };

        /// <summary>The module that this build of the game calls.</summary>
        internal GameModule Module { get; }

        /// <summary>Makes a call that brings a value and answers with it, once; None when none came.</summary>
        internal void Ask<T>(Func<CloudPlayer, Action<CloudOutcome<T>>, IEnumerator> call, Action<Option<T>> answered)
            where T : class
        {
            if (_gate.LetsOut())
            {
                bool isUnasked = _gate.IsUnasked;
                WithNoAccount withNone = isUnasked || HasAccount() ? WithNoAccount.HasNoAnswer : WithNoAccount.MakesOne;
                _run(Asking(call, withNone, answer => IsBack(isUnasked, () => answered(answer))));
            }
            else
            {
                answered(Option.None<T>());
            }
        }

        /// <summary>
        /// Makes a call that brings no value and answers whether it was done, once. It tells of something that the player's account
        /// has, so it makes none.
        /// </summary>
        internal void Tell(Func<CloudPlayer, Action<CloudOutcome>, IEnumerator> call, Action<bool> answered)
        {
            if (_gate.LetsOut())
            {
                bool isUnasked = _gate.IsUnasked;
                _run(Telling(call, WithNoAccount.IsDone, isDone => IsBack(isUnasked, () => answered(isDone))));
            }
            else
            {
                answered(false);
            }
        }

        /// <summary>
        /// Signs the player in to the account of theirs that there is, for nothing else than to have done so. It makes none: with
        /// none <see cref="NoAccountFound"/> hears of it.
        /// </summary>
        internal void SignIn() => Tell((_, report) => Nothing(report), _ => { });

        /// <summary>
        /// Makes a call of the deletion's, which goes out by no gate and makes no account, and answers, once, whether it was done.
        /// For a player with no account it is: there is nothing left to delete.
        /// </summary>
        internal void Delete(Func<CloudPlayer, Action<CloudOutcome>, IEnumerator> call, Action<bool> answered) => _run(Deleting(call, answered));

        /// <summary>
        /// Starts calls of somebody who is alone with the servers (<see cref="CallGate"/>), as the link with Google Play Games is:
        /// they go out by no gate.
        /// </summary>
        internal void Run(IEnumerator calls) => _run(calls);

        /// <summary>The installation's player is signed in as this one: every call from now on is theirs, and the phone hears their code.</summary>
        internal void IsSignedInAs(CloudPlayer player)
        {
            Follow(player);
            _player = Option.Some(player);
            PlayerSignedIn(PlayerCode.Of(player.Id));
        }

        /// <summary>The phone hears what each answer to this player's calls tells beside what was asked for: the server's clock, and that the game is too old.</summary>
        internal void Follow(CloudPlayer player)
        {
            player.ServerClockRead = _serverClockRead;
            player.GameIsTooOld = () => GameIsTooOld();
        }

        /// <summary>
        /// A call is back: whoever made it hears of it first, and then the gate, whatever they make of the answer. What the answer
        /// to one of the game's own calls leads to is the game's own too.
        /// </summary>
        private void IsBack(bool isUnasked, Action hears)
        {
            try
            {
                if (isUnasked)
                {
                    _gate.Unasked(hears);
                }
                else
                {
                    hears();
                }
            }
            finally
            {
                _gate.CameBack();
            }
        }

        private static IEnumerator Nothing(Action<CloudOutcome> report)
        {
            report(new CloudOutcome.Done());
            yield break;
        }

        private IEnumerator Asking<T>(Func<CloudPlayer, Action<CloudOutcome<T>>, IEnumerator> call, WithNoAccount withNone, Action<Option<T>> answered)
            where T : class
        {
            Option<T> answer = Option.None<T>();
            yield return Telling(
                (player, report) => call(player, outcome =>
                {
                    if (outcome is CloudOutcome<T>.Done done)
                    {
                        answer = Option.Some(done.Value);
                    }

                    report(outcome is CloudOutcome<T>.Failed failed ? new CloudOutcome.Failed(failed.Reason) : new CloudOutcome.Done());
                }),
                withNone,
                _ => { });
            answered(answer);
        }

        /// <summary>Signs the player in if need be, makes the call and answers with its outcome.</summary>
        private IEnumerator Telling(Func<CloudPlayer, Action<CloudOutcome>, IEnumerator> call, WithNoAccount withNone, Action<bool> answered)
        {
            CloudOutcome<Option<CloudPlayer>> signIn = new CloudOutcome<Option<CloudPlayer>>.Failed("The sign-in for a call ended without an outcome.");
            yield return SignedIn(withNone == WithNoAccount.MakesOne, ended => signIn = ended);
            switch (signIn)
            {
                case CloudOutcome<Option<CloudPlayer>>.Done done when done.Value.TryGet(out CloudPlayer? player):
                    yield return Making(call, player, answered);
                    break;
                case CloudOutcome<Option<CloudPlayer>>.Done:
                    answered(withNone == WithNoAccount.IsDone);
                    break;
                default:
                    answered(false);
                    break;
            }
        }

        private IEnumerator Deleting(Func<CloudPlayer, Action<CloudOutcome>, IEnumerator> call, Action<bool> answered)
        {
            CloudOutcome<Option<CloudPlayer>> known = new CloudOutcome<Option<CloudPlayer>>.Failed("The sign-in for a deletion ended without an outcome.");
            yield return CloudPlayer.SignInIfKnown(Module, ended => known = ended);
            switch (known)
            {
                case CloudOutcome<Option<CloudPlayer>>.Done done when done.Value.TryGet(out CloudPlayer? player):
                    Follow(player);
                    yield return Making(call, player, answered);
                    break;
                case CloudOutcome<Option<CloudPlayer>>.Failed failed:
                    Debug.LogWarning(failed.Reason);
                    answered(false);
                    break;
                default:
                    answered(true);
                    break;
            }
        }

        /// <summary>Makes the call for the player signed in, and answers whether it was done.</summary>
        private static IEnumerator Making(Func<CloudPlayer, Action<CloudOutcome>, IEnumerator> call, CloudPlayer player, Action<bool> answered)
        {
            CloudOutcome outcome = new CloudOutcome.Failed("A call to Unity Cloud ended without an outcome.");
            yield return call(player, ended => outcome = ended);
            if (outcome is CloudOutcome.Failed failed)
            {
                Debug.LogWarning(failed.Reason);
            }

            answered(outcome is CloudOutcome.Done);
        }

        /// <summary>
        /// The installation's player, signed in: the one signed in already while its sign-in holds, after waiting for a
        /// sign-in under way, at most 35 seconds. One that failed is logged as a warning. It is done with None when there is no
        /// account to sign in to and the call makes none. A call that has nothing to wait for goes out at once: one made as the
        /// game leaves the front has no later frame to do it in.
        /// </summary>
        private IEnumerator SignedIn(bool makesTheAccount, Action<CloudOutcome<Option<CloudPlayer>>> report)
        {
            if (_signingIn)
            {
                float until = Time.realtimeSinceStartup + SignInWaitSeconds;
                yield return new WaitUntil(() => !_signingIn || Time.realtimeSinceStartup > until);
            }

            if (_player.TryGet(out CloudPlayer? known) && known.IsAuthorized)
            {
                report(new CloudOutcome<Option<CloudPlayer>>.Done(Option.Some(known)));
                yield break;
            }

            _signingIn = true;
            CloudOutcome<Option<CloudPlayer>> outcome = new CloudOutcome<Option<CloudPlayer>>.Failed("The installation's player's sign-in ended without an outcome.");
            yield return makesTheAccount
                ? CloudPlayer.SignIn(Module, ended => outcome = ended)
                : CloudPlayer.SignInIfKnown(Module, ended => outcome = ended);
            _signingIn = false;
            switch (outcome)
            {
                case CloudOutcome<Option<CloudPlayer>>.Done done when done.Value.TryGet(out CloudPlayer? player):
                    IsSignedInAs(player);
                    break;
                case CloudOutcome<Option<CloudPlayer>>.Failed failed:
                    Debug.LogWarning(failed.Reason);
                    break;
                default:
                    NoAccountFound();
                    break;
            }

            report(outcome);
        }
    }
}
