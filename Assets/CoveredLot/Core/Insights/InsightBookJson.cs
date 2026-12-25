using System.Collections.Generic;
using CoveredLot.Core.Online;
using CoveredLot.Core.Progress;
using PuzzleCore;
using PuzzleCore.Json;
using PuzzleCore.Records;

namespace CoveredLot.Core.Insights
{
    /// <summary>
    /// What the phone keeps of the player's Insight (<see cref="InsightBook"/>), in canonical JSON:
    /// <code>
    /// {
    ///   "format": "covered-lot-insight", "formatVersion": 1,
    ///   "stock": { "charges": 2, "winsTowardNext": 1 },
    ///   "covers": [{ "level": "campaign-jam-0011", "board": "&lt;64 hex&gt;", "vehicle": 3, "afterAWin": true }],
    ///   "told": "0021"
    /// }
    /// </code>
    /// "stock" is there once the player has been taught Insight, and no cover is before that; "teachingDue" is there, as true,
    /// from a fail on a covered level until then. The covers are in the ordinal
    /// order of their levels' ids, each with the fingerprint of the board it was lifted on; "afterAWin" is there, as true,
    /// where the player had won the level before. "told" is there once the player's phones have told each other of their wins, a
    /// digit for each of the campaign's slots: 1 for a level won with Insight's help, 2 for one won without, and 0 for the
    /// others. Reading is strict: a text that holds anything else is no book.
    /// </summary>
    public static class InsightBookJson
    {
        public const string Format = "covered-lot-insight";
        public const int FormatVersion = 1;

        private const string TeachingDueMember = "teachingDue";
        private const string StockMember = "stock";
        private const string ChargesMember = "charges";
        private const string WinsTowardNextMember = "winsTowardNext";
        private const string CoversMember = "covers";
        private const string LevelMember = "level";
        private const string BoardMember = "board";
        private const string VehicleMember = "vehicle";
        private const string AfterAWinMember = "afterAWin";
        private const string ToldMember = "told";

        public static string Write(InsightBook book)
        {
            List<JsonMember> members = BookJson.Begin(Format, FormatVersion);
            BookJson.AddMark(members, TeachingDueMember, book.IsTeachingDue);
            if (book.Stock.TryGet(out InsightStock? stock))
            {
                members.Add(new JsonMember(StockMember, new JsonObject(new[]
                {
                    new JsonMember(ChargesMember, new JsonInteger(stock.Charges)),
                    new JsonMember(WinsTowardNextMember, new JsonInteger(stock.WinsTowardNext)),
                })));
            }

            members.Add(new JsonMember(CoversMember, BookJson.ArrayOf(book.Covers, JsonOf)));
            if (book.Told.Count > 0)
            {
                members.Add(new JsonMember(ToldMember, new JsonString(book.Told.Text)));
            }

            return JsonWriter.Canonical(new JsonObject(members));
        }

        /// <summary>The book the text holds, or every problem found, each with its path.</summary>
        public static FileLoadResult<InsightBook> Read(string text) => BookJson.Read<InsightBook>(text, Format, FormatVersion, BookOf);

        private static JsonObject JsonOf(LiftedCover cover)
        {
            var members = new List<JsonMember>
            {
                new(LevelMember, new JsonString(cover.Level.Value)),
                new(BoardMember, new JsonString(cover.Board.Hex)),
                new(VehicleMember, new JsonInteger(cover.Vehicle.Value)),
            };
            BookJson.AddMark(members, AfterAWinMember, cover.AfterAWin);
            return new JsonObject(members);
        }

        private static InsightBook? BookOf(JsonFields root, List<FileProblem> problems)
        {
            bool? isTeachingDue = AnswerFields.MarkIn(root, TeachingDueMember, "is there without being true");
            bool stockReads = StockIn(root, problems, out Option<InsightStock> stock);
            List<LiftedCover>? covers = AnswerFields.ObjectsOf(root, CoversMember, problems, CoverIn);
            Option<SlotDigits> told = ToldIn(root);
            if (isTeachingDue == null || !stockReads || covers == null || !told.TryGet(out SlotDigits? wins))
            {
                return null;
            }

            if (isTeachingDue.Value && stock.HasValue)
            {
                root.Report(TeachingDueMember, "is due for a player who has been taught Insight");
                return null;
            }

            if (!AreInOrder(covers) || (covers.Count > 0 && !stock.HasValue))
            {
                root.Report(CoversMember, "are not one a level, in the order of the levels' ids, lifted by a player who has been taught Insight");
                return null;
            }

            return new InsightBook(isTeachingDue.Value, stock, ReadOnlyArray.CopyOf(covers), wins);
        }

        /// <summary>What the phones told of the wins, nothing where it is left out; None after reporting why it does not read.</summary>
        private static Option<SlotDigits> ToldIn(JsonFields root)
        {
            if (root.Optional(ToldMember) == null)
            {
                return Option.Some(SlotDigits.None);
            }

            string? text = root.RequiredString(ToldMember);
            if (text == null)
            {
                return Option.None<SlotDigits>();
            }

            Option<SlotDigits> digits = SlotDigits.Kept(text, InsightBook.WonUnaided);
            if (!digits.TryGet(out SlotDigits? told) || told.Count == 0)
            {
                root.Report(ToldMember, "is not a digit 0 to 2 for each slot, the last one a won level's");
                return Option.None<SlotDigits>();
            }

            return digits;
        }

        /// <summary>Whether the charges read: none before the teaching, or how many; false after reporting why not.</summary>
        private static bool StockIn(JsonFields root, List<FileProblem> problems, out Option<InsightStock> stock)
        {
            stock = Option.None<InsightStock>();
            if (!(root.Optional(StockMember) is JsonValue value))
            {
                return true;
            }

            if (!(JsonFields.Of(value, root.PathOf(StockMember), problems) is JsonFields fields))
            {
                return false;
            }

            long? charges = fields.RequiredInteger(ChargesMember, 0, InsightStock.Most);
            long? wins = fields.RequiredInteger(WinsTowardNextMember, 0, InsightStock.WinsPerCharge - 1);
            fields.RejectUnknownFields();
            if (charges == null || wins == null)
            {
                return false;
            }

            stock = Option.Some(new InsightStock((int)charges.Value, (int)wins.Value));
            return true;
        }

        /// <summary>One lifted cover; null after reporting why it does not read.</summary>
        private static LiftedCover? CoverIn(JsonFields fields)
        {
            string? id = fields.RequiredString(LevelMember);
            string? hex = fields.RequiredString(BoardMember);
            long? vehicle = fields.RequiredInteger(VehicleMember, 0, PieceId.MaxValue);
            bool? afterAWin = AnswerFields.MarkIn(fields, AfterAWinMember, "is there without being true");
            fields.RejectUnknownFields();
            if (id == null || hex == null || vehicle == null || afterAWin == null)
            {
                return null;
            }

            if (!LevelId.Parse(id).TryGet(out LevelId level))
            {
                fields.Report(LevelMember, "is no level's id");
                return null;
            }

            if (!LevelFingerprint.Parse(hex).TryGet(out LevelFingerprint board))
            {
                fields.Report(BoardMember, "is no board's fingerprint");
                return null;
            }

            return new LiftedCover(level, board, new PieceId((byte)vehicle.Value), afterAWin.Value);
        }

        private static bool AreInOrder(List<LiftedCover> covers)
        {
            for (int index = 1; index < covers.Count; index++)
            {
                if (string.CompareOrdinal(covers[index - 1].Level.Value, covers[index].Level.Value) >= 0)
                {
                    return false;
                }
            }

            return true;
        }
    }
}
