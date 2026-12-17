using CoveredLot.Core.Online;
using Newtonsoft.Json;

namespace CoveredLotCloud
{
    /// <summary>
    /// GetDaily's answer, written with the names <see cref="DailyAnswerJson"/> spells for the module and the phone: today's
    /// board with the counted attempt open, <c>{"state":"open","day":"2026-12-17","text":"…","par":4}</c>; the same with the
    /// attempt counted, its end, its peak and the day's figures; or <c>{"state":"no-board"}</c>. Each case comes from its
    /// own factory and holds only its own members.
    /// </summary>
    public sealed class GetDailyAnswer
    {
        private GetDailyAnswer(string state, string? day, string? text, int? par, string? end, int? peak, FiguresAnswer? figures)
        {
            State = state;
            Day = day;
            Text = text;
            Par = par;
            End = end;
            Peak = peak;
            Figures = figures;
        }

        [JsonProperty(DailyAnswerJson.StateMember)]
        public string State { get; }

        [JsonProperty(DailyAnswerJson.DayMember, NullValueHandling = NullValueHandling.Ignore)]
        public string? Day { get; }

        [JsonProperty(DailyAnswerJson.TextMember, NullValueHandling = NullValueHandling.Ignore)]
        public string? Text { get; }

        [JsonProperty(DailyAnswerJson.ParMember, NullValueHandling = NullValueHandling.Ignore)]
        public int? Par { get; }

        [JsonProperty(DailyAnswerJson.EndMember, NullValueHandling = NullValueHandling.Ignore)]
        public string? End { get; }

        [JsonProperty(DailyAnswerJson.PeakMember, NullValueHandling = NullValueHandling.Ignore)]
        public int? Peak { get; }

        [JsonProperty(DailyAnswerJson.FiguresMember, NullValueHandling = NullValueHandling.Ignore)]
        public FiguresAnswer? Figures { get; }

        public static GetDailyAnswer Open(DailyDay day, DailyBoard board) =>
            new(DailyAnswerJson.OpenState, day.Key, board.Text, board.Par.Bays.Value, null, null, null);

        public static GetDailyAnswer Counted(DailyDay day, DailyBoard board, DailyResult result, DailyFigures figures) =>
            new(DailyAnswerJson.CountedState, day.Key, board.Text, board.Par.Bays.Value, DailyAnswerJson.NameOf(result.End),
                result.Peak.Bays.Value, FiguresAnswer.Of(figures));

        public static GetDailyAnswer NoBoard() => new(DailyAnswerJson.NoBoardState, null, null, null, null, null, null);
    }
}
