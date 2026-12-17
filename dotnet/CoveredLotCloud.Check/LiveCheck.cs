using System;
using System.Globalization;
using System.Net;
using System.Threading.Tasks;
using CoveredLot.Core.Online;
using Newtonsoft.Json.Linq;

namespace CoveredLotCloud.Check
{
    /// <summary>
    /// The live check's steps for a won level (docs/unity-cloud-lead-part.md section 5, steps 3 to 5), as the first test
    /// player: the win is accepted with the answer the module's own code gives offline, and the player's Protected item and
    /// board score hold what it earned; each copy the server must refuse is refused, with the refusal the module's code
    /// gives, and changes nothing; and a score the player writes straight to the board is denied. Each expectation becomes
    /// a line of the report; a failed one does not stop the steps after it.
    /// </summary>
    public sealed class LiveCheck
    {
        private readonly UgsRest _ugs;
        private readonly TestPlayer _player;
        private readonly TestRecords _records;
        private readonly WinCheck _judge;
        private readonly CheckReport _report;

        public LiveCheck(UgsRest ugs, TestPlayer player, TestRecords records, WinCheck judge, CheckReport report)
        {
            _ugs = ugs;
            _player = player;
            _records = records;
            _judge = judge;
            _report = report;
        }

        /// <summary>Steps 3 to 5.</summary>
        public async Task RunAsync()
        {
            BestStars earned = await SendTheWinAsync();
            await SendTheRefusedCopiesAsync(earned);
            await WriteAScoreAsThePlayerAsync();
        }

        private async Task<BestStars> SendTheWinAsync()
        {
            WinVerdict.Accepted win = _judge.Judge(_records.Won) as WinVerdict.Accepted
                ?? throw new InvalidOperationException("The module's own check does not accept the won record.");
            BestStars earned = BestStars.None.With(win.Level.Level, win.Stars);

            Reply answer = await SubmitAsync(_records.Won);
            _report.Expect(answer.Status == HttpStatusCode.OK && JToken.DeepEquals(answer.Output(), JToken.FromObject(SubmitWinAnswer.Accepted(win, earned))),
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
                _report.Expect(answer.Status == HttpStatusCode.OK && JToken.DeepEquals(answer.Output(), JToken.FromObject(SubmitWinAnswer.Refused(refused.Reason))),
                    name + " is refused as " + WinAnswerJson.NameOf(refused.Reason), answer);
            }

            await ExpectStoredAsync(earned, "after the refused records");
        }

        private async Task WriteAScoreAsThePlayerAsync()
        {
            Reply written = await _ugs.WriteBoardScoreAsync(_player, ProgressStore.TestBoard, 99);
            _report.Expect(written.Status == HttpStatusCode.Forbidden, "a score the player writes straight to the board is denied (403)", written);
        }

        /// <summary>The player's Protected item and board score hold the bests and their total.</summary>
        private async Task ExpectStoredAsync(BestStars best, string when)
        {
            Reply items = await _ugs.ItemsAsync(_player, "protected/");
            _report.Expect(items.Status == HttpStatusCode.OK && items.ItemCount() == 1 && JToken.DeepEquals(items.ItemValue(BestStars.Key), best.ToJson()),
                "the Protected item holds the bests " + when, items);

            Reply score = await _ugs.BoardScoreAsync(_player, ProgressStore.TestBoard);
            _report.Expect(score.Status == HttpStatusCode.OK && score.Json() is JObject entry && entry["score"] is JValue value
                    && value.Type is JTokenType.Integer or JTokenType.Float && value.Value<double>() == best.Total,
                "the board score is " + best.Total.ToString(CultureInfo.InvariantCulture) + " " + when, score);
        }

        private Task<Reply> SubmitAsync(string record) => _ugs.CallAsync(_player, ModuleCall.SubmitWinFunction, new JObject { [ModuleCall.RecordParameter] = record });
    }
}
