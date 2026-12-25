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
    /// A module's functions for the copy of a player's progress as the checks call them (docs/play-games.md), their answers as
    /// the phone reads them, and two phones' copies to send.
    /// </summary>
    public sealed class ProgressCalls
    {
        private readonly UgsRest _ugs;
        private readonly GameModule _module;

        public ProgressCalls(UgsRest ugs, GameModule module)
        {
            _ugs = ugs;
            _module = module;
        }

        /// <summary>The copy of a phone at Level 4, with a win it needed no help for in each level before.</summary>
        public static ProgressCopy OnePhone { get; } = CopyOf(
            "{\"firstGameOver\":true,\"format\":\"covered-lot-progress\",\"formatVersion\":1,\"freeSpares\":1,\"next\":3,\"pack\":\"campaign-jam\","
            + "\"phones\":[{\"gold\":0,\"id\":\"11111111111111111111111111111111\",\"turn\":1}],\"skins\":[],\"stars\":\"331\",\"tags\":[\"not\"],"
            + "\"unaided\":\"111\"}");

        /// <summary>That of another, which is less far, but has solved two days of the Daily Lot and bought gold and a skin.</summary>
        public static ProgressCopy AnotherPhone { get; } = CopyOf(
            "{\"days\":{\"first\":\"2026-12-17\",\"marks\":\"52\"},\"format\":\"covered-lot-progress\",\"formatVersion\":1,\"freeSpares\":0,"
            + "\"insightTaught\":true,\"next\":2,\"pack\":\"campaign-jam\",\"phones\":[{\"gold\":-1500,\"id\":\"22222222222222222222222222222222\","
            + "\"spentCents\":199,\"turn\":4}],\"skins\":[\"brick\"],\"stars\":\"23\",\"tags\":[],\"unaided\":\"01\"}");

        /// <summary>The answer of 200 as the phone reads it; None for any other.</summary>
        public static Option<ProgressAnswer> AnswerIn(Reply reply) =>
            reply.Status == HttpStatusCode.OK && ProgressAnswerJson.Read(reply.Text) is FileLoadResult<ProgressAnswer>.Loaded loaded
                ? Option.Some(loaded.Value)
                : Option.None<ProgressAnswer>();

        /// <summary>Whether the answer holds a copy that says the same.</summary>
        public static bool Holds(Reply reply, ProgressCopy expected) =>
            AnswerIn(reply).TryGet(out ProgressAnswer? answer) && answer.Copy.TryGet(out ProgressCopy? copy) && copy.SaysTheSameAs(expected);

        public Task<Reply> GetAsync(TestPlayer player) => _ugs.CallAsync(player, _module, ModuleCall.GetProgressFunction, new JObject());

        public Task<Reply> KeepAsync(TestPlayer player, ProgressCopy copy) => KeepAsync(player, ProgressCopyJson.Write(copy));

        /// <summary>KeepProgress with this text, which need not be a copy's.</summary>
        public Task<Reply> KeepAsync(TestPlayer player, string copy) =>
            _ugs.CallAsync(player, _module, ModuleCall.KeepProgressFunction, new JObject { [ModuleCall.CopyParameter] = copy });

        private static ProgressCopy CopyOf(string text) => ProgressCopyJson.Read(text) is FileLoadResult<ProgressCopy>.Loaded loaded
            ? loaded.Value
            : throw new InvalidOperationException("The check's own copy of a player's progress does not read.");
    }
}
