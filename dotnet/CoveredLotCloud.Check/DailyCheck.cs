using System.Linq;
using System.Net;
using System.Threading.Tasks;
using CoveredLot.Core.Online;
using Newtonsoft.Json.Linq;
using PuzzleCore;

namespace CoveredLotCloud.Check
{
    /// <summary>
    /// The live check's Daily Lot steps (docs/daily-lot-server.md section 4, items 1 and 2) on today's test board, which the
    /// pool must hold. The first test player opens the board and sends the par path's win twice at once: one is counted as
    /// won at the par, in figures that count it, and the other is refused as already counted, as is the win sent once more.
    /// The player's record, a second GetDaily and one that only looks then hold the result, and four copies are refused at the
    /// module's first checks, changing nothing. A second test player looks at the day, which opens nothing, as the win sent
    /// before opening the day shows, then sends the path cut short and the path with a spare, each refused, and its record
    /// holds only the opened attempt. Other players change the day's figures
    /// too, so the check sees only that they count the win. A step whose answer the next steps need breaks the steps off
    /// when it fails.
    /// </summary>
    public sealed class DailyCheck
    {
        private const string DayTurned = "The UTC day turned during the check; run it again.";

        private readonly UgsRest _ugs;
        private readonly TestPlayers _players;
        private readonly CheckReport _report;

        public DailyCheck(UgsRest ugs, TestPlayers players, CheckReport report)
        {
            _ugs = ugs;
            _players = players;
            _report = report;
        }

        /// <summary>The steps of the first test player, then those of a second one, made for them.</summary>
        public async Task RunAsync(TestPlayer first)
        {
            ServedBoard board = await OpenAsync(first, Option.None<ServedBoard>());
            DailyDay day = DailyRecords.DayOf(board);
            DailyRecords records = DailyRecords.Of(board);
            PlayerDaily counted = PlayerDaily.None.Opening(day).Counting(day, records.Win);

            await SendTheWinTwiceAtOnceAsync(first, records);
            await ExpectRecordAsync(first, counted, "the counted win", "after the win");
            await ExpectCountedAsync(first, "GetDaily", new JObject(), board, records.Win);
            await ExpectCountedAsync(first, "a GetDaily that only looks", Looking(), board, records.Win);
            await SendTheRefusedCopiesAsync(first, records);
            await ExpectRecordAsync(first, counted, "the counted win", "after the refused copies");

            TestPlayer second = await _players.SignUpAsync();
            Reply look = await _ugs.CallAsync(second, ModuleCall.GetDailyFunction, Looking());
            _report.Expect(DailyReplies.IsNoBoard(look), "a GetDaily that only looks holds no board for " + second + ", who has not opened the day", look);
            await ExpectRefusedAsync(second, records.Won, DailyRefusal.NotOpened, "the win of a player who has not opened the day");
            await OpenAsync(second, Option.Some(board));
            await ExpectRefusedAsync(second, records.CutShort, DailyRefusal.NotFinished, "the par path cut short of its last exit");
            await ExpectRefusedAsync(second, records.WithASpare, DailyRefusal.InvalidReplay, "the path's first exit followed by a spare");
            await ExpectRecordAsync(second, PlayerDaily.None.Opening(day), "only the opened attempt", "after its refused records");
        }

        /// <summary>
        /// GetDaily as the player, which must open today's board: the board <paramref name="servedBefore"/> when one is given.
        /// Breaks the steps off when the pool holds no board today, when the answer opens no board for the player, or when
        /// the UTC day turned since the board was served before.
        /// </summary>
        private async Task<ServedBoard> OpenAsync(TestPlayer player, Option<ServedBoard> servedBefore)
        {
            Reply reply = await _ugs.CallAsync(player, ModuleCall.GetDailyFunction, new JObject());
            if (DailyReplies.IsNoBoard(reply))
            {
                throw new CheckBrokeOffException("The pool holds no board for today: fill it with tools/daily-pool.sh, then run the check again.");
            }

            ThrowIfTheDayTurned(reply, servedBefore);
            string expectation = "GetDaily opens today's board for " + player;
            if (!DailyReplies.OpenIn(reply).TryGet(out ServedBoard? board)
                || (servedBefore.TryGet(out ServedBoard? before) && !DailyReplies.SameBoard(board, before)))
            {
                _report.Expect(false, expectation, reply);
                throw new CheckBrokeOffException("GetDaily did not open today's board for " + player + ".");
            }

            _report.Expect(true, expectation, reply);
            return board;
        }

