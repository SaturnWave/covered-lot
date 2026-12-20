using System.Collections.Generic;
using System.Globalization;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Online;
using CoveredLot.Core.Session;
using PuzzleCore;
using PuzzleCore.Jam;
using PuzzleCore.Json;
using PuzzleCore.Records;
using SharedClient;

namespace CoveredLot.Core.Daily
{
    /// <summary>
    /// The player's Daily Lot as the phone keeps it (<see cref="DailyBook"/>), in canonical JSON:
    /// <code>
    /// {
    ///   "format": "covered-lot-daily", "formatVersion": 1, "pageSeen": true,
    ///   "days": { "first": "2026-12-17", "marks": "5013" },
    ///   "newest": { "state": "open", "day": "2026-12-20", "text": "…", "par": 3, "record": "…", "pencil": [0, 6, 0] },
    ///   "unsent": { "state": "ended", "day": "2026-12-19", "text": "…", "par": 4, "record": "…", "end": "won", "peak": 4 }
    /// }
    /// </code>
    /// The days' marks are a digit for each day from the first (<see cref="DailyMark"/>). A try holds its board, and by its
    /// state: open, its record so far, as the text RecordJson writes, and the pencil marks of each vehicle as bits; ended,
    /// its record and its result; counted, its result and everyone's figures; refused, its result. The board, the result and
    /// the figures are spelt as the server's answers spell them (<see cref="DailyAnswerJson"/>). A player with no day yet has
    /// no "days", and one with no try no "newest". Reading is strict: a text that holds anything else is no book.
    /// </summary>
    public static class DailyBookJson
    {
        public const string Format = "covered-lot-daily";
        public const int FormatVersion = 1;

        private const string FormatMember = "format";
        private const string FormatVersionMember = "formatVersion";
        private const string PageSeenMember = "pageSeen";
        private const string DaysMember = "days";
        private const string FirstMember = "first";
        private const string MarksMember = "marks";
        private const string NewestMember = "newest";
        private const string UnsentMember = "unsent";
        private const string RecordMember = "record";
        private const string PencilMember = "pencil";

        private const string EndedState = "ended";
        private const string RefusedState = "refused";

        public static string Write(DailyBook book)
        {
            var members = new List<JsonMember>
            {
                new(FormatMember, new JsonString(Format)),
                new(FormatVersionMember, new JsonInteger(FormatVersion)),
                new(PageSeenMember, book.PageSeen ? JsonBoolean.True : JsonBoolean.False),
            };
            if (book.Days.First.TryGet(out UtcDay first))
            {
                members.Add(new JsonMember(DaysMember, new JsonObject(new[]
                {
                    new JsonMember(FirstMember, new JsonString(DailyLevel.KeyOf(first))),
                    new JsonMember(MarksMember, new JsonString(book.Days.Digits)),
                })));
            }

            if (book.Newest.TryGet(out DailyTry? newest))
            {
                members.Add(new JsonMember(NewestMember, JsonOf(newest)));
            }

            if (book.Unsent.TryGet(out DailyTry.Ended? unsent))
            {
                members.Add(new JsonMember(UnsentMember, JsonOf(unsent)));
            }

            return JsonWriter.Canonical(new JsonObject(members));
        }

        /// <summary>The book the text holds, or every problem found, each with its path.</summary>
        public static FileLoadResult<DailyBook> Read(string text)
        {
            var problems = new List<FileProblem>();
            if (!(JsonReader.Parse(text) is JsonParseResult.Parsed parsed))
            {
                problems.Add(new FileProblem("$", "is not JSON"));
                return new FileLoadResult<DailyBook>.Invalid(problems);
            }

            JsonFields? root = JsonFields.Of(parsed.Value, "$", problems);
            DailyBook? book = root == null ? null : BookOf(root, problems);
            return book != null && problems.Count == 0
                ? new FileLoadResult<DailyBook>.Loaded(book)
                : new FileLoadResult<DailyBook>.Invalid(problems);
        }

