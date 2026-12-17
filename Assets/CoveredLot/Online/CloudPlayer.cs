using System;
using System.Collections;
using System.Globalization;
using System.Text;
using System.Threading.Tasks;
using CoveredLot.Core;
using CoveredLot.Core.Online;
using PuzzleCore.Jam;
using PuzzleCore.Json;
using PuzzleCore.Records;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Core.Environments;
using UnityEngine;
using UnityEngine.Networking;

namespace CoveredLot.Online
{
    /// <summary>
    /// The game's player on Unity Cloud (Q171): an anonymous account in the project's one environment, production (U30),
    /// signed in through Unity's Authentication package with Targeting off, so signing in sends no device attributes. The
    /// player calls the game's Cloud Code module over HTTPS with its own token, which is Cloud Code's public client API, and
    /// deletes its own data and its account as the phone will. Nothing in play uses it yet, since the first online feature
    /// is P15's: only the sign-in test, which runs on demand. Each call is a coroutine that reports its outcome once, when
    /// it ends; the player's token is read when a request is made and is never kept or logged.
    /// </summary>
    public sealed class CloudPlayer
    {
        /// <summary>The project's one environment (U30).</summary>
        private const string Environment = "production";

        /// <summary>How long a call to the module may take before the request gives up.</summary>
        private const int TimeoutSeconds = 30;

        private const long HttpOk = 200;

        private CloudPlayer(string id) => Id = id;

        /// <summary>The account's id, which names the player's data in every service.</summary>
        public string Id { get; }

        /// <summary>
        /// Starts Unity's services if they have not started, then signs in a new anonymous player in the profile, the
        /// PlayerPrefs namespace that keeps a player's session: letters, digits, '-' and '_', at most 30. A player signed in
        /// already is signed out first, keeping its session, and the profile's saved session is forgotten, so the account is
        /// a new one.
        /// </summary>
        public static IEnumerator SignInAsNewPlayer(string profile, Action<CloudOutcome<CloudPlayer>> report)
        {
            if (UnityServices.State != ServicesInitializationState.Initialized)
            {
                Task start = UnityServices.InitializeAsync(new InitializationOptions().SetEnvironmentName(Environment).SetProfile(profile));
                yield return new WaitUntil(() => start.IsCompleted);
                if (OutcomeOf(start, "Unity's services did not start") is CloudOutcome.Failed notStarted)
                {
                    report(new CloudOutcome<CloudPlayer>.Failed(notStarted.Reason));
                    yield break;
                }
            }

            IAuthenticationService authentication = AuthenticationService.Instance;
            authentication.Targeting.SetEnabled(false);
            if (authentication.IsSignedIn)
            {
                authentication.SignOut(clearCredentials: false);
            }

            if (!string.Equals(authentication.Profile, profile, StringComparison.Ordinal))
            {
                authentication.SwitchProfile(profile);
            }

            if (authentication.SessionTokenExists)
            {
                authentication.ClearSessionToken();
            }

            Task signIn = authentication.SignInAnonymouslyAsync();
            yield return new WaitUntil(() => signIn.IsCompleted);
            if (OutcomeOf(signIn, "The anonymous sign-in failed") is CloudOutcome.Failed notSignedIn)
            {
                report(new CloudOutcome<CloudPlayer>.Failed(notSignedIn.Reason));
            }
            else
            {
                report(new CloudOutcome<CloudPlayer>.Done(new CloudPlayer(authentication.PlayerId)));
            }
        }

        /// <summary>
        /// Sends a won level's record to the module's SubmitWin and reports the module's answer: accepted, with what the win
        /// earned, or refused, with the first check the record failed.
        /// </summary>
        public IEnumerator SubmitWin(ActionRecord<Exit> record, Action<CloudOutcome<WinAnswer>> report)
        {
            ModuleCall call = ModuleCall.SubmitWin(record);
            CloudOutcome<string> reply = Unanswered(call);
            yield return Send(call, outcome => reply = outcome);
            report(reply switch
            {
                CloudOutcome<string>.Done done => AnswerIn(done.Value),
                CloudOutcome<string>.Failed failed => new CloudOutcome<WinAnswer>.Failed(failed.Reason),
                _ => throw new ArgumentOutOfRangeException(nameof(reply), reply, "A call reports done or failed."),
            });
        }

