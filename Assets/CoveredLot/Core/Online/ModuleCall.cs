using PuzzleCore.Jam;
using PuzzleCore.Json;
using PuzzleCore.Records;

namespace CoveredLot.Core.Online
{
    /// <summary>
    /// A call to the game's Cloud Code module (Q171, the Daily Lot's two, Q182, and the league's two, docs/league-server.md)
    /// as Cloud Code's public client API takes one: a POST to the function's address in the game's Unity Cloud project,
    /// made with the signed-in player's token, whose body holds the function's parameters as <c>{"params":{…}}</c>. The
    /// module's functions take these names and these parameters; the .NET tests hold the module to them.
    /// </summary>
    public sealed class ModuleCall
    {
        /// <summary>The module's name. Cloud Code names a module after its archive, CoveredLotCloud.ccm.</summary>
        public const string ModuleName = "CoveredLotCloud";

        /// <summary>The function that judges a won level's record and keeps what the win earned.</summary>
        public const string SubmitWinFunction = "SubmitWin";

        /// <summary>SubmitWin's and SubmitDaily's parameter: the record, as the text RecordJson writes.</summary>
        public const string RecordParameter = "record";

        /// <summary>The function that deletes the caller's Cloud Save data.</summary>
        public const string DeleteMyDataFunction = "DeleteMyData";

        /// <summary>The function that serves today's Daily Lot board and opens the caller's counted attempt of the day (Q182).</summary>
        public const string GetDailyFunction = "GetDaily";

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

        /// <summary>GetDaily, which takes no parameter: the day is the server's.</summary>
        public static ModuleCall GetDaily() => new(GetDailyFunction, BodyOf());

        /// <summary>SubmitDaily with the record of a Daily Lot counted attempt, in DailyProof mode.</summary>
        public static ModuleCall SubmitDaily(ActionRecord<Exit> record) => new(SubmitDailyFunction, BodyOf(RecordMember(record)));

        /// <summary>GetLeague, with this month's table or without it.</summary>
        public static ModuleCall GetLeague(bool withMonth) =>
            new(GetLeagueFunction, BodyOf(new JsonMember(MonthParameter, withMonth ? JsonBoolean.True : JsonBoolean.False)));

        /// <summary>LeaveLeague, which takes no parameter.</summary>
        public static ModuleCall LeaveLeague() => new(LeaveLeagueFunction, BodyOf());

        /// <summary>The function's address in the Unity Cloud project of the id: the game's own, Application.cloudProjectId.</summary>
        public string AddressIn(string cloudProjectId) =>
            "https://cloud-code.services.api.unity.com/v1/projects/" + cloudProjectId + "/modules/" + ModuleName + "/" + Function;

        private static JsonMember RecordMember(ActionRecord<Exit> record) =>
            new(RecordParameter, new JsonString(RecordJson.Write(record, ExitJson.Instance)));

        private static string BodyOf(params JsonMember[] parameters) =>
            JsonWriter.Canonical(new JsonObject(new[] { new JsonMember(ParametersMember, new JsonObject(parameters)) }));
    }
}
