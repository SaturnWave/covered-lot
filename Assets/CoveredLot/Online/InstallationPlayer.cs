using System;
using System.Collections;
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
    /// which each answer's Date header gives, goes to the phone's corrected clock.
    /// </summary>
    public sealed class InstallationPlayer
    {
        /// <summary>How long a call waits for another call's sign-in before it signs in itself.</summary>
        private const float SignInWaitSeconds = 35f;

        private readonly Action<IEnumerator> _run;
        private readonly Action<UtcInstant> _serverClockRead;

        /// <summary>The player once signed in; None before.</summary>
        private Option<CloudPlayer> _player = Option.None<CloudPlayer>();

        /// <summary>Whether a call is signing the player in, which the others wait for.</summary>
        private bool _signingIn;

        /// <param name="run">Starts a coroutine on the game's object.</param>
        /// <param name="serverClockRead">What to do with the server's clock, as each answer gives it.</param>
        public InstallationPlayer(Action<IEnumerator> run, Action<UtcInstant> serverClockRead)
        {
            _run = run;
            _serverClockRead = serverClockRead;
        }

        /// <summary>Makes a call that brings a value and answers with it, once; None when none came.</summary>
        internal void Ask<T>(Func<CloudPlayer, Action<CloudOutcome<T>>, IEnumerator> call, Action<Option<T>> answered)
            where T : class => _run(Asking(call, answered));

        /// <summary>Makes a call that brings no value and answers whether it was done, once.</summary>
        internal void Tell(Func<CloudPlayer, Action<CloudOutcome>, IEnumerator> call, Action<bool> answered) => _run(Telling(call, answered));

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

            CloudOutcome outcome = new CloudOutcome.Failed("A call of the game's module ended without an outcome.");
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
                report(_player);
                yield break;
            }

            Debug.LogWarning(outcome is CloudOutcome<CloudPlayer>.Failed failed ? failed.Reason : "The installation's player's sign-in ended without an outcome.");
            report(Option.None<CloudPlayer>());
        }
    }
}
