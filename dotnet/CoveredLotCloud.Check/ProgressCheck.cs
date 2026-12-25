using System.Net;
using System.Threading.Tasks;
using CoveredLot.Core.Online;
using CoveredLot.Core.Progress;
using PuzzleCore;

namespace CoveredLotCloud.Check
{
    /// <summary>
    /// The live check's steps for the copy of a player's progress that their linked phones share (docs/play-games.md), after the
    /// league's, which gave the first test player a name. GetProgress answers that name, and no copy, as nothing was sent yet.
    /// What one phone sends is kept as it is; what another sends is joined with it, as the game's own code joins the two; and
    /// the first one, sent once more, takes nothing away. A text that is no copy is refused and changes nothing. The deletion
    /// at the end of the run, after which no item of the player's may be left, takes the copy along.
    /// </summary>
    public sealed class ProgressCheck
    {
        private readonly ProgressCalls _calls;
        private readonly CheckReport _report;

        public ProgressCheck(UgsRest ugs, CheckReport report)
        {
            _calls = new ProgressCalls(ugs, GameModule.Tests);
            _report = report;
        }

        public async Task RunAsync(TestPlayer player)
        {
            Reply before = await _calls.GetAsync(player);
            _report.Expect(ProgressCalls.AnswerIn(before).TryGet(out ProgressAnswer? named) && named.Badge.HasValue && !named.Copy.HasValue,
                "GetProgress answers " + player + " its name, and no copy of its progress yet", before);

            ProgressCopy both = ProgressCalls.OnePhone.JoinedWith(ProgressCalls.AnotherPhone);
            await ExpectAnsweredAsync(player, ProgressCalls.OnePhone, ProgressCalls.OnePhone, "the first copy sent is kept as it is");
            await ExpectAnsweredAsync(player, ProgressCalls.AnotherPhone, both, "another phone's copy is joined with it as the game joins them");
            await ExpectAnsweredAsync(player, ProgressCalls.OnePhone, both, "the first copy sent once more takes nothing away");

            Reply refused = await _calls.KeepAsync(player, "{}");
            _report.Expect(refused.Status != HttpStatusCode.OK, "a text that is no copy is refused (" + refused.StatusAndCode() + ")", refused);

            Reply after = await _calls.GetAsync(player);
            _report.Expect(ProgressCalls.Holds(after, both), "GetProgress then answers what both phones came to", after);
        }

        private async Task ExpectAnsweredAsync(TestPlayer player, ProgressCopy sent, ProgressCopy expected, string expectation)
        {
            Reply answer = await _calls.KeepAsync(player, sent);
            _report.Expect(ProgressCalls.Holds(answer, expected), expectation, answer);
        }
    }
}
