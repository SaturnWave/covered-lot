using System;
using System.Collections.Generic;
using System.Globalization;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Session;
using PuzzleCore;
using PuzzleCore.Jam;
using PuzzleCore.Json;

namespace CoveredLot.Core.Online
{
    /// <summary>
    /// The Daily Lot's answers on the wire (Q182), spelt here once for both ends: the module writes its answers with these
    /// names, and the phone reads Cloud Code's replies with <see cref="ReadDaily"/> and <see cref="ReadRecordAnswer"/>.
    /// GetDaily answers <c>{"state":"open","day":"2026-12-17","text":"…","par":4}</c>,
    /// <c>{"state":"counted","day":"2026-12-17","text":"…","par":4,"end":"won","peak":5,"figures":{…}}</c> or
    /// <c>{"state":"no-board"}</c>. SubmitDaily answers <c>{"verdict":"counted","end":"won","peak":5,"par":4,"figures":{…}}</c>
    /// or <c>{"verdict":"refused","refusal":"too-late"}</c>. The day's figures are
    /// <c>{"opened":3,"won":1,"failed":1,"conceded":0,"peaks":{"5":1}}</c>, the wins by their peak's number of bays.
    /// </summary>
    public static class DailyAnswerJson
    {
        /// <summary>GetDaily's answer: the counted attempt's state, or that the pool has no board today.</summary>
        public const string StateMember = "state";

        public const string OpenState = "open";

        public const string CountedState = "counted";

        public const string NoBoardState = "no-board";

        /// <summary>The board's day: its key, <c>yyyy-MM-dd</c>.</summary>
        public const string DayMember = "day";

        /// <summary>The board's level text.</summary>
        public const string TextMember = "text";

        /// <summary>The board's par, in bays.</summary>
        public const string ParMember = "par";

        /// <summary>How the counted attempt ended (<see cref="NameOf(DailyEnd)"/>).</summary>
        public const string EndMember = "end";

        /// <summary>The counted attempt's peak, in bays.</summary>
        public const string PeakMember = "peak";

        public const string FiguresMember = "figures";

        /// <summary>SubmitDaily's answer: counted or refused.</summary>
        public const string VerdictMember = "verdict";

        public const string CountedVerdict = "counted";

        public const string RefusedVerdict = "refused";

        /// <summary>A refused answer's other member: the name of the first check the record failed.</summary>
        public const string RefusalMember = "refusal";

        public const string OpenedMember = "opened";

        public const string WonMember = "won";

        public const string FailedMember = "failed";

        public const string ConcededMember = "conceded";

        /// <summary>The wins at each peak: an object whose members are numbers of bays, each with its count of wins.</summary>
        public const string PeaksMember = "peaks";

        /// <summary>Every refusal, in the order of the module's checks, through which a name is read back.</summary>
        private static readonly ReadOnlyArray<DailyRefusal> Refusals = ReadOnlyArray.CopyOf(new[]
        {
            DailyRefusal.Malformed, DailyRefusal.UnsupportedVersion, DailyRefusal.NotDaily, DailyRefusal.TooLate, DailyRefusal.UnknownBoard,
            DailyRefusal.NotOpened, DailyRefusal.AlreadyCounted, DailyRefusal.InvalidReplay, DailyRefusal.NotFinished,
        });

        private static readonly ReadOnlyArray<DailyEnd> Ends = ReadOnlyArray.CopyOf(new[] { DailyEnd.Won, DailyEnd.Failed, DailyEnd.Conceded });

        /// <summary>The refusal as the answer spells it.</summary>
        public static string NameOf(DailyRefusal reason) => reason switch
        {
            DailyRefusal.Malformed => "malformed",
            DailyRefusal.UnsupportedVersion => "unsupported-version",
            DailyRefusal.NotDaily => "not-daily",
            DailyRefusal.TooLate => "too-late",
            DailyRefusal.UnknownBoard => "unknown-board",
            DailyRefusal.NotOpened => "not-opened",
            DailyRefusal.AlreadyCounted => "already-counted",
            DailyRefusal.InvalidReplay => "invalid-replay",
            DailyRefusal.NotFinished => "not-finished",
            _ => throw new ArgumentOutOfRangeException(nameof(reason), reason, "Not a refusal of the daily."),
        };

        /// <summary>The refusal the answer spells so; None for any other text.</summary>
        public static Option<DailyRefusal> RefusalNamed(string name) => Named(Refusals, NameOf, name);