        private static JsonObject JsonOf(DailyTry attempt)
        {
            ServedBoard board = attempt.Lot.Board;
            var members = new List<JsonMember>
            {
                new(DailyAnswerJson.DayMember, new JsonString(board.Day)),
                new(DailyAnswerJson.TextMember, new JsonString(board.Text)),
                new(DailyAnswerJson.ParMember, new JsonInteger(board.Par.Bays.Value)),
            };
            switch (attempt)
            {
                case DailyTry.Open open:
                    members.Add(StateOf(DailyAnswerJson.OpenState));
                    members.Add(RecordOf(attempt.Lot.RecordOf(open.SoFar.Actions)));
                    members.Add(new JsonMember(PencilMember, PencilOf(open.SoFar.Marks)));
                    break;
                case DailyTry.Ended ended:
                    members.Add(StateOf(EndedState));
                    members.Add(RecordOf(ended.Record));
                    AddResult(members, ended.Result);
                    break;
                case DailyTry.Counted counted:
                    members.Add(StateOf(DailyAnswerJson.CountedState));
                    AddResult(members, counted.Result);
                    members.Add(new JsonMember(DailyAnswerJson.FiguresMember, FiguresOf(counted.Figures)));
                    break;
                case DailyTry.Refused refused:
                    members.Add(StateOf(RefusedState));
                    AddResult(members, refused.Result);
                    break;
                default:
                    throw new System.ArgumentOutOfRangeException(nameof(attempt), "The book has no state for this kind of try.");
            }

            return new JsonObject(members);
        }

        private static JsonMember StateOf(string state) => new(DailyAnswerJson.StateMember, new JsonString(state));

        private static JsonMember RecordOf(ActionRecord<Exit> record) =>
            new(RecordMember, new JsonString(RecordJson.Write(record, ExitJson.Instance)));

        private static void AddResult(List<JsonMember> members, DailyResult result)
        {
            members.Add(new JsonMember(DailyAnswerJson.EndMember, new JsonString(DailyAnswerJson.NameOf(result.End))));
            members.Add(new JsonMember(DailyAnswerJson.PeakMember, new JsonInteger(result.Peak.Bays.Value)));
        }

        private static JsonArray PencilOf(ReadOnlyArray<MarkedColours> marks)
        {
            var bits = new List<JsonValue>(marks.Count);
            foreach (MarkedColours covers in marks)
            {
                bits.Add(new JsonInteger(covers.Bits));
            }

            return new JsonArray(bits);
        }

        /// <summary>
        /// The figures as the server's answer writes them. The wins at each peak are looked up from no bays on until every win
        /// is found, since Core's platform allowlist holds no walk over a dictionary; the figures' counts add up, as their one
        /// reader makes sure (<see cref="DailyTally"/>).
        /// </summary>
        private static JsonObject FiguresOf(DailyTally figures)
        {
            var peaks = new List<JsonMember>();
            int left = figures.Won;
            for (int bays = 0; left > 0; bays++)
            {
                if (figures.WinsByPeak.TryGetValue(new CapacityCount(bays), out int wins))
                {
                    peaks.Add(new JsonMember(bays.ToString(CultureInfo.InvariantCulture), new JsonInteger(wins)));
                    left -= wins;
                }
            }

            return new JsonObject(new[]
            {
                new JsonMember(DailyAnswerJson.OpenedMember, new JsonInteger(figures.Opened)),
                new JsonMember(DailyAnswerJson.WonMember, new JsonInteger(figures.Won)),
                new JsonMember(DailyAnswerJson.FailedMember, new JsonInteger(figures.Failed)),
                new JsonMember(DailyAnswerJson.ConcededMember, new JsonInteger(figures.Conceded)),
                new JsonMember(DailyAnswerJson.PeaksMember, new JsonObject(peaks)),
            });
        }

        private static DailyBook? BookOf(JsonFields root, List<FileProblem> problems)
        {
            string? format = root.RequiredString(FormatMember);
            if (format != null && format != Format)
            {
                root.Report(FormatMember, "is not " + Format);
            }

            long? version = root.RequiredInteger(FormatVersionMember, FormatVersion, FormatVersion);
            bool? pageSeen = AnswerFields.BooleanIn(root, PageSeenMember);
            DailyDays? days = DaysOf(root, problems);
            DailyTry? newest = TryIn(root, NewestMember, problems);
            DailyTry? unsent = TryIn(root, UnsentMember, problems);
            if (unsent != null && !(unsent is DailyTry.Ended))
            {
                root.Report(UnsentMember, "is not a try whose record waits for the server");
            }

            root.RejectUnknownFields();
            return format == Format && version != null && pageSeen != null && days != null
                ? new DailyBook(pageSeen.Value, days, OptionOf(newest), OptionOf(unsent as DailyTry.Ended))
                : null;
        }

        private static Option<T> OptionOf<T>(T? value)
            where T : class => value == null ? Option.None<T>() : Option.Some(value);