        /// <summary>Deletes the player's Cloud Save data, in each access class, through the module's DeleteMyData.</summary>
        public IEnumerator DeleteMyData(Action<CloudOutcome> report)
        {
            ModuleCall call = ModuleCall.DeleteMyData();
            CloudOutcome<string> reply = Unanswered(call);
            yield return Send(call, outcome => reply = outcome);
            if (reply is CloudOutcome<string>.Failed failed)
            {
                report(new CloudOutcome.Failed(failed.Reason));
            }
            else
            {
                report(new CloudOutcome.Done());
            }
        }

        /// <summary>
        /// Deletes the player's account the phone's way, with DeleteAccountAsync, which also forgets its session. The account
        /// goes last, once every other piece of the player's data is gone (Q115).
        /// </summary>
        public IEnumerator DeleteAccount(Action<CloudOutcome> report)
        {
            Task deletion = AuthenticationService.Instance.DeleteAccountAsync();
            yield return new WaitUntil(() => deletion.IsCompleted);
            report(OutcomeOf(deletion, "The account was not deleted"));
        }

        /// <summary>
        /// Posts the call to the module with the signed-in player's token and reports the body of a 200 answer. Any other
        /// answer fails with its status and Cloud Code's error text, and no answer with the request's error.
        /// </summary>
        private static IEnumerator Send(ModuleCall call, Action<CloudOutcome<string>> report)
        {
            string projectId = Application.cloudProjectId;
            if (string.IsNullOrEmpty(projectId))
            {
                report(new CloudOutcome<string>.Failed(call.Function + " was not sent: the game is linked to no Unity Cloud project."));
                yield break;
            }

            IAuthenticationService authentication = AuthenticationService.Instance;
            if (!authentication.IsAuthorized)
            {
                report(new CloudOutcome<string>.Failed(call.Function + " was not sent: no player is signed in."));
                yield break;
            }

            using var request = new UnityWebRequest(call.AddressIn(projectId), UnityWebRequest.kHttpVerbPOST)
            {
                uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(call.Body)),
                downloadHandler = new DownloadHandlerBuffer(),
                timeout = TimeoutSeconds,
            };
            request.SetRequestHeader("Content-Type", "application/json");
            request.SetRequestHeader("Authorization", "Bearer " + authentication.AccessToken);
            yield return request.SendWebRequest();
            if (request.result == UnityWebRequest.Result.Success && request.responseCode == HttpOk)
            {
                report(new CloudOutcome<string>.Done(request.downloadHandler.text));
            }
            else if (request.result == UnityWebRequest.Result.ProtocolError || request.result == UnityWebRequest.Result.Success)
            {
                report(new CloudOutcome<string>.Failed(
                    call.Function + " answered " + request.responseCode.ToString(CultureInfo.InvariantCulture) + ": " + request.downloadHandler.text));
            }
            else
            {
                report(new CloudOutcome<string>.Failed(call.Function + " got no answer: " + request.error));
            }
        }

        /// <summary>What a call reports until its request ends: it has had no answer.</summary>
        private static CloudOutcome<string> Unanswered(ModuleCall call) =>
            new CloudOutcome<string>.Failed(call.Function + " ended without an outcome.");

        /// <summary>SubmitWin's answer in Cloud Code's reply; a reply that does not read fails with each problem found.</summary>
        private static CloudOutcome<WinAnswer> AnswerIn(string reply)
        {
            switch (WinAnswerJson.Read(reply))
            {
                case FileLoadResult<WinAnswer>.Loaded loaded:
                    return new CloudOutcome<WinAnswer>.Done(loaded.Value);
                case FileLoadResult<WinAnswer>.Invalid invalid:
                    var problems = new StringBuilder("SubmitWin's answer does not read:");
                    foreach (FileProblem problem in invalid.Problems)
                    {
                        problems.Append(' ').Append(problem.Path).Append(' ').Append(problem.Message).Append(';');
                    }

                    return new CloudOutcome<WinAnswer>.Failed(problems.ToString());
                case var other:
                    throw new UnknownEngineCaseException(other);
            }
        }

        /// <summary>The finished task's outcome: done, or failed with its exception's type and message, or cancelled.</summary>
        private static CloudOutcome OutcomeOf(Task finished, string failure)
        {
            if (finished.IsCanceled)
            {
                return new CloudOutcome.Failed(failure + ": the task was cancelled.");
            }

            Exception? cause = finished.Exception?.InnerException ?? finished.Exception;
            if (cause != null)
            {
                return new CloudOutcome.Failed(failure + ": " + cause.GetType().Name + ": " + cause.Message);
            }

            return new CloudOutcome.Done();
        }
    }
}
