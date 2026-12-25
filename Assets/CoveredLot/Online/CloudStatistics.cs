using System;
using System.Collections;
using System.Globalization;
using System.Text;
using CoveredLot.Core.Data;
using SharedClient.Analytics;
using UnityEngine;
using UnityEngine.Networking;

namespace CoveredLot.Online
{
    /// <summary>
    /// Unity's statistics over the web (Q112; <see cref="StatisticsCall"/>). The events go there without a sign-in, so that
    /// nothing joins them to the player's account online, and a player who has none can share too. Unity's own package for
    /// them is not in the game: it sends events of its own beside the game's, one every minute among them, and with each the
    /// phone's installation id and the id of a player who is signed in.
    /// </summary>
    public sealed class CloudStatistics : IStatisticsServer
    {
        /// <summary>The longest a request may take.</summary>
        private const int TimeoutSeconds = 30;

        private readonly Action<IEnumerator> _run;

        /// <param name="run">Starts a coroutine on the game's object.</param>
        public CloudStatistics(Action<IEnumerator> run) => _run = run;

        /// <summary>An id for a player who chooses to share how they play: made at random, and used for nothing else.</summary>
        public static TesterId NewPlayer() => TesterId.Parse(Guid.NewGuid().ToString("D", CultureInfo.InvariantCulture)).TryGet(out TesterId player)
            ? player
            : throw new InvalidOperationException("A UUID is no player's id any more.");

        public void Post(string body, Action<StatisticsAnswer> answered) => _run(Posting(body, answered));

        private static IEnumerator Posting(string body, Action<StatisticsAnswer> answered)
        {
            string projectId = Application.cloudProjectId;
            if (string.IsNullOrEmpty(projectId))
            {
                Debug.LogWarning("The play data was not sent: the game is linked to no Unity Cloud project.");
                answered(StatisticsAnswer.Refused);
                yield break;
            }

            using var request = new UnityWebRequest(StatisticsCall.AddressIn(projectId), UnityWebRequest.kHttpVerbPOST)
            {
                uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body)),
                downloadHandler = new DownloadHandlerBuffer(),
                timeout = TimeoutSeconds,
            };
            request.SetRequestHeader("Content-Type", "application/json");
            yield return request.SendWebRequest();
            bool isAnswered = request.result == UnityWebRequest.Result.Success || request.result == UnityWebRequest.Result.ProtocolError;
            StatisticsAnswer answer = isAnswered ? StatisticsCall.AnswerOf(request.responseCode) : StatisticsAnswer.NoAnswer;
            if (isAnswered && answer != StatisticsAnswer.Taken)
            {
                Debug.LogWarning("Unity's statistics did not take the play data: they answered " + request.responseCode.ToString(CultureInfo.InvariantCulture) + ".");
            }

            answered(answer);
        }
    }
}
