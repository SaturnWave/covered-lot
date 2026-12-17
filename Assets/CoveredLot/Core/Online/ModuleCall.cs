using PuzzleCore.Jam;
using PuzzleCore.Json;
using PuzzleCore.Records;

namespace CoveredLot.Core.Online
{
    /// <summary>
    /// A call to the game's Cloud Code module (Q171) as Cloud Code's public client API takes one: a POST to the function's
    /// address in the game's Unity Cloud project, made with the signed-in player's token, whose body holds the function's
    /// parameters as <c>{"params":{…}}</c>. The module's functions take these names and this parameter; the .NET tests
    /// hold the module to them.
    /// </summary>
    public sealed class ModuleCall
    {
        /// <summary>The module's name. Cloud Code names a module after its archive, CoveredLotCloud.ccm.</summary>
        public const string ModuleName = "CoveredLotCloud";

        /// <summary>The function that judges a won level's record and keeps what the win earned.</summary>
        public const string SubmitWinFunction = "SubmitWin";

        /// <summary>SubmitWin's parameter: the record, as the text RecordJson writes.</summary>
        public const string RecordParameter = "record";

        /// <summary>The function that deletes the caller's Cloud Save data.</summary>
        public const string DeleteMyDataFunction = "DeleteMyData";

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
        public static ModuleCall SubmitWin(ActionRecord<Exit> record) =>
            new(SubmitWinFunction, BodyOf(new JsonMember(RecordParameter, new JsonString(RecordJson.Write(record, ExitJson.Instance)))));

        public static ModuleCall DeleteMyData() => new(DeleteMyDataFunction, BodyOf());

        /// <summary>The function's address in the Unity Cloud project of the id: the game's own, Application.cloudProjectId.</summary>
        public string AddressIn(string cloudProjectId) =>
            "https://cloud-code.services.api.unity.com/v1/projects/" + cloudProjectId + "/modules/" + ModuleName + "/" + Function;

        private static string BodyOf(params JsonMember[] parameters) =>
            JsonWriter.Canonical(new JsonObject(new[] { new JsonMember(ParametersMember, new JsonObject(parameters)) }));
    }
}
