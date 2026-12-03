using System.Collections.Generic;
using System.Globalization;
using CoveredLot.Core.Catalogue;
using PuzzleCore;
using PuzzleCore.Jam;
using PuzzleCore.Json;
using PuzzleCore.Records;

namespace CoveredLot.Core.Development
{
    /// <summary>
    /// One fail position of P13's timing run (non-design item 15): its id ("greybox-jam-1-a-0000.planner3-092"), its level
    /// and the record whose moves lose it.
    /// </summary>
    public sealed class FailPosition
    {
        public FailPosition(string id, LotLevel level, ActionRecord<Exit> record)
        {
            Id = id;
            Level = level;
            Record = record;
        }

        public string Id { get; }

        public LotLevel Level { get; }

        public ActionRecord<Exit> Record { get; }
    }

    /// <summary>
    /// The timing run's positions file (Resources/FailTiming/fail-positions.json), which a one-off script staged from the
    /// P13 rehearsal's first fails on the greybox forms and P9's heaviest bench fails: an object with "format"
    /// ("covered-lot-fail-positions"), "formatVersion" (1) and "positions", each with an "id", the exact pc-record text
    /// ("record") and, for a level the game does not ship, the level's exact text ("levelText"); a shipped level's text
    /// comes from the host, by the record's pack and level id. Read is strict: an unknown member, a record or level that
    /// does not read, or a level text whose fingerprint is not the record's is a problem, each with its path.
    /// </summary>
    public static class FailPositions
    {
        public const string Format = "covered-lot-fail-positions";

        /// <summary>The positions the text holds, or every problem found in it.</summary>
        public static FileLoadResult<ReadOnlyArray<FailPosition>> Read(string text, ILevelTexts shipped)
        {
            var problems = new List<FileProblem>();
            var positions = new List<FailPosition>();
            if (!(JsonReader.Parse(text) is JsonParseResult.Parsed parsed))
            {
                problems.Add(new FileProblem("$", "the text is not JSON"));
                return new FileLoadResult<ReadOnlyArray<FailPosition>>.Invalid(problems);
            }

            JsonFields? root = JsonFields.Of(parsed.Value, "$", problems);
            if (root != null)
            {
                if (root.RequiredString("format") is string format && format != Format)
                {
                    root.Report("format", "is not " + Format);
                }

                _ = root.RequiredInteger("formatVersion", 1, 1);
                if (root.RequiredArray("positions") is JsonArray items)
                {
                    for (int index = 0; index < items.Items.Count; index++)
                    {
                        string path = root.PathOf("positions") + "[" + index.ToString(CultureInfo.InvariantCulture) + "]";
                        if (PositionOf(items.Items[index], path, shipped, problems) is FailPosition position)
                        {
                            positions.Add(position);
                        }
                    }
                }

                root.RejectUnknownFields();
            }

            return problems.Count == 0
                ? new FileLoadResult<ReadOnlyArray<FailPosition>>.Loaded(ReadOnlyArray.CopyOf(positions))
                : new FileLoadResult<ReadOnlyArray<FailPosition>>.Invalid(problems);
        }

        private static FailPosition? PositionOf(JsonValue value, string path, ILevelTexts shipped, List<FileProblem> problems)
        {
            JsonFields? fields = JsonFields.Of(value, path, problems);
            if (fields == null)
            {
                return null;
            }

            string? id = fields.RequiredString("id");
            string? recordText = fields.RequiredString("record");
            JsonValue? inlineLevel = fields.Optional("levelText");
            string? levelText = inlineLevel == null ? null : fields.AsString(inlineLevel, fields.PathOf("levelText"));
            fields.RejectUnknownFields();
            if (id == null || recordText == null || (inlineLevel != null && levelText == null))
            {
                return null;
            }

            if (!(RecordJson.Read(recordText, ExitJson.Instance) is RecordReadResult<Exit>.Read read))
            {
                fields.Report("record", "does not read as a pc-record");
                return null;
            }

            LevelRef reference = read.Record.Level;
            Option<string> text = levelText != null
                ? Option.Some(levelText)
                : shipped.Read(new LevelTextName.Level(reference.Pack, reference.Level));
            if (!text.TryGet(out string? level))
            {
                fields.Report("record", "names a level the game does not ship, and the position gives no levelText");
                return null;
            }

            if (!LevelFingerprint.OfText(level).Equals(reference.Fingerprint))
            {
                fields.Report("record", "names a level whose text has another fingerprint");
                return null;
            }

            if (!(LotText.Read(level) is LotTextResult.Read lot) || !(LotLoader.Load(lot.Definition) is LoadResult.Loaded loaded))
            {
                fields.Report("levelText", "does not load as a level");
                return null;
            }

            return new FailPosition(id, loaded.Level, read.Record);
        }
    }
}
