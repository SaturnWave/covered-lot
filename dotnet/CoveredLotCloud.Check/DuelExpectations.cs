using System.Threading.Tasks;
using CoveredLot.Core.Online;
using PuzzleCore;

namespace CoveredLotCloud.Check
{
    /// <summary>Which answer a BlockOpponent call must give.</summary>
    public enum DuelBlockKind
    {
        Blocked,
        Unknown,
    }

    /// <summary>What both duel checks expect of SubmitDuel's refusals, GetDuel and BlockOpponent, each expectation noted in the run's report.</summary>
    public sealed class DuelExpectations
    {
        private readonly DuelCalls _calls;
        private readonly CheckReport _report;

        public DuelExpectations(DuelCalls calls, CheckReport report)
        {
            _calls = calls;
            _report = report;
        }

        /// <summary>SubmitDuel refuses the player's record for the reason.</summary>
        public async Task RefusedAsync(TestPlayer player, string record, DuelRefusal reason, string what)
        {
            Reply reply = await _calls.SubmitAsync(player, record);
            bool held = DuelCalls.RecordAnswerIn(reply).TryGet(out DuelRecordAnswer? answer) && answer is DuelRecordAnswer.Refused refused && refused.Reason == reason;
            _report.Expect(held, "SubmitDuel refuses " + player + " " + what + " as " + DuelAnswerJson.NameOf(reason), reply);
        }

        /// <summary>GetDuel shows the player exactly these replays of the board's duel, as they were sent, and the board they were played on.</summary>
        public async Task ReplaysAsync(TestPlayer player, DuelBoard board, Option<string> mine, Option<string> theirs, string what)
        {
            Reply reply = await _calls.GetDuelAsync(player, board.Duel);
            bool held = DuelCalls.ReplaysIn(reply).TryGet(out DuelReplaysAnswer? answer)
                && answer is DuelReplaysAnswer.Replays replays && DuelCalls.IsOf(replays, board) && replays.Mine.Equals(mine) && replays.Theirs.Equals(theirs);
            _report.Expect(held, "GetDuel shows " + player + " " + what, reply);
        }

        /// <summary>BlockOpponent answers the player as given for the duel.</summary>
        public async Task BlockAsync(TestPlayer player, DuelId duel, DuelBlockKind expected, string what)
        {
            Reply reply = await _calls.BlockAsync(player, duel);
            bool held = DuelCalls.BlockIn(reply).TryGet(out DuelBlockAnswer? block)
                && (expected == DuelBlockKind.Blocked ? block is DuelBlockAnswer.Blocked : block is DuelBlockAnswer.Unknown);
            _report.Expect(held, "BlockOpponent of " + player + " answers " + (expected == DuelBlockKind.Blocked ? "Blocked" : "Unknown") + " for " + what, reply);
        }
    }
}
