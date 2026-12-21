using System;
using System.Collections;
using CoveredLot.Core.Daily;
using CoveredLot.Core.Online;
using PuzzleCore;
using PuzzleCore.Jam;
using PuzzleCore.Records;
using SharedClient;
using UnityEngine;

namespace CoveredLot.Online
{
    /// <summary>
    /// The Daily Lot's server as the game reaches it (Q182): the game's module on Unity Cloud, called as the installation's
    /// anonymous player (Q114), whom the first call signs in, making the account the first time, and a later call signs in
    /// again once that sign-in has lapsed. Each call runs as a coroutine the game starts, and answers once, on the game's
    /// thread: None when Unity's services did not start, the sign-in failed, the module gave no answer or an error, or its
    /// answer did not read. Each of those is logged as a warning, which names no token and holds no lot's text. The
    /// server's clock, which each answer's Date header gives, goes to the phone's corrected clock.
    /// </summary>
    public sealed class CloudDaily : IDailyServer
    {
        /// <summary>How long a call waits for another call's sign-in before it signs in itself.</summary>
        private const float SignInWaitSeconds = 35f;

        private readonly Action<IEnumerator> _run;
        private readonly Action<UtcInstant> _serverClockRead;

        /// <summary>The installation's player once signed in; None before.</summary>
        private Option<CloudPlayer> _player = Option.None<CloudPlayer>();

        /// <summary>Whether a call is signing the player in, which the others wait for.</summary>
        private bool _signingIn;

        /// <param name="run">Starts a coroutine on the game's object.</param>
        /// <param name="serverClockRead">What to do with the server's clock, as each answer gives it.</param>
        public CloudDaily(Action<IEnumerator> run, Action<UtcInstant> serverClockRead)
        {
            _run = run;
            _serverClockRead = serverClockRead;
        }

        public void GetDaily(Action<Option<DailyAnswer>> answered) =>
            _run(Call<DailyAnswer>((player, report) => player.GetDaily(report), answered));

        public void SubmitDaily(ActionRecord<Exit> record, Action<Option<DailyRecordAnswer>> answered) =>
            _run(Call<DailyRecordAnswer>((player, report) => player.SubmitDaily(record, report), answered));

        /// <summary>Signs the player in if need be, makes the call and answers with its outcome, once.</summary>
        private IEnumerator Call<T>(Func<CloudPlayer, Action<CloudOutcome<T>>, IEnumerator> call, Action<Option<T>> answered)
            where T : class
        {
            Option<CloudPlayer> signedIn = Option.None<CloudPlayer>();
            yield return SignedIn(player => signedIn = player);
            if (!signedIn.TryGet(out CloudPlayer? player))
            {
                answered(Option.None<T>());
                yield break;
            }

            CloudOutcome<T>? outcome = null;
            yield return call(player, ended => outcome = ended);
            switch (outcome)
            {
                case CloudOutcome<T>.Done done:
                    answered(Option.Some(done.Value));
                    break;
                case CloudOutcome<T>.Failed failed:
                    Debug.LogWarning(failed.Reason);
                    answered(Option.None<T>());
                    break;
                default:
                    Debug.LogWarning("A call of the Daily Lot ended without an outcome.");
                    answered(Option.None<T>());
                    break;
            }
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