        private async Task SendTheWinTwiceAtOnceAsync(TestPlayer player, DailyRecords records)
        {
            Reply[] answers = await Task.WhenAll(SubmitAsync(player, records.Won), SubmitAsync(player, records.Won));
            int countedAsTheWin = answers.Count(answer => DailyReplies.CountedIn(answer).TryGet(out DailyRecordAnswer.Counted? counted)
                && DailyResults.Same(counted.Result, records.Win) && DailyReplies.CountsTheWin(counted.Figures, records.Win));
            int refused = answers.Count(answer => DailyReplies.IsRefusedAs(answer, DailyRefusal.AlreadyCounted));
            _report.Expect(countedAsTheWin == 1 && refused == 1,
                "of the win " + player + " sends twice at once, one is counted as " + DailyResults.Describe(records.Win)
                + " in figures that count it, and the other is refused as " + DailyAnswerJson.NameOf(DailyRefusal.AlreadyCounted),
                string.Join(" | ", answers.Select(answer => answer.Describe())));

            Reply again = await SubmitAsync(player, records.Won);
            _report.Expect(DailyReplies.IsRefusedAs(again, DailyRefusal.AlreadyCounted),
                "the win sent once more is refused as " + DailyAnswerJson.NameOf(DailyRefusal.AlreadyCounted), again);
        }

        /// <summary>A GetDaily after the win serves the player the same board, with its counted result and figures that count it.</summary>
        private async Task ExpectCountedAsync(TestPlayer player, string call, JObject parameters, ServedBoard board, DailyResult win)
        {
            Reply reply = await _ugs.CallAsync(player, ModuleCall.GetDailyFunction, parameters);
            ThrowIfTheDayTurned(reply, Option.Some(board));
            bool held = DailyReplies.CountedDayIn(reply).TryGet(out DailyAnswer.Counted? counted)
                && DailyReplies.SameBoard(counted.Board, board) && DailyResults.Same(counted.Result, win) && DailyReplies.CountsTheWin(counted.Figures, win);
            _report.Expect(held, call + " then serves " + player + " the board with its counted result, in figures that count it", reply);
        }

        /// <summary>The parameters of a GetDaily that only looks.</summary>
        private static JObject Looking() => new() { [ModuleCall.LookParameter] = true };

        private async Task SendTheRefusedCopiesAsync(TestPlayer player, DailyRecords records)
        {
            var copies = new[]
            {
                ("the win in Campaign mode", records.InCampaign, DailyRefusal.NotDaily),
                ("the win naming a fingerprint one digit away from the board's", records.ChangedFingerprint, DailyRefusal.UnknownBoard),
                ("the win naming tomorrow's level", records.ForTomorrow, DailyRefusal.UnknownBoard),
                ("the win naming the level of the day before yesterday", records.TooOld, DailyRefusal.TooLate),
            };
            foreach ((string name, string record, DailyRefusal reason) in copies)
            {
                await ExpectRefusedAsync(player, record, reason, name);
            }
        }

        private async Task ExpectRefusedAsync(TestPlayer player, string record, DailyRefusal reason, string name)
        {
            Reply answer = await SubmitAsync(player, record);
            _report.Expect(DailyReplies.IsRefusedAs(answer, reason), name + " is refused as " + DailyAnswerJson.NameOf(reason), answer);
        }

        /// <summary>The player's Protected daily record holds what the module's own code writes for these steps.</summary>
        private async Task ExpectRecordAsync(TestPlayer player, PlayerDaily expected, string what, string when)
        {
            Reply items = await _ugs.ItemsAsync(player, "protected/");
            _report.Expect(items.Status == HttpStatusCode.OK && JToken.DeepEquals(items.ItemValue(PlayerDaily.Key), expected.ToJson()),
                "the Protected item " + PlayerDaily.Key + " of " + player + " holds " + what + " " + when, items);
        }

        private Task<Reply> SubmitAsync(TestPlayer player, string record) =>
            _ugs.CallAsync(player, ModuleCall.SubmitDailyFunction, new JObject { [ModuleCall.RecordParameter] = record });

        /// <summary>Breaks the steps off when the answer serves a board of another day than the one served before.</summary>
        private static void ThrowIfTheDayTurned(Reply reply, Option<ServedBoard> servedBefore)
        {
            if (servedBefore.TryGet(out ServedBoard? before) && DailyReplies.ServedDayIn(reply).TryGet(out string? day) && day != before.Day)
            {
                throw new CheckBrokeOffException(DayTurned);
            }
        }
    }
}
