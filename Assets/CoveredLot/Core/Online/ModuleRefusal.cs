using System.Collections.Generic;
using PuzzleCore.Json;

namespace CoveredLot.Core.Online
{
    /// <summary>
    /// Reads from what Cloud Code answers in place of a function's answer whether the game is too old for its server
    /// (docs/server-versions.md). A change that this version could not read goes out as a new module; once the old one is taken
    /// away, every call to it is answered with 404 and one of two codes, which the live check asks for. Any other refusal, a 404
    /// without one of them too, says nothing of the game's age.
    /// </summary>
    public static class ModuleRefusal
    {
        private const long NotFound = 404;

        /// <summary>Cloud Code's code for a module that is not there.</summary>
        private const long NoSuchModule = 9020;

        /// <summary>Cloud Code's code for a function that the module does not have.</summary>
        private const long NoSuchFunction = 9029;

        /// <summary>Whether the answer says that the server no longer has what the game asked for.</summary>
        /// <param name="status">The answer's HTTP status.</param>
        /// <param name="body">The answer's body as sent.</param>
        public static bool SaysTooOld(long status, string body)
        {
            if (status != NotFound || !(JsonReader.Parse(body) is JsonParseResult.Parsed parsed))
            {
                return false;
            }

            long? code = JsonFields.Of(parsed.Value, "$", new List<FileProblem>())?.RequiredInteger("code", 0, long.MaxValue);
            return code == NoSuchModule || code == NoSuchFunction;
        }
    }
}