        /// <summary>The end as the answer spells it.</summary>
        public static string NameOf(DailyEnd end) => end switch
        {
            DailyEnd.Won => "won",
            DailyEnd.Failed => "failed",
            DailyEnd.Conceded => "conceded",
            _ => throw new ArgumentOutOfRangeException(nameof(end), end, "Not an end of a counted attempt."),
        };

        /// <summary>The end the answer spells so; None for any other text.</summary>
        public static Option<DailyEnd> EndNamed(string name) => Named(Ends, NameOf, name);

        /// <summary>
        /// GetDaily's answer in Cloud Code's reply, or every problem found, each with its path. The answer, the module's own,
        /// is read strictly: a state, and only that state's members. An open or counted answer holds the day's key, a
        /// level's text and the par; a counted one also the result, whose peak, for a win, is no lower than the par, and the
        /// day's figures, whose counts add up.
        /// </summary>
        public static FileLoadResult<DailyAnswer> ReadDaily(string reply) => ModuleReply.Read(reply, DailyOf);

        /// <summary>
        /// SubmitDaily's answer in Cloud Code's reply, or every problem found, each with its path. Read strictly: a verdict,
        /// counted or refused, and only that verdict's members. A counted answer holds the result, with the board's par, and
        /// the day's figures; a refused one holds the name of a refusal.
        /// </summary>
        public static FileLoadResult<DailyRecordAnswer> ReadRecordAnswer(string reply) => ModuleReply.Read(reply, RecordAnswerOf);

        private static DailyAnswer? DailyOf(JsonFields answer)
        {
            DailyAnswer? read;
            switch (answer.RequiredString(StateMember))
            {
                case OpenState:
                    ServedBoard? open = BoardOf(answer, ParOf(answer));
                    read = open == null ? null : new DailyAnswer.Open(open);
                    break;
                case CountedState:
                    read = CountedOf(answer);
                    break;
                case NoBoardState:
                    read = new DailyAnswer.NoBoard();
                    break;
                case null:
                    return null;
                default:
                    answer.Report(StateMember, "is none of " + OpenState + ", " + CountedState + " and " + NoBoardState);
                    return null;
            }

            answer.RejectUnknownFields();
            return read;
        }

        private static DailyAnswer? CountedOf(JsonFields answer)
        {
            PeakPar? par = ParOf(answer);
            ServedBoard? board = BoardOf(answer, par);
            DailyResult? result = ResultOf(answer, par);
            DailyTally? figures = FiguresOf(answer);
            return board == null || result == null || figures == null ? null : new DailyAnswer.Counted(board, result, figures);
        }

        private static DailyRecordAnswer? RecordAnswerOf(JsonFields answer)
        {
            DailyRecordAnswer? read;
            switch (answer.RequiredString(VerdictMember))
            {
                case CountedVerdict:
                    DailyResult? result = ResultOf(answer, ParOf(answer));
                    DailyTally? figures = FiguresOf(answer);
                    read = result == null || figures == null ? null : new DailyRecordAnswer.Counted(result, figures);
                    break;
                case RefusedVerdict:
                    read = RefusedOf(answer);
                    break;
                case null:
                    return null;
                default:
                    answer.Report(VerdictMember, "is neither " + CountedVerdict + " nor " + RefusedVerdict);
                    return null;
            }

            answer.RejectUnknownFields();
            return read;
        }

        private static DailyRecordAnswer? RefusedOf(JsonFields answer)
        {
            string? name = answer.RequiredString(RefusalMember);
            if (name == null)
            {
                return null;
            }

            if (RefusalNamed(name).TryGet(out DailyRefusal reason))
            {
                return new DailyRecordAnswer.Refused(reason);
            }

            answer.Report(RefusalMember, "names no refusal");
            return null;
        }

        /// <summary>The par the answer holds; null after reporting why not.</summary>
        private static PeakPar? ParOf(JsonFields answer)
        {
            long? bays = answer.RequiredInteger(ParMember, 0, int.MaxValue);
            return bays == null ? (PeakPar?)null : new PeakPar(new CapacityCount((int)bays.Value));
        }

        /// <summary>The board the answer holds, with the par read before; null after reporting each problem.</summary>
        private static ServedBoard? BoardOf(JsonFields answer, PeakPar? par)
        {
            string? day = answer.RequiredString(DayMember);
            string? text = answer.RequiredString(TextMember);
            if (day != null && !DailyLevel.IsDayKey(day))
            {
                answer.Report(DayMember, "is not a day's key, yyyy-MM-dd");
                day = null;
            }

            if (text != null && !(LotText.Read(text) is LotTextResult.Read))
            {
                answer.Report(TextMember, "is not a level's text");
                text = null;
            }

            return day == null || text == null || par == null ? null : new ServedBoard(day, text, par.Value);
        }

