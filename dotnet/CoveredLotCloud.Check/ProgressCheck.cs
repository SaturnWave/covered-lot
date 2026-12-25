using System;
using System.Net;
using System.Threading.Tasks;
using CoveredLot.Core.Online;
using CoveredLot.Core.Progress;
using Newtonsoft.Json.Linq;
using PuzzleCore;
using PuzzleCore.Json;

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
        /// <summary>Of a phone at Level 4, with a win it needed no help for in each level before.</summary>
        private const string OnePhone =
            "{\"firstGameOver\":true,\"format\":\"covered-lot-progress\",\"formatVersion\":1,\"freeSpares\":1,\"next\":3,\"pack\":\"campaign-jam\","
            + "\"phones\":[{\"gold\":0,\"id\":\"11111111111111111111111111111111\",\"turn\":1}],\"skins\":[],\"stars\":\"331\",\"tags\":[\"not\"],"
            + "\"unaided\":\"111\"}";

        /// <summary>Of another, which is less far, but has solved two days of the Daily Lot and bought gold and a skin.</summary>
        private const string AnotherPhone =
            "{\"days\":{\"first\":\"2026-12-17\",\"marks\":\"52\"},\"format\":\"covered-lot-progress\",\"formatVersion\":1,\"freeSpares\":0,"
            + "\"insightTaught\":true,\"next\":2,\"pack\":\"campaign-jam\",\"phones\":[{\"gold\":-1500,\"id\":\"22222222222222222222222222222222\","
            + "\"spentCents\":199,\"turn\":4}],\"skins\":[\"brick\"],\"stars\":\"23\",\"tags\":[],\"unaided\":\"01\"}";

        private readonly UgsRest _ugs;
        private readonly CheckReport _report;

        public ProgressCheck(UgsRest ugs, CheckReport report)
        {
            _ugs = ugs;
            _report = report;
        }

        public async Task RunAsync(TestPlayer player)
        {
            Reply before = await _ugs.CallAsync(player, ModuleCall.GetProgressFunction, new JObject());
            _report.Expect(AnswerIn(before).TryGet(out ProgressAnswer? named) && named.Badge.HasValue && !named.Copy.HasValue,
                "GetProgress answers " + player + " its name, and no copy of its progress yet", before);

            ProgressCopy one = CopyOf(OnePhone);
            ProgressCopy other = CopyOf(AnotherPhone);
            ProgressCopy both = one.JoinedWith(other);
            await ExpectAnsweredAsync(player, one, one, "the first copy sent is kept as it is");
            await ExpectAnsweredAsync(player, other, both, "another phone's copy is joined with it as the game joins them");
            await ExpectAnsweredAsync(player, one, both, "the first copy sent once more takes nothing away");

            Reply refused = await KeepAsync(player, "{}");
            _report.Expect(refused.Status != HttpStatusCode.OK, "a text that is no copy is refused (" + refused.StatusAndCode() + ")", refused);

            Reply after = await _ugs.CallAsync(player, ModuleCall.GetProgressFunction, new JObject());
            _report.Expect(Holds(after, both), "GetProgress then answers what both phones came to", after);
        }

        private async Task ExpectAnsweredAsync(TestPlayer player, ProgressCopy sent, ProgressCopy expected, string expectation)
        {
            Reply answer = await KeepAsync(player, ProgressCopyJson.Write(sent));
            _report.Expect(Holds(answer, expected), expectation, answer);
        }

        private Task<Reply> KeepAsync(TestPlayer player, string copy) =>
            _ugs.CallAsync(player, ModuleCall.KeepProgressFunction, new JObject { [ModuleCall.CopyParameter] = copy });

        private static bool Holds(Reply reply, ProgressCopy expected) =>
            AnswerIn(reply).TryGet(out ProgressAnswer? answer) && answer.Copy.TryGet(out ProgressCopy? copy) && copy.SaysTheSameAs(expected);

        /// <summary>The answer of 200 as the phone reads it; None for any other.</summary>
        private static Option<ProgressAnswer> AnswerIn(Reply reply) =>
            reply.Status == HttpStatusCode.OK && ProgressAnswerJson.Read(reply.Text) is FileLoadResult<ProgressAnswer>.Loaded loaded
                ? Option.Some(loaded.Value)
                : Option.None<ProgressAnswer>();

        private static ProgressCopy CopyOf(string text) => ProgressCopyJson.Read(text) is FileLoadResult<ProgressCopy>.Loaded loaded
            ? loaded.Value
            : throw new InvalidOperationException("The check's own copy of a player's progress does not read.");
    }
}
