using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;

namespace CoveredLotCloud.Check
{
    /// <summary>
    /// The live check's steps for one test player (docs/unity-cloud-lead-part.md section 5, steps 3 to 6): the win is
    /// accepted with the answer the module's own code gives offline, and the player's Protected item and board score hold
    /// what it earned; each copy the server must refuse is refused, with the refusal the module's code gives, and changes
    /// nothing; a score the player writes straight to the board is denied; and DeleteMyData leaves the player no Cloud Save
    /// item. Each expectation becomes a line of the report; a failed one does not stop the steps after it.
    /// </summary>
    public sealed class LiveCheck
    {
        private const string SubmitWin = "SubmitWin";
        private const string DeleteMyData = "DeleteMyData";

        private readonly UgsRest _ugs;
        private readonly TestPlayer _player;
        private readonly TestRecords _records;
        private readonly WinCheck _judge;
        private readonly List<string> _failures = new();

        public LiveCheck(UgsRest ugs, TestPlayer player, TestRecords records, WinCheck judge)
        {
            _ugs = ugs;
            _player = player;
            _records = records;
            _judge = judge;
        }

        /// <summary>Each failed expectation, in the order of the steps.</summary>
        public IReadOnlyList<string> Failures => _failures;

        /// <summary>Steps 3 to 5.</summary>
        public async Task RunAsync()
        {
            BestStars earned = await SendTheWinAsync();
            await SendTheRefusedCopiesAsync(earned);
            await WriteAScoreAsThePlayerAsync();
        }

        /// <summary>Step 6's Cloud Save part: DeleteMyData, then no item in any access class the player reads.</summary>
        public async Task DeleteCloudSaveAsync()
        {
            Reply deleted = await _ugs.CallAsync(_player, DeleteMyData, new JObject());
            Expect(deleted.Status == HttpStatusCode.OK, "DeleteMyData answers 200", deleted);
            foreach (string accessClass in new[] { "", "protected/", "public/" })
            {
                Reply items = await _ugs.ItemsAsync(_player, accessClass);
                Expect(items.Status == HttpStatusCode.OK && ItemCount(items) == 0, "the player reads no " + Named(accessClass) + " item after DeleteMyData", items);
            }
        }

        private async Task<BestStars> SendTheWinAsync()
        {
            WinVerdict.Accepted win = _judge.Judge(_records.Won) as WinVerdict.Accepted
                ?? throw new InvalidOperationException("The module's own check does not accept the won record.");
            BestStars earned = BestStars.None.With(win.Level.Level, win.Stars);

            Reply answer = await SubmitAsync(_records.Won);
            Expect(answer.Status == HttpStatusCode.OK && JToken.DeepEquals(Output(answer), JToken.FromObject(SubmitWinAnswer.Accepted(win, earned))),
                "the won record is accepted with the answer the module gives offline", answer);
            await ExpectStoredAsync(earned, "after the win");
            return earned;
        }

        private async Task SendTheRefusedCopiesAsync(BestStars earned)
        {
            var copies = new[]
            {
                ("the lost attempt", _records.Lost),
                ("the path cut short", _records.CutShort),
                ("the unlisted level", _records.UnlistedLevel),
                ("the changed fingerprint", _records.ChangedFingerprint),
            };
            foreach ((string name, string record) in copies)
            {
                WinVerdict.Refused refused = _judge.Judge(record) as WinVerdict.Refused
                    ?? throw new InvalidOperationException("The module's own check does not refuse " + name + ".");
                Reply answer = await SubmitAsync(record);
                Expect(answer.Status == HttpStatusCode.OK && JToken.DeepEquals(Output(answer), JToken.FromObject(SubmitWinAnswer.Refused(refused.Reason))),
                    name + " is refused as " + SubmitWinAnswer.WireName(refused.Reason), answer);
            }

            await ExpectStoredAsync(earned, "after the refused records");
        }

        private async Task WriteAScoreAsThePlayerAsync()
        {
            Reply written = await _ugs.WriteBoardScoreAsync(_player, ProgressStore.TestBoard, 99);
            Expect(written.Status == HttpStatusCode.Forbidden, "a score the player writes straight to the board is denied (403)", written);
        }

        /// <summary>The player's Protected item and board score hold the bests and their total.</summary>
        private async Task ExpectStoredAsync(BestStars best, string when)
        {
            Reply items = await _ugs.ItemsAsync(_player, "protected/");
            JToken? stored = ResultsOf(items)?.OfType<JObject>()
                .FirstOrDefault(item => string.Equals(item.Value<string>("key"), BestStars.Key, StringComparison.Ordinal))?["value"];
            Expect(items.Status == HttpStatusCode.OK && ItemCount(items) == 1 && JToken.DeepEquals(stored, best.ToJson()),
                "the Protected item holds the bests " + when, items);

            Reply score = await _ugs.BoardScoreAsync(_player, ProgressStore.TestBoard);
            Expect(score.Status == HttpStatusCode.OK && score.Json() is JObject entry && entry["score"] is JValue value
                    && value.Type is JTokenType.Integer or JTokenType.Float && value.Value<double>() == best.Total,
                "the board score is " + best.Total.ToString(CultureInfo.InvariantCulture) + " " + when, score);
        }

        private Task<Reply> SubmitAsync(string record) => _ugs.CallAsync(_player, SubmitWin, new JObject { ["record"] = record });

        /// <summary>The "output" of a Cloud Code answer; null when the body has none.</summary>
        private static JToken? Output(Reply answer) => answer.Json() is JObject body ? body["output"] : null;

        /// <summary>The "results" of a Cloud Save answer; null when the body has none.</summary>
        private static JArray? ResultsOf(Reply items) => items.Json() is JObject body && body["results"] is JArray results ? results : null;

        /// <summary>How many items a Cloud Save answer lists; -1 when the body lists none, so no count check passes on it.</summary>
        private static int ItemCount(Reply items) => ResultsOf(items)?.Count ?? -1;

        private static string Named(string accessClass) => accessClass.Length == 0 ? "Default" : accessClass.TrimEnd('/');

        private void Expect(bool held, string expectation, Reply reply)
        {
            Console.WriteLine((held ? "ok: " : "FAILED: ") + expectation);
            if (!held)
            {
                _failures.Add(expectation + " (answer: " + _player.Mask(reply.Describe()) + ")");
            }
        }
    }
}
