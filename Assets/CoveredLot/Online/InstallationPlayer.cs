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
    /// The first call signs the player in, making the account the first time, and a later call signs them in again once that
    /// sign-in has lapsed. Each call runs as a coroutine the game starts, and answers once, on the game's thread: with
    /// nothing when Unity's services did not start, the sign-in failed, the module gave no answer or an error, or its answer
    /// did not read. Each of those is logged as a warning, which names no token and holds no lot's text. The server's clock,
    /// which each answer's Date header gives, goes to the phone's corrected clock. While the player's data is deleted no call
    /// goes out but the deletion's own (<see cref="CallGate"/>), and the others answer with nothing at once.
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

        /// <summary>Makes a call that brings a value and answers with it, once; None when none came.</summary>
        internal void Ask<T>(Func<CloudPlayer, Action<CloudOutcome<T>>, IEnumerator> call, Action<Option<T>> answered)
            where T : class
        {
            if (_gate.LetsOut())
            {
                _run(Asking(call, answer => IsBack(() => answered(answer))));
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
                _run(Telling(call, isDone => IsBack(() => answered(isDone))));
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

        /// <summary>A call is back: whoever made it hears of it first, and then the gate, whatever they make of the answer.</summary>
        private void IsBack(Action hears)
        {
            try
            {
                hears();
            }
            finally
            {
                _gate.CameBack();
            }
        }

        private IEnumerator Asking<T>(Func<CloudPlayer, Action<CloudOutcome<T>>, IEnumerator> call, Action<Option<T>> answered)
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
                _ => { });
            answered(answer);
        }

        /// <summary>Signs the player in if need be, makes the call and answers with its outcome.</summary>
        private IEnumerator Telling(Func<CloudPlayer, Action<CloudOutcome>, IEnumerator> call, Action<bool> answered)
        {
            Option<CloudPlayer> signedIn = Option.None<CloudPlayer>();
            yield return SignedIn(player => signedIn = player);
            if (!signedIn.TryGet(out CloudPlayer? player))
            {
                answered(false);
                yield break;
            }

            yield return Making(call, player, answered);
        }

        private static IEnumerator Deleting(Func<CloudPlayer, Action<CloudOutcome>, IEnumerator> call, Action<bool> answered)
        {
            CloudOutcome<Option<CloudPlayer>> known = new CloudOutcome<Option<CloudPlayer>>.Failed("The sign-in for a deletion ended without an outcome.");
            yield return CloudPlayer.SignInIfKnown(ended => known = ended);
            switch (known)
            {
                case CloudOutcome<Option<CloudPlayer>>.Done done when done.Value.TryGet(out CloudPlayer? player):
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
        /// sign-in under way, at most 35 seconds; None when the sign-in failed, which is logged as a warning.
        /// </summary>
        private IEnumerator SignedIn(Action<Option<CloudPlayer>> report)
        {
            float until = Time.realtimeSinceStartup + SignInWaitSeconds;
            yield return new WaitUntil(() => !_signingIn || Time.realtimeSinceStartup > until);
            if (_player.TryGet(out CloudPlayer? known) && known.IsAuthorized)
            {
                report(Option.Some(known));
                yield break;
            }

            _signingIn = true;
            CloudOutcome<CloudPlayer>? outcome = null;
            yield return CloudPlayer.SignIn(ended => outcome = ended);
            _signingIn = false;
            if (outcome is CloudOutcome<CloudPlayer>.Done done)
            {
                done.Value.ServerClockRead = _serverClockRead;
                _player = Option.Some(done.Value);
                PlayerSignedIn(PlayerCode.Of(done.Value.Id));
                report(_player);
                yield break;
            }

            Debug.LogWarning(outcome is CloudOutcome<CloudPlayer>.Failed failed ? failed.Reason : "The installation's player's sign-in ended without an outcome.");
            report(Option.None<CloudPlayer>());
        }
    }
}