        /// <summary>The days the book holds, none when it has no member for them; null after reporting why not.</summary>
        private static DailyDays? DaysOf(JsonFields root, List<FileProblem> problems)
        {
            JsonValue? value = root.Optional(DaysMember);
            if (value == null)
            {
                return DailyDays.None;
            }

            JsonFields? days = JsonFields.Of(value, root.PathOf(DaysMember), problems);
            string? first = days?.RequiredString(FirstMember);
            string? marks = days?.RequiredString(MarksMember);
            if (days == null || first == null || marks == null)
            {
                return null;
            }

            days.RejectUnknownFields();
            if (DailyLevel.DayOf(first).TryGet(out UtcDay day) && DailyDays.Kept(day, marks).TryGet(out DailyDays? kept))
            {
                return kept;
            }

            days.Report(MarksMember, "are not the marks of the days from a first day played");
            return null;
        }

        /// <summary>The try the member holds; null when the book has none, and after reporting why it does not read.</summary>
        private static DailyTry? TryIn(JsonFields root, string member, List<FileProblem> problems)
        {
            JsonValue? value = root.Optional(member);
            JsonFields? fields = value == null ? null : JsonFields.Of(value, root.PathOf(member), problems);
            if (fields == null)
            {
                return null;
            }

            PeakPar? par = DailyAnswerJson.ParOf(fields);
            ServedBoard? board = DailyAnswerJson.BoardOf(fields, par);
            string? state = fields.RequiredString(DailyAnswerJson.StateMember);
            if (board == null || state == null)
            {
                return null;
            }

            if (!DailyLot.Of(board).TryGet(out DailyLot? lot))
            {
                fields.Report(DailyAnswerJson.TextMember, "is not a level the engine loads");
                return null;
            }

            DailyTry? read = TryOf(state, fields, lot);
            fields.RejectUnknownFields();
            return read;
        }

        private static DailyTry? TryOf(string state, JsonFields fields, DailyLot lot)
        {
            switch (state)
            {
                case DailyAnswerJson.OpenState:
                    ActionRecord<Exit>? soFar = RecordIn(fields, lot);
                    ReadOnlyArray<MarkedColours>? marks = PencilIn(fields, lot);
                    return soFar == null || marks == null ? null : new DailyTry.Open(lot, new KeptAttempt(soFar.Actions, marks.Value));
                case EndedState:
                    ActionRecord<Exit>? record = RecordIn(fields, lot);
                    DailyResult? ended = DailyAnswerJson.ResultOf(fields, lot.Board.Par);
                    return record == null || ended == null ? null : new DailyTry.Ended(lot, record, ended);
                case DailyAnswerJson.CountedState:
                    DailyResult? counted = DailyAnswerJson.ResultOf(fields, lot.Board.Par);
                    DailyTally? figures = DailyAnswerJson.FiguresOf(fields);
                    return counted == null || figures == null ? null : new DailyTry.Counted(lot, counted, figures);
                case RefusedState:
                    DailyResult? refused = DailyAnswerJson.ResultOf(fields, lot.Board.Par);
                    return refused == null ? null : new DailyTry.Refused(lot, refused);
                default:
                    fields.Report(DailyAnswerJson.StateMember, "is no state of a try");
                    return null;
            }
        }

        /// <summary>The record the try holds: of a first try at the lot; null after reporting why not.</summary>
        private static ActionRecord<Exit>? RecordIn(JsonFields fields, DailyLot lot)
        {
            string? text = fields.RequiredString(RecordMember);
            if (text == null)
            {
                return null;
            }

            if (RecordJson.Read(text, ExitJson.Instance) is RecordReadResult<Exit>.Read { Record: var record }
                && record.Mode == PlayMode.DailyProof && record.RulesVersion == LotText.RulesVersion && record.Level == lot.Board.Level)
            {
                return record;
            }

            fields.Report(RecordMember, "is not a record of a first try at the lot");
            return null;
        }

        /// <summary>The pencil marks the try holds, one set for each vehicle of the lot; null after reporting why not.</summary>
        private static ReadOnlyArray<MarkedColours>? PencilIn(JsonFields fields, DailyLot lot)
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

            if (marks.Count == sets.Items.Count && marks.Count == lot.Entry.Level.VehicleCount)
            {
                return ReadOnlyArray.CopyOf(marks);
            }

            fields.Report(PencilMember, "are not the pencil marks of each vehicle of the lot");
            return null;
        }
    }
}
