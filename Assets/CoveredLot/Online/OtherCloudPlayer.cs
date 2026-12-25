using System;
using System.Collections;
using System.Globalization;
using System.Text;
using CoveredLot.Core.Accounts;
using CoveredLot.Core.Online;
using PuzzleCore;
using UnityEngine;
using UnityEngine.Networking;

namespace CoveredLot.Online
{
    /// <summary>
    /// An account of the player's beside the phone's own (docs/play-games.md): the one from an earlier phone that their Google
    /// Play Games is linked with. The phone stays signed in to its own meanwhile, so the game asks Unity's sign-in service for
    /// this one itself (<see cref="OtherAccountCall"/>), and keeps the key it gets in memory alone, for as long as this object
    /// lives. Each call is a coroutine that reports its outcome once, when it ends; no reason it gives holds what the sign-in
    /// service wrote, which may have the key or the player's code in it.
    /// </summary>
    internal sealed class OtherCloudPlayer
    {
        /// <summary>How long a call to the sign-in service may take before the request gives up.</summary>
        private const int TimeoutSeconds = 30;

        private const long HttpNotFound = 404;

        private readonly OtherAccount _account;
        private readonly CloudModule _module;

        private OtherCloudPlayer(GameModule module, OtherAccount account)
        {
            _account = account;
            _module = new CloudModule(module, () => Option.Some(account.Key));
        }

        public PlayerCode Code => _account.Code;

        /// <summary>What to do when an answer says that the server no longer has what this version of the game asks for. Nothing by default.</summary>
        public Action GameIsTooOld
        {
            get => _module.GameIsTooOld;
            set => _module.GameIsTooOld = value;
        }

        /// <summary>Signs in to the account that is linked with the Google Play Games of the code's player. It makes none: where none is linked it fails.</summary>
        public static IEnumerator SignIn(GameModule module, PlayGamesCode code, Action<CloudOutcome<OtherCloudPlayer>> report)
        {
            using var request = new UnityWebRequest(OtherAccountCall.SignInAddress, UnityWebRequest.kHttpVerbPOST)
            {
                uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(OtherAccountCall.SignInBody(code))),
                downloadHandler = new DownloadHandlerBuffer(),
            };
            request.SetRequestHeader("Content-Type", "application/json");
            yield return Send(request);
            if (request.result != UnityWebRequest.Result.Success)
            {
                report(new CloudOutcome<OtherCloudPlayer>.Failed("The sign-in to the other account " + EndOf(request)));
            }
            else if (OtherAccountCall.Read(request.downloadHandler.text).TryGet(out OtherAccount? account))
            {
                report(new CloudOutcome<OtherCloudPlayer>.Done(new OtherCloudPlayer(module, account)));
            }
            else
            {
                report(new CloudOutcome<OtherCloudPlayer>.Failed("The sign-in to the other account named none that can be used."));
            }
        }

        /// <summary>Asks the module what is kept of the player's progress in this account, and for their name in it.</summary>
        public IEnumerator GetProgress(Action<CloudOutcome<ProgressAnswer>> report) => _module.Ask(ModuleCall.GetProgress(), ProgressAnswerJson.Read, report);

        /// <summary>Deletes all that the module keeps of this account.</summary>
        public IEnumerator DeleteMyData(Action<CloudOutcome> report) => _module.Do(ModuleCall.DeleteMyData(), report);

        /// <summary>Deletes the account itself, last of all (Q115). One that is gone already is done with too.</summary>
        public IEnumerator DeleteAccount(Action<CloudOutcome> report)
        {
            using UnityWebRequest request = UnityWebRequest.Delete(OtherAccountCall.AddressOf(_account));
            request.SetRequestHeader("Authorization", "Bearer " + _account.Key);
            yield return Send(request);
            bool isGone = request.result == UnityWebRequest.Result.Success || request.responseCode == HttpNotFound;
            if (isGone)
            {
                report(new CloudOutcome.Done());
            }
            else
            {
                report(new CloudOutcome.Failed("The deletion of the other account " + EndOf(request)));
            }
        }

        private static UnityWebRequestAsyncOperation Send(UnityWebRequest request)
        {
            request.timeout = TimeoutSeconds;
            request.SetRequestHeader(OtherAccountCall.ProjectHeader, Application.cloudProjectId);
            request.SetRequestHeader(OtherAccountCall.EnvironmentHeader, OtherAccountCall.Environment);
            return request.SendWebRequest();
        }

        /// <summary>How a request ended that was not done, by its status alone, or by why it had no answer.</summary>
        private static string EndOf(UnityWebRequest request) => request.result == UnityWebRequest.Result.ProtocolError
            ? "answered " + request.responseCode.ToString(CultureInfo.InvariantCulture) + "."
            : "got no answer: " + request.error;
    }
}
