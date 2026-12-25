using System;
using System.Linq;
using CoveredLot.Core;
using CoveredLot.Core.Progress;
using Newtonsoft.Json.Linq;
using PuzzleCore.Json;

namespace CoveredLotCloud
{
    /// <summary>
    /// The copy of a player's progress as stored (docs/play-games.md): the Protected Cloud Save item <see cref="Key"/> beside
    /// their league record, which the player can read and only a server can write, <c>{"v":1,"copy":"…"}</c>, the copy in its own
    /// text (<see cref="ProgressCopyJson"/>).
    /// </summary>
    public static class StoredCopy
    {
        /// <summary>The Protected Cloud Save key. "test-" because only test players link a phone before the release (U30).</summary>
        public const string Key = "test-progress";

        private const string CopyField = "copy";
        private const int FieldCount = 2;
        private const string What = "The player's copy of their progress";

        public static JObject ToJson(ProgressCopy copy) => new()
        {
            [StoredJson.VersionField] = StoredJson.Version,
            [CopyField] = ProgressCopyJson.Write(copy),
        };

        /// <summary>
        /// Reads a stored copy. Throws <see cref="FormatException"/> for any other shape than <see cref="ToJson"/> writes, so that
        /// a copy this module can't read is never written over.
        /// </summary>
        public static ProgressCopy FromJson(JToken stored) =>
            Read(StoredJson.TextIn(StoredJson.ObjectOf(stored, FieldCount, What), CopyField, What), What);

        /// <summary>
        /// The copy that the text holds. Throws <see cref="FormatException"/> for a text that is none, naming what was read and
        /// the places of its faults, never what stands there: the module's log is no place for a player's data.
        /// </summary>
        internal static ProgressCopy Read(string text, string what) => ProgressCopyJson.Read(text) switch
        {
            FileLoadResult<ProgressCopy>.Loaded loaded => loaded.Value,
            FileLoadResult<ProgressCopy>.Invalid invalid =>
                throw new FormatException(what + " does not read at " + string.Join(", ", invalid.Problems.Select(problem => problem.Path)) + "."),
            var other => throw new UnknownEngineCaseException(other),
        };
    }
}
