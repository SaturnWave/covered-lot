using System.Globalization;
using System.Net;
using CoveredLot.Core.Online;
using PuzzleCore;
using PuzzleCore.Json;

namespace CoveredLotCloud.Check
{
    /// <summary>
    /// The module's Daily Lot answers as the phone reads them: each whole Cloud Code reply goes through Core's own reader
    /// (<see cref="DailyAnswerJson"/>), so a reply the phone could not read passes no check.
    /// </summary>
    public static class DailyReplies
    {
        /// <summary>Whether GetDaily answered 200 that the pool holds no board today.</summary>
        public static bool IsNoBoard(Reply reply) =>
            reply.Status == HttpStatusCode.OK && DailyAnswerJson.ReadDaily(reply.Text) is FileLoadResult<DailyAnswer>.Loaded { Value: DailyAnswer.NoBoard };

        /// <summary>The board GetDaily's answer of 200 serves a player whose attempt is open; none for any other answer.</summary>
        public static Option<ServedBoard> OpenIn(Reply reply) =>
            reply.Status == HttpStatusCode.OK && DailyAnswerJson.ReadDaily(reply.Text) is FileLoadResult<DailyAnswer>.Loaded { Value: DailyAnswer.Open open }
                ? Option.Some(open.Board)
                : Option.None<ServedBoard>();

        /// <summary>GetDaily's answer of 200 to a player whose attempt is counted; none for any other answer.</summary>
        public static Option<DailyAnswer.Counted> CountedDayIn(Reply reply) =>
            reply.Status == HttpStatusCode.OK && DailyAnswerJson.ReadDaily(reply.Text) is FileLoadResult<DailyAnswer>.Loaded { Value: DailyAnswer.Counted counted }
                ? Option.Some(counted)
                : Option.None<DailyAnswer.Counted>();

        /// <summary>The day of the board GetDaily's answer of 200 serves, open or counted; none for any other answer.</summary>
        public static Option<string> ServedDayIn(Reply reply) =>
            OpenIn(reply).TryGet(out ServedBoard? open) ? Option.Some(open.Day)
            : CountedDayIn(reply).TryGet(out DailyAnswer.Counted? counted) ? Option.Some(counted.Board.Day)
            : Option.None<string>();

        /// <summary>SubmitDaily's answer of 200 that counts the record; none for any other answer.</summary>
        public static Option<DailyRecordAnswer.Counted> CountedIn(Reply reply) =>
            reply.Status == HttpStatusCode.OK
            && DailyAnswerJson.ReadRecordAnswer(reply.Text) is FileLoadResult<DailyRecordAnswer>.Loaded { Value: DailyRecordAnswer.Counted counted }
                ? Option.Some(counted)
                : Option.None<DailyRecordAnswer.Counted>();

        /// <summary>Whether SubmitDaily answered 200 that it refuses the record for the reason.</summary>
        public static bool IsRefusedAs(Reply reply, DailyRefusal reason) =>
            reply.Status == HttpStatusCode.OK
            && DailyAnswerJson.ReadRecordAnswer(reply.Text) is FileLoadResult<DailyRecordAnswer>.Loaded { Value: DailyRecordAnswer.Refused refused }
            && refused.Reason == reason;

        /// <summary>Whether the two boards are the same day's, with the same text and par.</summary>
        public static bool SameBoard(ServedBoard left, ServedBoard right) =>
            left.Day == right.Day && left.Text == right.Text && left.Par.Bays.Value == right.Par.Bays.Value;

        /// <summary>Whether the day's figures count the win: an opened attempt, a win, and a win at its peak.</summary>
        public static bool CountsTheWin(DailyTally figures, DailyResult win) =>
            figures.Opened >= 1 && figures.Won >= 1 && figures.WinsByPeak.TryGetValue(win.Peak.Bays, out int wins) && wins >= 1;
    }

    /// <summary>Daily Lot results compared, and written as the check's lines show them.</summary>
    public static class DailyResults
    {
        /// <summary>Whether the two results have the same end, peak and par.</summary>
        public static bool Same(DailyResult left, DailyResult right) =>
            left.End == right.End && left.Peak.Bays.Value == right.Peak.Bays.Value && left.Par.Bays.Value == right.Par.Bays.Value;

        /// <summary>The result in words, such as "won at a peak of 5 bays, par 5".</summary>
        public static string Describe(DailyResult result) =>
            DailyAnswerJson.NameOf(result.End) + " at a peak of " + result.Peak.Bays.Value.ToString(CultureInfo.InvariantCulture)
            + " bays, par " + result.Par.Bays.Value.ToString(CultureInfo.InvariantCulture);
    }
}
