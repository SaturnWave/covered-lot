using System;
using System.Collections;
using CoveredLot.Core.Accounts;
using PuzzleCore;
using SharedClient;
using UnityEngine;

namespace CoveredLot.Online
{
    /// <summary>
    /// The installation's anonymous player (Q114) as every part of the game that calls the module on Unity Cloud shares it.
    /// The first call that a step of the player's asks for signs them in, making the account when there is none, and a later
    /// call signs them in again once that sign-in has lapsed. One that the game makes by itself makes no account: with none it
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
        /// <param name="gate">The gate each call but the deletion's goes out by.</param>
        /// <param name="serverClockRead">What to do with the server's clock, as each answer gives it.</param>
        public InstallationPlayer(Action<IEnumerator> run, CallGate gate, Action<UtcInstant> serverClockRead)
        {
            _run = run;
            _gate = gate;
            _serverClockRead = serverClockRead;
        }

        /// <summary>What to do with the code of the player's account, each time they are signed in to it. Nothing by default.</summary>
        public Action<PlayerCode> PlayerSignedIn { get; set; } = _ => { };

        /// <summary>What to do when a call that the game made by itself found no account of the player's. Nothing by default.</summary>
        public Action NoAccountFound { get; set; } = () => { };

        /// <summary>
        /// What to do when the answer to any of the player's calls says that the servers no longer have what this version of the
        /// game asks for (docs/server-versions.md). Nothing by default.
        /// </summary>
        public Action GameIsTooOld { get; set; } = () => { };

        /// <summary>Makes a call that brings a value and answers with it, once; None when none came.</summary>
        internal void Ask<T>(Func<CloudPlayer, Action<CloudOutcome<T>>, IEnumerator> call, Action<Option<T>> answered)
            where T : class
        {
            if (_gate.LetsOut())
            {
                bool isUnasked = _gate.IsUnasked;
                _run(Asking(call, isUnasked, answer => IsBack(isUnasked, () => answered(answer))));
            }
            else
            {
                answered(Option.None<T>());
            }
        }

        /// <summary>Makes a call that brings no value and answers whether it was done, once.</summary>
        internal void Tell(Func<CloudPlayer, Action<CloudOutcome>, IEnumerator> call, Action<bool> answered)
        {
            if (_gate.LetsOut())
            {
                bool isUnasked = _gate.IsUnasked;
                _run(Telling(call, isUnasked, isDone => IsBack(isUnasked, () => answered(isDone))));
            }
            else
            {
                answered(false);
            }
        }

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

        private IEnumerator Asking<T>(Func<CloudPlayer, Action<CloudOutcome<T>>, IEnumerator> call, bool isUnasked, Action<Option<T>> answered)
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
                isUnasked,
                _ => { });
            answered(answer);
        }

        /// <summary>Signs the player in if need be, makes the call and answers with its outcome.</summary>
        private IEnumerator Telling(Func<CloudPlayer, Action<CloudOutcome>, IEnumerator> call, bool isUnasked, Action<bool> answered)
        {
            Option<CloudPlayer> signedIn = Option.None<CloudPlayer>();
            yield return SignedIn(isUnasked, player => signedIn = player);
            if (!signedIn.TryGet(out CloudPlayer? player))
            {
                answered(false);
                yield break;
            }

            yield return Making(call, player, answered);
        }

        private IEnumerator Deleting(Func<CloudPlayer, Action<CloudOutcome>, IEnumerator> call, Action<bool> answered)
        {
            CloudOutcome<Option<CloudPlayer>> known = new CloudOutcome<Option<CloudPlayer>>.Failed("The sign-in for a deletion ended without an outcome.");
            yield return CloudPlayer.SignInIfKnown(ended => known = ended);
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
        /// sign-in under way, at most 35 seconds. None when the sign-in failed, which is logged as a warning, and for a call
        /// that the game makes by itself when there is no account to sign in to. A call that has nothing to wait for goes out at
        /// once: one made as the game leaves the front has no later frame to do it in.
        /// </summary>
        private IEnumerator SignedIn(bool isUnasked, Action<Option<CloudPlayer>> report)
        {
            if (_signingIn)
            {
                float until = Time.realtimeSinceStartup + SignInWaitSeconds;
                yield return new WaitUntil(() => !_signingIn || Time.realtimeSinceStartup > until);
            }

            if (_player.TryGet(out CloudPlayer? known) && known.IsAuthorized)
            {
                report(Option.Some(known));
                yield break;
            }

            _signingIn = true;
            CloudOutcome<Option<CloudPlayer>> outcome = new CloudOutcome<Option<CloudPlayer>>.Failed("The installation's player's sign-in ended without an outcome.");
            yield return isUnasked ? CloudPlayer.SignInIfKnown(ended => outcome = ended) : CloudPlayer.SignIn(ended => outcome = ended);
            _signingIn = false;
            switch (outcome)
            {
                case CloudOutcome<Option<CloudPlayer>>.Done done when done.Value.TryGet(out CloudPlayer? player):
                    IsSignedInAs(player);
                    report(_player);
                    yield break;
                case CloudOutcome<Option<CloudPlayer>>.Failed failed:
                    Debug.LogWarning(failed.Reason);
                    break;
                default:
                    NoAccountFound();
                    break;
            }

            report(Option.None<CloudPlayer>());
        }
    }
}