        /// <summary>
        /// The result the answer holds, with the par read before; null after reporting each problem. A win's peak is never
        /// below the par, which is the lowest peak over every winning order.
        /// </summary>
        private static DailyResult? ResultOf(JsonFields answer, PeakPar? par)
        {
            string? endName = answer.RequiredString(EndMember);
            long? peak = answer.RequiredInteger(PeakMember, 0, int.MaxValue);
            Option<DailyEnd> end = endName == null ? Option.None<DailyEnd>() : EndNamed(endName);
            if (endName != null && !end.HasValue)
            {
                answer.Report(EndMember, "names no end");
            }

            if (!end.TryGet(out DailyEnd ended) || peak == null || par == null)
            {
                return null;
            }

            if (ended == DailyEnd.Won && peak.Value < par.Value.Bays.Value)
            {
                answer.Report(PeakMember, "is below the par, which no win's peak is");
                return null;
            }

            return new DailyResult(ended, new Peak(new CapacityCount((int)peak.Value)), par.Value);
        }

        /// <summary>
        /// The day's figures the answer holds; null after reporting each problem. Their counts add up: no more attempts ended
        /// than were opened, and the wins at each peak add up to the wins.
        /// </summary>
        private static DailyTally? FiguresOf(JsonFields answer)
        {
            JsonFields? figures = answer.RequiredObject(FiguresMember);
            if (figures == null)
            {
                return null;
            }

            long? opened = figures.RequiredInteger(OpenedMember, 0, int.MaxValue);
            long? won = figures.RequiredInteger(WonMember, 0, int.MaxValue);
            long? failed = figures.RequiredInteger(FailedMember, 0, int.MaxValue);
            long? conceded = figures.RequiredInteger(ConcededMember, 0, int.MaxValue);
            SortedDictionary<CapacityCount, int>? winsByPeak = WinsByPeakOf(figures, out long winsAtPeaks);
            figures.RejectUnknownFields();
            if (opened == null || won == null || failed == null || conceded == null || winsByPeak == null)
            {
                return null;
            }

            if (won.Value + failed.Value + conceded.Value > opened.Value)
            {
                figures.Report(OpenedMember, "is below the attempts that ended");
                return null;
            }

            if (winsAtPeaks != won.Value)
            {
                figures.Report(PeaksMember, "do not add up to the wins");
                return null;
            }

            return new DailyTally((int)opened.Value, (int)won.Value, (int)failed.Value, (int)conceded.Value, winsByPeak);
        }

        /// <summary>
        /// The wins at each peak the figures hold, and how many they add up to; null after reporting each problem. The sum
        /// is taken as they are read, since Core's platform allowlist holds no walk over a dictionary's values.
        /// </summary>
        private static SortedDictionary<CapacityCount, int>? WinsByPeakOf(JsonFields figures, out long winsAtPeaks)
        {
            winsAtPeaks = 0;
            JsonFields? peaks = figures.RequiredObject(PeaksMember);
            if (peaks == null || !(figures.Optional(PeaksMember) is JsonObject members))
            {
                return null;
            }

            var winsByPeak = new SortedDictionary<CapacityCount, int>();
            bool allRead = true;
            foreach (JsonMember peak in members.Members)
            {
                long? wins = peaks.RequiredInteger(peak.Name, 1, int.MaxValue);
                if (!IsCanonicalCount(peak.Name, out int bays))
                {
                    peaks.Report(peak.Name, "is not a number of bays");
                    allRead = false;
                }
                else if (wins == null)
                {
                    allRead = false;
                }
                else
                {
                    winsByPeak.Add(new CapacityCount(bays), (int)wins.Value);
                    winsAtPeaks += wins.Value;
                }
            }

            return allRead ? winsByPeak : null;
        }

        /// <summary>Whether the text is a count as the figures write it: decimal digits, no sign and no leading zero.</summary>
        private static bool IsCanonicalCount(string text, out int count) =>
            int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out count)
            && count.ToString(CultureInfo.InvariantCulture) == text;

        private static Option<T> Named<T>(ReadOnlyArray<T> cases, Func<T, string> nameOf, string name)
        {
            foreach (T item in cases)
            {
                if (string.Equals(nameOf(item), name, StringComparison.Ordinal))
                {
                    return Option.Some(item);
                }
            }

            return Option.None<T>();
        }
    }
}
