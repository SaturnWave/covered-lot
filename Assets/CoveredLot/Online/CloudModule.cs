using System;
using System.Collections;
using System.Globalization;
using System.Text;
using CoveredLot.Core;
using CoveredLot.Core.Online;
using PuzzleCore;
using PuzzleCore.Json;
using SharedClient;
using UnityEngine;
using UnityEngine.Networking;

namespace CoveredLot.Online
{
    /// <summary>
    /// One of the game's modules on Unity Cloud as one player reaches it (Q171, <see cref="GameModule"/>): over HTTPS with the
    /// player's own token, which is Cloud Code's public client API. The token is asked for when a request is made, and is neither
    /// kept here nor logged. Each call is a coroutine that reports its outcome once, when it ends. Each answer's Date header, the
    /// server's clock, goes to <see cref="ServerClockRead"/>, and <see cref="GameIsTooOld"/> hears when the module no longer has
    /// what a call asks for.
    /// </summary>
    internal sealed class CloudModule
    {
        /// <summary>How long a call may take before the request gives up.</summary>
        private const int TimeoutSeconds = 30;

        private const long HttpOk = 200;

        /// <summary>The HTTP header that carries the server's clock, as RFC 1123 writes it.</summary>
        private const string DateHeader = "Date";

        private readonly GameModule _module;
        private readonly Func<Option<string>> _token;

        /// <param name="module">The module the game calls.</param>
        /// <param name="token">The player's token as it is now; None while they are not signed in.</param>
        public CloudModule(GameModule module, Func<Option<string>> token)
        {
            _module = module;
            _token = token;
        }

        /// <summary>What to do with the server's clock, as each answer's Date header gives it, to the second. Nothing by default.</summary>
        public Action<UtcInstant> ServerClockRead { get; set; } = _ => { };

        /// <summary>What to do when an answer says that the server no longer has what this version of the game asks for. Nothing by default.</summary>
        public Action GameIsTooOld { get; set; } = () => { };

        /// <summary>What a call reports until its request ends: it has had no answer.</summary>
        private static CloudOutcome<string> Unanswered(ModuleCall call) =>
            new CloudOutcome<string>.Failed(call.Function + " ended without an outcome.");

        /// <summary>Makes a call and reports its answer as this reads it.</summary>
        public IEnumerator Ask<T>(ModuleCall call, Func<string, FileLoadResult<T>> read, Action<CloudOutcome<T>> report)
            where T : class
        {
            CloudOutcome<string> reply = Unanswered(call);
            yield return Send(call, outcome => reply = outcome);
            report(Read(call, reply, read));
        }

        /// <summary>Makes a call whose answer says only that it was done.</summary>
        public IEnumerator Do(ModuleCall call, Action<CloudOutcome> report)
        {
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
        /// Posts the call to the module with the player's token and reports the body of a 200 answer. Any other answer fails with
        /// its status and Cloud Code's error text, and no answer with the request's error. The clock of any answer with a Date
        /// header that reads goes to <see cref="ServerClockRead"/> first, and one that says that the game is too old
        /// (<see cref="ModuleRefusal"/>) is told of before the call fails.
        /// </summary>
        private IEnumerator Send(ModuleCall call, Action<CloudOutcome<string>> report)
        {
            string projectId = Application.cloudProjectId;
            if (string.IsNullOrEmpty(projectId))
            {
                report(new CloudOutcome<string>.Failed(call.Function + " was not sent: the game is linked to no Unity Cloud project."));
                yield break;
            }

            if (!_token().TryGet(out string? token))
            {
                report(new CloudOutcome<string>.Failed(call.Function + " was not sent: no player is signed in."));
                yield break;
            }

            using var request = new UnityWebRequest(call.AddressIn(projectId, _module), UnityWebRequest.kHttpVerbPOST)
            {
                uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(call.Body)),
                downloadHandler = new DownloadHandlerBuffer(),
                timeout = TimeoutSeconds,
            };
            request.SetRequestHeader("Content-Type", "application/json");
            request.SetRequestHeader("Authorization", "Bearer " + token);
            yield return request.SendWebRequest();
            if (ServerClockOf(request).TryGet(out UtcInstant serverNow))
            {
                ServerClockRead(serverNow);
            }

            if (request.result == UnityWebRequest.Result.Success && request.responseCode == HttpOk)
            {
                report(new CloudOutcome<string>.Done(request.downloadHandler.text));
            }
            else if (request.result == UnityWebRequest.Result.ProtocolError || request.result == UnityWebRequest.Result.Success)
            {
                if (ModuleRefusal.SaysTooOld(request.responseCode, request.downloadHandler.text))
                {
                    GameIsTooOld();
                }

                report(new CloudOutcome<string>.Failed(
                    call.Function + " answered " + request.responseCode.ToString(CultureInfo.InvariantCulture) + ": " + request.downloadHandler.text));
            }
            else
            {
                report(new CloudOutcome<string>.Failed(call.Function + " got no answer: " + request.error));
            }
        }

        /// <summary>The server's clock as the answer's Date header gives it (RFC 1123, in UTC), to the second; None without a header that reads.</summary>
        private static Option<UtcInstant> ServerClockOf(UnityWebRequest request)
        {
            string? date = request.GetResponseHeader(DateHeader);
            return date is not null
                && DateTimeOffset.TryParseExact(date, "r", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out DateTimeOffset at)
                ? Option.Some(new UtcInstant(at.ToUnixTimeSeconds()))
                : Option.None<UtcInstant>();
        }

        /// <summary>
        /// The answer in a call's reply, as the reader reads it; a reply that does not read fails with the paths of the
        /// problems found, but not their wording, which may quote what the answer holds, such as a lot's text.
        /// </summary>
        private static CloudOutcome<T> Read<T>(ModuleCall call, CloudOutcome<string> reply, Func<string, FileLoadResult<T>> read)
            where T : class
        {
            switch (reply)
            {
                case CloudOutcome<string>.Failed failed:
                    return new CloudOutcome<T>.Failed(failed.Reason);
                case CloudOutcome<string>.Done done:
                    switch (read(done.Value))
                    {
                        case FileLoadResult<T>.Loaded loaded:
                            return new CloudOutcome<T>.Done(loaded.Value);
                        case FileLoadResult<T>.Invalid invalid:
                            var paths = new StringBuilder(call.Function + "'s answer does not read at:");
                            foreach (FileProblem problem in invalid.Problems)
                            {
                                paths.Append(' ').Append(problem.Path).Append(';');
                            }

                            return new CloudOutcome<T>.Failed(paths.ToString());
                        case var other:
                            throw new UnknownEngineCaseException(other);
                    }

                default:
                    throw new ArgumentOutOfRangeException(nameof(reply), reply, "A call reports done or failed.");
            }
        }
    }
}
