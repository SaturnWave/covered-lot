using System;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;
using CoveredLot.Core.Online;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using PuzzleCore;

namespace CoveredLotCloud.Check
{
    /// <summary>
    /// Unity's public HTTPS APIs as a player of the production environment reaches them (U30): the anonymous sign-up, the
    /// Cloud Code modules' endpoints, the player's own Cloud Save items in each access class a player reads, the project's
    /// game data (Cloud Save's custom items), which only the access probes call, and the test board. Every call after the
    /// sign-up carries the player's token, the environment comes with it.
    /// </summary>
    public sealed class UgsRest
    {
        private const string Environment = "production";

        private readonly HttpClient _http;
        private readonly string _projectId;

        public UgsRest(HttpClient http, string projectId)
        {
            _http = http;
            _projectId = projectId;
        }

        /// <summary>The start of every Cloud Save path of the project.</summary>
        private string CloudSaveProject => "https://cloud-save.services.api.unity.com/v1/data/projects/" + _projectId + "/";

        /// <summary>A new anonymous player; throws <see cref="CheckBrokeOffException"/> when the sign-up gives none.</summary>
        public Task<TestPlayer> SignUpAsync() => AuthenticateAsync("anonymous", new JObject(), "The anonymous sign-up");

        /// <summary>
        /// The player whose session token this is, signed in again with a new token; throws
        /// <see cref="CheckBrokeOffException"/> when the sign-in gives none.
        /// </summary>
        public Task<TestPlayer> SignInAsync(string session) =>
            AuthenticateAsync("session-token", new JObject { ["sessionToken"] = session }, "The session token's sign-in");

        /// <summary>The player an authentication call gives: its id, its token and its session token.</summary>
        private async Task<TestPlayer> AuthenticateAsync(string way, JObject body, string what)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "https://player-auth.services.api.unity.com/v1/authentication/" + way);
            request.Headers.Add("ProjectId", _projectId);
            request.Headers.Add("UnityEnvironment", Environment);
            request.Content = JsonContent(body);
            Reply reply = await SendAsync(request);
            if (reply.Status != HttpStatusCode.OK || !(reply.Json() is JObject answer)
                || !(answer.Value<string>("userId") is string id) || !(answer.Value<string>("idToken") is string token)
                || !(answer.Value<string>("sessionToken") is string session))
            {
                // The body is not shown: an answer that half worked may still hold the player's tokens.
                throw new CheckBrokeOffException(what + " answered " + ((int)reply.Status).ToString(CultureInfo.InvariantCulture) + " with no player.");
            }

