using System;
using System.Linq;
using System.Threading.Tasks;
using CoveredLot.Core.Online;
using PuzzleCore;

namespace CoveredLotCloud.Check
{
    /// <summary>
    /// The live check's steps for the ready-made lines (Q232, docs/duel-server.md section 8), between the two players of a duel
    /// both have played, the first and the second. Each says one, which GetDuels shows the other as heard; the first line a
    /// player says stands, whatever a later call asks; no other text passes, and none goes to the opponent of a duel the player
    /// did not play. Once the second has blocked the first, it hears nothing from it and can say nothing to it, while the first
    /// is answered as before, so that nothing tells it of the block. After a friend duel a line passes too, and it goes with the
    /// data of the player who said it.
    /// </summary>
    public sealed class DuelLinesCheck
    {
        private const DuelLine FirstsLine = DuelLine.WellPlayed;
        private const DuelLine SecondsLine = DuelLine.GoodDuel;

        private readonly DuelCalls _calls;
        private readonly CheckReport _report;

        public DuelLinesCheck(DuelCalls calls, CheckReport report)
        {
            _calls = calls;
            _report = report;
        }

        /// <param name="first">The duel's first player.</param>
        /// <param name="second">Its second.</param>
        /// <param name="duel">The duel, which both have played.</param>
        /// <param name="unplayed">A duel that neither has.</param>
        public async Task EachSaysOneAsync(TestPlayer first, TestPlayer second, DuelId duel, DuelId unplayed)
        {
            await ExpectUnsaidAsync(first, duel, "not-a-line", "a text that is none of the lines");
            await ExpectUnsaidAsync(first, unplayed, DuelAnswerJson.NameOf(FirstsLine), "a line in a duel it did not play");
            await ExpectSaidAsync(first, duel, FirstsLine, FirstsLine, "its line to the second player");
            await ExpectSaidAsync(first, duel, DuelLine.Thanks, FirstsLine, "another line in the same duel");
            await ExpectTalkAsync(second, duel, talk => !talk.Said.HasValue && talk.Heard == Option.Some(FirstsLine) && !talk.IsBlocked, "the first player's line, and none of its own");
            await ExpectSaidAsync(second, duel, SecondsLine, SecondsLine, "its line to the first player");
            await ExpectTalkAsync(first, duel, talk => talk.Said == Option.Some(FirstsLine) && talk.Heard == Option.Some(SecondsLine), "both lines");
        }

        /// <summary>What is left of the lines once the second player has blocked the first.</summary>
        public async Task AfterTheBlockAsync(TestPlayer first, TestPlayer second, DuelId duel)
        {
            await ExpectTalkAsync(second, duel, talk => talk.Said == Option.Some(SecondsLine) && !talk.Heard.HasValue && talk.IsBlocked, "its own line, that it has blocked the first player, and nothing heard");
            await ExpectUnsaidAsync(second, duel, DuelAnswerJson.NameOf(SecondsLine), "a line to the player it has blocked");
            await ExpectSaidAsync(first, duel, DuelLine.AgainSoon, FirstsLine, "one more line, as before the block");
        }

        /// <summary>One player of a friend duel says its line, which the other then hears.</summary>
        public async Task OneIsHeardAsync(TestPlayer player, TestPlayer other, DuelId duel)
        {
            await ExpectSaidAsync(player, duel, FirstsLine, FirstsLine, "its line after a friend duel");
            await ExpectTalkAsync(other, duel, talk => talk.Heard == Option.Some(FirstsLine), "its opponent's line");
        }

        /// <summary>What is left of the lines for a player whose opponent has deleted its online data: nothing, and nobody to say one to.</summary>
        public async Task AfterTheDeletionAsync(TestPlayer player, DuelId duel)
        {
            await ExpectTalkAsync(player, duel, talk => !talk.Said.HasValue && !talk.Heard.HasValue && !talk.IsBlocked, "no line any more");
            await ExpectUnsaidAsync(player, duel, DuelAnswerJson.NameOf(SecondsLine), "a line to an opponent who deleted its data");
        }

        /// <summary>SayLine answers the player with the line that stands.</summary>
        private async Task ExpectSaidAsync(TestPlayer player, DuelId duel, DuelLine line, DuelLine standing, string what)
        {
            Reply reply = await _calls.SayLineAsync(player, duel, DuelAnswerJson.NameOf(line));
            bool held = DuelCalls.SayIn(reply).TryGet(out DuelSayAnswer? answer) && answer is DuelSayAnswer.Said said && said.Line == standing;
            _report.Expect(held, "SayLine of " + player + " answers that " + DuelAnswerJson.NameOf(standing) + " stands, for " + what, reply);
        }

        /// <summary>SayLine answers the player that it has nobody to say this to.</summary>
        private async Task ExpectUnsaidAsync(TestPlayer player, DuelId duel, string line, string what)
        {
            Reply reply = await _calls.SayLineAsync(player, duel, line);
            bool held = DuelCalls.SayIn(reply).TryGet(out DuelSayAnswer? answer) && answer is DuelSayAnswer.Unknown;
            _report.Expect(held, "SayLine of " + player + " answers Unknown for " + what, reply);
        }

        /// <summary>GetDuels shows the player what has passed between the duel's two.</summary>
        private async Task ExpectTalkAsync(TestPlayer player, DuelId duel, Func<DuelTalk, bool> expected, string what)
        {
            Reply reply = await _calls.GetDuelsAsync(player);
            bool held = DuelCalls.DuelsIn(reply).TryGet(out DuelsAnswer? answer)
                && answer.Results.OfType<DuelResult.Played>().Any(result => result.Duel.Equals(duel) && expected(result.Talk));
            _report.Expect(held, "GetDuels shows " + player + " after the duel " + what, reply);
        }
    }
}
