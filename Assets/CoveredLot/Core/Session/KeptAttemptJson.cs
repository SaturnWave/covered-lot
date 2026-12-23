using System.Collections.Generic;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Online;
using PuzzleCore;
using PuzzleCore.Jam;
using PuzzleCore.Json;
using PuzzleCore.Records;

namespace CoveredLot.Core.Session
{
    /// <summary>
    /// How the phone's books spell an attempt: its record, as the text RecordJson writes, the pencil marks of each vehicle as
    /// bits, and its result as the server's answers write one. The Daily Lot's book and the duels' both keep an open try and an
    /// ended one with it.
    /// </summary>
    internal static class KeptAttemptJson
    {
        private const string RecordMember = "record";
        private const string PencilMember = "pencil";

        internal static JsonMember RecordOf(ActionRecord<Exit> record) =>
            new(RecordMember, new JsonString(RecordJson.Write(record, ExitJson.Instance)));

        internal static JsonMember PencilOf(ReadOnlyArray<MarkedColours> marks)
        {
            var bits = new List<JsonValue>(marks.Count);
            foreach (MarkedColours covers in marks)
            {
                bits.Add(new JsonInteger(covers.Bits));
            }

            return new JsonMember(PencilMember, new JsonArray(bits));
        }

        /// <summary>Adds how the attempt ended and its peak; its par stands with its board.</summary>
        internal static void AddResult(List<JsonMember> members, DailyResult result)
        {
            members.Add(new JsonMember(DailyAnswerJson.EndMember, new JsonString(DailyAnswerJson.NameOf(result.End))));
            members.Add(new JsonMember(DailyAnswerJson.PeakMember, new JsonInteger(result.Peak.Bays.Value)));
        }

        /// <summary>The record the object holds, of an attempt in the mode at the level; null after reporting why not.</summary>
        internal static ActionRecord<Exit>? RecordIn(JsonFields fields, PlayMode mode, LevelRef level)
        {
            string? text = fields.RequiredString(RecordMember);
            if (text == null)
            {
                return null;
            }

            if (RecordJson.Read(text, ExitJson.Instance) is RecordReadResult<Exit>.Read { Record: var record }
                && record.Mode == mode && record.RulesVersion == LotText.RulesVersion && record.Level == level)
            {
                return record;
            }

            fields.Report(RecordMember, "is not a record of a try at the lot");
            return null;
        }

        /// <summary>The attempt so far that the object holds: its record, and one set of pencil marks for each vehicle; null after reporting why not.</summary>
        internal static KeptAttempt? SoFarIn(JsonFields fields, PlayMode mode, LevelRef level, LotLevel lot)
        {
            ActionRecord<Exit>? soFar = RecordIn(fields, mode, level);
            ReadOnlyArray<MarkedColours>? marks = PencilIn(fields, lot);
            return soFar == null || marks == null ? null : new KeptAttempt(soFar.Actions, marks.Value);
        }

        private static ReadOnlyArray<MarkedColours>? PencilIn(JsonFields fields, LotLevel lot)
        {
            JsonArray? sets = fields.RequiredArray(PencilMember);
            if (sets == null)
            {
                return null;
            }

            var marks = new List<MarkedColours>(sets.Items.Count);
            foreach (JsonValue item in sets.Items)
            {
                if (item is JsonInteger bits && MarkedColours.OfBits(bits.Value).TryGet(out MarkedColours covers))
                {
                    marks.Add(covers);
                }
            }

            if (marks.Count == sets.Items.Count && marks.Count == lot.VehicleCount)
            {
                return ReadOnlyArray.CopyOf(marks);
            }

            fields.Report(PencilMember, "are not the pencil marks of each vehicle of the lot");
            return null;
        }
    }
}
