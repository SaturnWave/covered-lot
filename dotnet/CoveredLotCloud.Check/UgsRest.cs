using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace CoveredLotCloud.Check
{
    /// <summary>
    /// Unity's public HTTPS APIs as a player of the production environment reaches them (U30): the anonymous sign-up, the
    /// Cloud Code module's endpoints, the player's own Cloud Save items in each access class a player reads, and the test
    /// board. Every call after the sign-up carries the player's token, the environment comes with it.
    /// </summary>
    public sealed class UgsRest
    {
        private const string Environment = "production";
        private const string Module = "CoveredLotCloud";

        private readonly HttpClient _http;
        private readonly string _projectId;

        public UgsRest(HttpClient http, string projectId)
        {
            _http = http;
            _projectId = projectId;
        }

        /// <summary>A new anonymous player; throws <see cref="CheckBrokeOffException"/> when the sign-up gives none.</summary>
        public async Task<TestPlayer> SignUpAsync()
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "https://player-auth.services.api.unity.com/v1/authentication/anonymous");
            request.Headers.Add("ProjectId", _projectId);
            request.Headers.Add("UnityEnvironment", Environment);
            request.Content = JsonContent(new JObject());
            Reply reply = await SendAsync(request);
            if (reply.Status != HttpStatusCode.OK || !(reply.Json() is JObject body)
                || !(body.Value<string>("userId") is string id) || !(body.Value<string>("idToken") is string token))
            {
                // The body is not shown: a sign-up that half worked may still hold the player's tokens.
                throw new CheckBrokeOffException(
                    "The anonymous sign-up answered " + ((int)reply.Status).ToString(System.Globalization.CultureInfo.InvariantCulture) + " with no player.");
            }

            return new TestPlayer(id, token);
        }

        /// <summary>Calls one of the module's endpoints as the player.</summary>
        public Task<Reply> CallAsync(TestPlayer player, string endpoint, JObject parameters) =>
            SendAsync(player, HttpMethod.Post,
                "https://cloud-code.services.api.unity.com/v1/projects/" + _projectId + "/modules/" + Module + "/" + endpoint,
                new JObject { ["params"] = parameters });

        /// <summary>The player's items of an access class a player reads: "" for Default, "protected/" or "public/".</summary>
        public Task<Reply> ItemsAsync(TestPlayer player, string accessClassPath) =>
            SendAsync(player, HttpMethod.Get,
                "https://cloud-save.services.api.unity.com/v1/data/projects/" + _projectId + "/players/" + player.Id + "/" + accessClassPath + "items",
                null);

        public Task<Reply> BoardScoreAsync(TestPlayer player, string board) =>
            SendAsync(player, HttpMethod.Get, BoardScoreUrl(player, board), null);

        /// <summary>Writes a score to the board as the player, which the access rule must deny.</summary>
        public Task<Reply> WriteBoardScoreAsync(TestPlayer player, string board, int score) =>
            SendAsync(player, HttpMethod.Post, BoardScoreUrl(player, board), new JObject { ["score"] = score });

        private string BoardScoreUrl(TestPlayer player, string board) =>
            "https://leaderboards.services.api.unity.com/v1/projects/" + _projectId + "/leaderboards/" + board + "/scores/players/" + player.Id;

        private async Task<Reply> SendAsync(TestPlayer player, HttpMethod method, string url, JObject? body)
        {
            using var request = new HttpRequestMessage(method, url);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", player.Token);
            if (body is not null)
            {
                request.Content = JsonContent(body);
            }

            return await SendAsync(request);
        }

        private async Task<Reply> SendAsync(HttpRequestMessage request)
        {
            using HttpResponseMessage response = await _http.SendAsync(request);
            return new Reply(response.StatusCode, await response.Content.ReadAsStringAsync());
        }

        private static StringContent JsonContent(JObject body) =>
            new(body.ToString(Formatting.None), Encoding.UTF8, "application/json");
    }

    /// <summary>A service's answer: its status and its body as sent.</summary>
    public sealed class Reply
    {
        public Reply(HttpStatusCode status, string text)
        {
            Status = status;
            Text = text;
        }

        public HttpStatusCode Status { get; }

        public string Text { get; }

        /// <summary>The body as JSON; a JSON null when it is empty or not JSON.</summary>
        public JToken Json()
        {
            if (Text.Length == 0)
            {
                return JValue.CreateNull();
            }

            try
            {
                return JToken.Parse(Text);
            }
            catch (JsonReaderException)
            {
                return JValue.CreateNull();
            }
        }

        /// <summary>The status and at most the body's first 300 characters, for a failure's line. A body holds no token.</summary>
        public string Describe() =>
            ((int)Status).ToString(System.Globalization.CultureInfo.InvariantCulture) + " " + (Text.Length > 300 ? string.Concat(Text.AsSpan(0, 300), "...") : Text);
    }

    /// <summary>A step after which the run cannot go on, such as a sign-up that gives no player.</summary>
    public sealed class CheckBrokeOffException : Exception
    {
        public CheckBrokeOffException()
        {
        }

        public CheckBrokeOffException(string message)
            : base(message)
        {
        }

        public CheckBrokeOffException(string message, Exception inner)
            : base(message, inner)
        {
        }
    }
}