            return new TestPlayer(id, token, session);
        }

        /// <summary>Calls one of the tests' module's endpoints as the player.</summary>
        public Task<Reply> CallAsync(TestPlayer player, string endpoint, JObject parameters) =>
            CallAsync(player, GameModule.Tests, endpoint, parameters);

        /// <summary>Calls an endpoint of one of the game's modules as the player.</summary>
        public Task<Reply> CallAsync(TestPlayer player, GameModule module, string endpoint, JObject parameters) =>
            CallAsync(player, GameModules.NameOf(module), endpoint, parameters);

        /// <summary>Calls an endpoint of a module, which need not be there, as the player.</summary>
        public Task<Reply> CallAsync(TestPlayer player, string module, string endpoint, JObject parameters) =>
            SendAsync(player, HttpMethod.Post,
                "https://cloud-code.services.api.unity.com/v1/projects/" + _projectId + "/modules/" + module + "/" + endpoint,
                new JObject { ["params"] = parameters });

        /// <summary>The player's items of an access class a player reads: "" for Default, "protected/" or "public/".</summary>
        public Task<Reply> ItemsAsync(TestPlayer player, string accessClassPath) =>
            SendAsync(player, HttpMethod.Get, CloudSaveProject + "players/" + player.Id + "/" + accessClassPath + "items", null);

        /// <summary>
        /// A call as the player on the project's game data, Cloud Save's custom items, at the path that follows the project,
        /// such as "custom/{id}/items". Only the access probes make one, and each must be refused.
        /// </summary>
        public Task<Reply> GameDataAsync(TestPlayer player, HttpMethod method, string path, JObject? body) =>
            SendAsync(player, method, CloudSaveProject + path, body);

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
        /// <summary>Access Control's error code for a call a project's access rule denies.</summary>
        private const long AccessRuleCode = 56;

        /// <summary>The most characters of a body that <see cref="Describe"/> shows.</summary>
        private const int MostShown = 300;

        /// <summary>What <see cref="Describe"/> shows in place of a board's text.</summary>
        private const string BoardShown = "<board>";

        public Reply(HttpStatusCode status, string text)
        {
            Status = status;
            Text = text;
        }

        public HttpStatusCode Status { get; }

        public string Text { get; }

        /// <summary>Whether a project's access rule denied the call: 403 with Access Control's code, the only proof that a rule matches the path.</summary>
        public bool IsDeniedByAccessRule => Status == HttpStatusCode.Forbidden && ErrorCode().TryGet(out long code) && code == AccessRuleCode;

        /// <summary>The body as JSON; a JSON null when it is empty or not JSON.</summary>
        public JToken Json() => Parsed(Text) ?? JValue.CreateNull();

        /// <summary>The "output" of a Cloud Code answer; null when the body has none.</summary>
        public JToken? Output() => Json() is JObject body ? body["output"] : null;

        /// <summary>The "results" of a Cloud Save answer; null when the body has none.</summary>
        public JArray? Results() => Json() is JObject body && body["results"] is JArray results ? results : null;

        /// <summary>How many items a Cloud Save answer lists; -1 when the body lists none, so no count check passes on it.</summary>
        public int ItemCount() => Results()?.Count ?? -1;

        /// <summary>The value of the item with the key in a Cloud Save answer; null when the answer lists no such item.</summary>
        public JToken? ItemValue(string key) =>
            Results()?.OfType<JObject>().FirstOrDefault(item => string.Equals(item.Value<string>("key"), key, StringComparison.Ordinal))?["value"];

        /// <summary>The "code" an error answer gives; none when its body gives no whole number there.</summary>
        public Option<long> ErrorCode() =>
            Json() is JObject body && body["code"] is JValue { Type: JTokenType.Integer } code
                ? Option.Some(code.Value<long>())
                : Option.None<long>();

        /// <summary>
        /// The status and at most the body's first 300 characters, for a failure's line. Each "text" member shows
        /// <c>&lt;board&gt;</c> in place of its value, since a Daily Lot answer's text is a board, and a body that is not
        /// JSON shows only its length. A body holds no token.
        /// </summary>
        public string Describe()
        {
            string status = ((int)Status).ToString(CultureInfo.InvariantCulture);
            if (Text.Length == 0)
            {
                return status + " (no body)";
            }

            if (!(Parsed(Text) is JToken json))
            {
                return status + " (" + Text.Length.ToString(CultureInfo.InvariantCulture) + " characters, not JSON)";
            }

            string body = WithoutBoards(json).ToString(Formatting.None);
            return status + " " + (body.Length > MostShown ? string.Concat(body.AsSpan(0, MostShown), "...") : body);
        }

        /// <summary>
        /// The status and the error code the body gives, and nothing else of the body: the line of a call that must be
        /// refused, whose body would hold the data it reached if it was not.
        /// </summary>
        public string StatusAndCode() =>
            ((int)Status).ToString(CultureInfo.InvariantCulture)
            + (ErrorCode().TryGet(out long code) ? ", code " + code.ToString(CultureInfo.InvariantCulture) : "");

        /// <summary>The text as JSON; null when it is empty or not JSON.</summary>
        private static JToken? Parsed(string text)
        {
            if (text.Length == 0)
            {
                return null;
            }

            try
            {
                return JToken.Parse(text);
            }
            catch (JsonReaderException)
            {
                return null;
            }
        }

        /// <summary>A copy of the JSON with the value of each "text" member, wherever it is, replaced.</summary>
        private static JToken WithoutBoards(JToken json)
        {
            JToken copy = json.DeepClone();
            if (copy is JContainer container)
            {
                foreach (JProperty text in container.Descendants().OfType<JProperty>()
                    .Where(property => string.Equals(property.Name, DailyAnswerJson.TextMember, StringComparison.Ordinal)).ToList())
                {
                    text.Value = new JValue(BoardShown);
                }
            }

            return copy;
        }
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
