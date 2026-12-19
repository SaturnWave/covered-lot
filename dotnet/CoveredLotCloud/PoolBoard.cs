using System;
using CoveredLot.Core;
using CoveredLot.Core.Catalogue;
using Newtonsoft.Json.Linq;
using PuzzleCore;
using PuzzleCore.Jam;
using PuzzleCore.Records;

namespace CoveredLotCloud
{
    /// <summary>
    /// A board of a hidden pool (Q99, Q182): a level the engine generated offline under a pack id kept secret, with its
    /// par, <c>{"v":1,"text":"…","fingerprint":"…","par":4}</c>. The Daily Lot's pool holds one for each day
    /// (<see cref="DailyPoolItem"/>), which the module serves on that day alone; the duels' pool holds them in numbered
    /// slots (docs/duel-server.md), each served to one duel. The text is the level's canonical text, so its fingerprint
    /// is the one a record of the board names. Only a server writes a pool, so a stored value of another shape is a
    /// defect and does not read. Messages never quote a board's text: a board not yet served is a secret.
    /// </summary>
    public sealed class PoolBoard
    {
        private const int Version = 1;
        private const string VersionField = "v";
        private const string TextField = "text";
        private const string FingerprintField = "fingerprint";
        private const string ParField = "par";
        private const int FieldCount = 4;

        private PoolBoard(LotLevel level, string text, PeakPar par)
        {
            Level = level;
            Text = text;
            Fingerprint = LevelFingerprint.OfText(text);
            Par = par;
        }

        public LotLevel Level { get; }

        /// <summary>The level's canonical text.</summary>
        public string Text { get; }

        public LevelFingerprint Fingerprint { get; }

        public PeakPar Par { get; }

        /// <summary>
        /// The board of a level's canonical text and its par. Throws <see cref="FormatException"/> when the text is not a
        /// level's canonical text, or the par is more bays than the level has.
        /// </summary>
        public static PoolBoard Of(string text, PeakPar par)
        {
            ArgumentNullException.ThrowIfNull(text);
            LotLevel level = LotText.Read(text) switch
            {
                LotTextResult.Read read => Load(read.Definition),
                LotTextResult.Malformed => throw new FormatException("The board's text is not a level's text."),
                var other => throw new UnknownEngineCaseException(other),
            };
            if (LotText.Write(level) != text)
            {
                throw new FormatException("The board's text is not its level's canonical text.");
            }

            if (par.Bays.Value > level.Bays.Value)
            {
                throw new FormatException("The board's par is more bays than its level has.");
            }

            return new PoolBoard(level, text, par);
        }

        public JObject ToJson() => new()
        {
            [VersionField] = Version,
            [TextField] = Text,
            [FingerprintField] = Fingerprint.Hex,
            [ParField] = Par.Bays.Value,
        };

        /// <summary>
        /// Reads a stored value. Throws <see cref="FormatException"/> when it is not the entry's shape, its text is not a
        /// level's canonical text, or its fingerprint or par does not fit the level.
        /// </summary>
        public static PoolBoard FromJson(JToken value)
        {
            if (!(value is JObject entry) || entry.Count != FieldCount
                || !(entry[VersionField] is JValue { Type: JTokenType.Integer, Value: long version }) || version != Version
                || !(entry[TextField] is JValue { Type: JTokenType.String, Value: string text })
                || !(entry[FingerprintField] is JValue { Type: JTokenType.String, Value: string fingerprint })
                || !(entry[ParField] is JValue { Type: JTokenType.Integer, Value: long bays }) || bays < 0 || bays > int.MaxValue)
            {
                throw new FormatException("The pool entry is not an object of v 1, a text, a fingerprint and a par.");
            }

            PoolBoard board = Of(text, new PeakPar(new CapacityCount((int)bays)));
            if (board.Fingerprint.Hex != fingerprint)
            {
                throw new FormatException("The pool entry's fingerprint is not its text's.");
            }

            return board;
        }

        private static LotLevel Load(LotDefinition definition) => LotLoader.Load(definition) switch
        {
            LoadResult.Loaded loaded => loaded.Level,
            LoadResult.Rejected => throw new FormatException("The board's text is not a level the engine loads."),
            var other => throw new UnknownEngineCaseException(other),
        };
    }
}
