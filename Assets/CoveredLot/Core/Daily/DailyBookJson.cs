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
    ///   "newest": { "state": "ended", "day": "2026-12-20", "text": "…", "par": 3, "record": "…", "end": "failed", "peak": 6 },
    ///   "laterPeak": 4,
    ///   "unsent": { "state": "ended", "day": "2026-12-19", "text": "…", "par": 4, "record": "…", "end": "won", "peak": 4 }
    /// }
    /// </code>
    /// The days' marks are a digit for each day from the first (<see cref="DailyMark"/>). A try holds its board, and by its
    /// state: open, its record so far, as the text RecordJson writes, and the pencil marks of each vehicle as bits; ended,
    /// its record and its result; counted, its result and everyone's figures; refused or deleted, its result. The board, the
    /// result and the figures are spelt as the server's answers spell them (<see cref="DailyAnswerJson"/>). The best later try
    /// at the newest lot is a win, held by its peak, where one earned more stars than the first try. A player with no day yet
    /// has no "days", and one with no try no "newest"; one who has turned their streak off has "streakOff": true. Reading is
    /// strict: a text that holds anything else is no book.
    /// </summary>
    public static class DailyBookJson
    {
        public const string Format = "covered-lot-daily";
        public const int FormatVersion = 1;

        private const string PageSeenMember = "pageSeen";
        private const string StreakOffMember = "streakOff";
        private const string DaysMember = "days";
        private const string FirstMember = "first";
        private const string MarksMember = "marks";
        private const string NewestMember = "newest";
        private const string LaterPeakMember = "laterPeak";
        private const string UnsentMember = "unsent";

        private const string EndedState = "ended";
        private const string RefusedState = "refused";
        private const string DeletedState = "deleted";

        public static string Write(DailyBook book)
        {
            List<JsonMember> members = BookJson.Begin(Format, FormatVersion);
            members.Add(new JsonMember(PageSeenMember, book.PageSeen ? JsonBoolean.True : JsonBoolean.False));
            if (book.Streak == StreakSwitch.Off)
            {
                members.Add(new JsonMember(StreakOffMember, JsonBoolean.True));
            }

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

            if (book.BestLater.TryGet(out DailyResult? later))
            {
                members.Add(new JsonMember(LaterPeakMember, new JsonInteger(later.Peak.Bays.Value)));
            }

            if (book.Unsent.TryGet(out DailyTry.Ended? unsent))
            {
                members.Add(new JsonMember(UnsentMember, JsonOf(unsent)));
            }

            return JsonWriter.Canonical(new JsonObject(members));
        }

        /// <summary>The book the text holds, or every problem found, each with its path.</summary>
        public static FileLoadResult<DailyBook> Read(string text) => BookJson.Read<DailyBook>(text, Format, FormatVersion, BookOf);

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
                    members.Add(KeptAttemptJson.RecordOf(attempt.Lot.RecordOf(open.SoFar.Actions)));
                    members.Add(KeptAttemptJson.PencilOf(open.SoFar.Marks));
                    break;
                case DailyTry.Ended ended:
                    members.Add(StateOf(EndedState));
                    members.Add(KeptAttemptJson.RecordOf(ended.Record));
                    KeptAttemptJson.AddResult(members, ended.Result);
                    break;
                case DailyTry.Counted counted:
                    members.Add(StateOf(DailyAnswerJson.CountedState));
                    KeptAttemptJson.AddResult(members, counted.Result);
                    members.Add(new JsonMember(DailyAnswerJson.FiguresMember, FiguresOf(counted.Figures)));
                    break;
                case DailyTry.Refused refused:
                    members.Add(StateOf(RefusedState));
                    KeptAttemptJson.AddResult(members, refused.Result);
                    break;
                case DailyTry.Deleted deleted:
                    members.Add(StateOf(DeletedState));
                    KeptAttemptJson.AddResult(members, deleted.Result);
                    break;
                default:
                    throw new System.ArgumentOutOfRangeException(nameof(attempt), "The book has no state for this kind of try.");
            }

            return new JsonObject(members);
        }

        private static JsonMember StateOf(string state) => new(DailyAnswerJson.StateMember, new JsonString(state));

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
            bool? pageSeen = AnswerFields.BooleanIn(root, PageSeenMember);
            bool? streakOff = AnswerFields.MarkIn(root, StreakOffMember, "is there without being true");
            DailyDays? days = DaysOf(root, problems);
            DailyTry? newest = TryIn(root, NewestMember, problems);
            bool laterReads = LaterIn(root, newest, out Option<DailyResult> later);
            DailyTry? unsent = TryIn(root, UnsentMember, problems);
            if (unsent != null && !(unsent is DailyTry.Ended))
            {
                root.Report(UnsentMember, "is not a try whose record waits for the server");
            }

            return pageSeen != null && streakOff != null && days != null && laterReads
                ? new DailyBook(
                    pageSeen.Value, streakOff.Value ? StreakSwitch.Off : StreakSwitch.On, days, OptionOf(newest), later, OptionOf(unsent as DailyTry.Ended))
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

        /// <summary>
        /// Whether the best later try at the newest lot reads: None where the book has none, and otherwise a win with more stars
        /// than the first try, which has ended; false after reporting why not.
        /// </summary>
        private static bool LaterIn(JsonFields root, DailyTry? newest, out Option<DailyResult> later)
        {
            later = Option.None<DailyResult>();
            if (root.Optional(LaterPeakMember) == null)
            {
                return true;
            }

            if (!(root.RequiredInteger(LaterPeakMember, 0, int.MaxValue) is long peak))
            {
                return false;
            }

            if (newest == null || !newest.Ending.TryGet(out DailyResult? first))
            {
                root.Report(LaterPeakMember, "stands beside no first try that has ended");
                return false;
            }

            var win = new DailyResult(DailyEnd.Won, new Peak(new CapacityCount((int)peak)), first.Par);
            if (peak < first.Par.Bays.Value || peak > newest.Lot.Entry.Level.Bays.Value || !win.HasMoreStarsThan(first))
            {
                root.Report(LaterPeakMember, "is no win at this lot with more stars than the first try");
                return false;
            }

            later = Option.Some(win);
            return true;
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
                    KeptAttempt? soFar = KeptAttemptJson.SoFarIn(fields, PlayMode.DailyProof, lot.Board.Level, lot.Entry.Level);
                    return soFar == null ? null : new DailyTry.Open(lot, soFar);
                case EndedState:
                    ActionRecord<Exit>? record = KeptAttemptJson.RecordIn(fields, PlayMode.DailyProof, lot.Board.Level);
                    DailyResult? ended = DailyAnswerJson.ResultOf(fields, lot.Board.Par);
                    return record == null || ended == null ? null : new DailyTry.Ended(lot, record, ended);
                case DailyAnswerJson.CountedState:
                    DailyResult? counted = DailyAnswerJson.ResultOf(fields, lot.Board.Par);
                    DailyTally? figures = DailyAnswerJson.FiguresOf(fields);
                    return counted == null || figures == null ? null : new DailyTry.Counted(lot, counted, figures);
                case RefusedState:
                    DailyResult? refused = DailyAnswerJson.ResultOf(fields, lot.Board.Par);
                    return refused == null ? null : new DailyTry.Refused(lot, refused);
                case DeletedState:
                    DailyResult? deleted = DailyAnswerJson.ResultOf(fields, lot.Board.Par);
                    return deleted == null ? null : new DailyTry.Deleted(lot, deleted);
                default:
                    fields.Report(DailyAnswerJson.StateMember, "is no state of a try");
                    return null;
            }
        }
    }
}
