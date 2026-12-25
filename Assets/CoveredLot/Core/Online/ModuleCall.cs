using CoveredLot.Core.Progress;
using PuzzleCore;
using PuzzleCore.Jam;
using PuzzleCore.Json;
using PuzzleCore.Records;

namespace CoveredLot.Core.Online
{
    /// <summary>
    /// A call to the game's Cloud Code module (Q171, the Daily Lot's two, Q182, the league's three, docs/league-server.md, the
    /// duels', docs/duel-server.md, and the two of a player's linked phones, docs/play-games.md) as Cloud Code's public client
    /// API takes one: a POST to the function's address in the game's Unity Cloud project, made with the signed-in player's
    /// token, whose body holds the function's parameters as <c>{"params":{…}}</c>. The module's functions take these names and
    /// these parameters; the .NET tests hold the module to them.
    /// </summary>
    public sealed class ModuleCall
    {
        /// <summary>The module's name. Cloud Code names a module after its archive, CoveredLotCloud.ccm.</summary>
        public const string ModuleName = "CoveredLotCloud";

        /// <summary>The function that judges a won level's record and keeps what the win earned.</summary>
        public const string SubmitWinFunction = "SubmitWin";

        /// <summary>SubmitWin's, SubmitDaily's and SubmitDuel's parameter: the record, as the text RecordJson writes.</summary>
        public const string RecordParameter = "record";

        /// <summary>The function that deletes the caller's Cloud Save data.</summary>
        public const string DeleteMyDataFunction = "DeleteMyData";

        /// <summary>The function that serves today's Daily Lot board and opens the caller's counted attempt of the day (Q182).</summary>
        public const string GetDailyFunction = "GetDaily";

        /// <summary>
        /// GetDaily's parameter: whether the call only looks at a day whose attempt has been counted, and so opens none. A game
        /// from before it was there does not send it.
        /// </summary>
        public const string LookParameter = "look";

        /// <summary>The function that judges the record of a Daily Lot counted attempt and counts it.</summary>
        public const string SubmitDailyFunction = "SubmitDaily";

        /// <summary>
        /// The function that answers the caller's league: this week's table, this month's when asked, and the results of
        /// closed periods not shown before. A call after the caller's first counted daily of a period joins them to it.
        /// </summary>
        public const string GetLeagueFunction = "GetLeague";

        /// <summary>GetLeague's parameter: whether the answer holds this month's table too (Q189).</summary>
        public const string MonthParameter = "month";

        /// <summary>The function that takes the caller out of the groups of this week and this month (Q190).</summary>
        public const string LeaveLeagueFunction = "LeaveLeague";

        /// <summary>The function that stands a sign beside the caller's name, or takes theirs away (Q199).</summary>
        public const string ChooseSignFunction = "ChooseSign";

        /// <summary>ChooseSign's parameter: the sign's name, or <see cref="LeagueAnswerJson.NoSign"/>.</summary>
        public const string SignParameter = LeagueAnswerJson.SignMember;

        /// <summary>
        /// The function that gives the caller a duel to play (Q191): the attempt they have open, or else the oldest waiting
        /// result that fits them, or else a new duel with a fresh board, which they play first.
        /// </summary>
        public const string StartDuelFunction = "StartDuel";

        /// <summary>
        /// The function that gives the caller a friend duel to play first, on a fresh board (Q196), or the attempt they have
        /// open. Its code comes with the result they send, which then waits for the friend.
        /// </summary>
        public const string CreateFriendDuelFunction = "CreateFriendDuel";

        /// <summary>The function that gives the caller the friend duel of the code, to play second (Q196).</summary>
        public const string JoinFriendDuelFunction = "JoinFriendDuel";

        /// <summary>JoinFriendDuel's parameter: the friend's code, its eight characters (<see cref="FriendCode"/>).</summary>
        public const string CodeParameter = "code";

        /// <summary>The function that judges the record of the caller's attempt in a duel, which the record's level names, and counts it.</summary>
        public const string SubmitDuelFunction = "SubmitDuel";

        /// <summary>The function that answers the caller's duels: their rating, open attempt, waiting results and last results.</summary>
        public const string GetDuelsFunction = "GetDuels";

        /// <summary>The function that answers both replays of a duel of the caller's that is over.</summary>
        public const string GetDuelFunction = "GetDuel";

        /// <summary>The function that blocks the opponent of a duel of the caller's, so that the two are never paired again.</summary>
        public const string BlockOpponentFunction = "BlockOpponent";

        /// <summary>The function that says the caller's one ready-made line to the opponent of a duel that both have played (Q232).</summary>
        public const string SayLineFunction = "SayLine";

        /// <summary>SayLine's parameter beside the duel's: the line's name (<see cref="DuelAnswerJson.NameOf(DuelLine)"/>).</summary>
        public const string LineParameter = DuelAnswerJson.LineMember;

        /// <summary>
        /// The function that answers the rating board (Q194): its top, and the players just above and below the caller when they
        /// stand below it.
        /// </summary>
        public const string GetRatingBoardFunction = "GetRatingBoard";

        /// <summary>GetDuel's, BlockOpponent's and SayLine's parameter: the duel's id, its 32 digits (<see cref="DuelId"/>).</summary>
        public const string DuelParameter = "duel";

        /// <summary>The function that answers the copy of the caller's progress that their linked phones share, and their name (Q114).</summary>
        public const string GetProgressFunction = "GetProgress";

        /// <summary>The function that joins a phone's copy of the caller's progress with the one kept, and answers what they come to.</summary>
        public const string KeepProgressFunction = "KeepProgress";

        /// <summary>KeepProgress's parameter: the copy, as the text ProgressCopyJson writes.</summary>
        public const string CopyParameter = ProgressAnswerJson.CopyMember;

        private const string ParametersMember = "params";

        private ModuleCall(string function, string body)
        {
            Function = function;
            Body = body;
        }

        public string Function { get; }

        /// <summary>The request's body, in canonical JSON.</summary>
        public string Body { get; }

        /// <summary>SubmitWin with a record as the game's session makes it.</summary>
        public static ModuleCall SubmitWin(ActionRecord<Exit> record) => new(SubmitWinFunction, BodyOf(RecordMember(record)));

        public static ModuleCall DeleteMyData() => new(DeleteMyDataFunction, BodyOf());

        /// <summary>GetDaily to play the day's lot, with no parameter: the day is the server's.</summary>
        public static ModuleCall GetDaily() => new(GetDailyFunction, BodyOf());

        /// <summary>GetDaily to look at a day whose attempt has been counted: its result and everyone's figures as they are now.</summary>
        public static ModuleCall LookAtDaily() => new(GetDailyFunction, BodyOf(new JsonMember(LookParameter, JsonBoolean.True)));

        /// <summary>SubmitDaily with the record of a Daily Lot counted attempt, in DailyProof mode.</summary>
        public static ModuleCall SubmitDaily(ActionRecord<Exit> record) => new(SubmitDailyFunction, BodyOf(RecordMember(record)));

        /// <summary>GetLeague, with this month's table or without it.</summary>
        public static ModuleCall GetLeague(bool withMonth) =>
            new(GetLeagueFunction, BodyOf(new JsonMember(MonthParameter, withMonth ? JsonBoolean.True : JsonBoolean.False)));

        /// <summary>LeaveLeague, which takes no parameter.</summary>
        public static ModuleCall LeaveLeague() => new(LeaveLeagueFunction, BodyOf());

        /// <summary>ChooseSign with the sign to stand beside the caller's name; None takes theirs away.</summary>
        public static ModuleCall ChooseSign(Option<PlayerSign> sign) =>
            new(ChooseSignFunction, BodyOf(new JsonMember(SignParameter, new JsonString(LeagueAnswerJson.ChoiceOf(sign)))));

        /// <summary>StartDuel, which takes no parameter: the module chooses the duel.</summary>
        public static ModuleCall StartDuel() => new(StartDuelFunction, BodyOf());

        /// <summary>CreateFriendDuel, which takes no parameter.</summary>
        public static ModuleCall CreateFriendDuel() => new(CreateFriendDuelFunction, BodyOf());

        /// <summary>JoinFriendDuel with the friend's code.</summary>
        public static ModuleCall JoinFriendDuel(FriendCode code) =>
            new(JoinFriendDuelFunction, BodyOf(new JsonMember(CodeParameter, new JsonString(code.Text))));

        /// <summary>SubmitDuel with the record of the caller's attempt in a duel, in Competitive mode, whose level names the duel.</summary>
        public static ModuleCall SubmitDuel(ActionRecord<Exit> record) => new(SubmitDuelFunction, BodyOf(RecordMember(record)));

        /// <summary>GetDuels, which takes no parameter.</summary>
        public static ModuleCall GetDuels() => new(GetDuelsFunction, BodyOf());

        /// <summary>GetDuel with the duel's id.</summary>
        public static ModuleCall GetDuel(DuelId duel) => new(GetDuelFunction, BodyOf(DuelMember(duel)));

        /// <summary>BlockOpponent with the duel's id.</summary>
        public static ModuleCall BlockOpponent(DuelId duel) => new(BlockOpponentFunction, BodyOf(DuelMember(duel)));

        /// <summary>SayLine with the duel's id and the line's name.</summary>
        public static ModuleCall SayLine(DuelId duel, DuelLine line) =>
            new(SayLineFunction, BodyOf(DuelMember(duel), new JsonMember(LineParameter, new JsonString(DuelAnswerJson.NameOf(line)))));

        /// <summary>GetRatingBoard, which takes no parameter.</summary>
        public static ModuleCall GetRatingBoard() => new(GetRatingBoardFunction, BodyOf());

        /// <summary>GetProgress, which takes no parameter.</summary>
        public static ModuleCall GetProgress() => new(GetProgressFunction, BodyOf());

        /// <summary>KeepProgress with the phone's copy.</summary>
        public static ModuleCall KeepProgress(ProgressCopy copy) =>
            new(KeepProgressFunction, BodyOf(new JsonMember(CopyParameter, new JsonString(ProgressCopyJson.Write(copy)))));

        /// <summary>The function's address in the Unity Cloud project of the id: the game's own, Application.cloudProjectId.</summary>
        public string AddressIn(string cloudProjectId) =>
            "https://cloud-code.services.api.unity.com/v1/projects/" + cloudProjectId + "/modules/" + ModuleName + "/" + Function;

        private static JsonMember RecordMember(ActionRecord<Exit> record) =>
            new(RecordParameter, new JsonString(RecordJson.Write(record, ExitJson.Instance)));

        private static JsonMember DuelMember(DuelId duel) => new(DuelParameter, new JsonString(duel.Hex));

        private static string BodyOf(params JsonMember[] parameters) =>
            JsonWriter.Canonical(new JsonObject(new[] { new JsonMember(ParametersMember, new JsonObject(parameters)) }));
    }
}
