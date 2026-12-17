using CoveredLot.Core.Online;
using Newtonsoft.Json;

namespace CoveredLotCloud
{
    /// <summary>
    /// SubmitDaily's answer, written with the names <see cref="DailyAnswerJson"/> spells: the record counted,
    /// <c>{"verdict":"counted","end":"won","peak":5,"par":4,"figures":{…}}</c>, or refused,
    /// <c>{"verdict":"refused","refusal":"too-late"}</c>. Each case comes from its own factory and holds only its own members.
    /// </summary>
    public sealed class SubmitDailyAnswer
    {
        private SubmitDailyAnswer(string verdict, string? refusal, string? end, int? peak, int? par, FiguresAnswer? figures)
        {
            Verdict = verdict;
            Refusal = refusal;
            End = end;
            Peak = peak;
            Par = par;
            Figures = figures;
        }

        [JsonProperty(DailyAnswerJson.VerdictMember)]
        public string Verdict { get; }

        /// <summary>The first check the record failed (<see cref="DailyAnswerJson.NameOf(DailyRefusal)"/>); absent when counted.</summary>
        [JsonProperty(DailyAnswerJson.RefusalMember, NullValueHandling = NullValueHandling.Ignore)]
        public string? Refusal { get; }

        [JsonProperty(DailyAnswerJson.EndMember, NullValueHandling = NullValueHandling.Ignore)]
        public string? End { get; }

        [JsonProperty(DailyAnswerJson.PeakMember, NullValueHandling = NullValueHandling.Ignore)]
        public int? Peak { get; }

        [JsonProperty(DailyAnswerJson.ParMember, NullValueHandling = NullValueHandling.Ignore)]
        public int? Par { get; }

        [JsonProperty(DailyAnswerJson.FiguresMember, NullValueHandling = NullValueHandling.Ignore)]
        public FiguresAnswer? Figures { get; }

        public static SubmitDailyAnswer Counted(DailyResult result, DailyFigures figures) =>
            new(DailyAnswerJson.CountedVerdict, null, DailyAnswerJson.NameOf(result.End), result.Peak.Bays.Value, result.Par.Bays.Value,
                FiguresAnswer.Of(figures));

        public static SubmitDailyAnswer Refused(DailyRefusal reason) =>
            new(DailyAnswerJson.RefusedVerdict, DailyAnswerJson.NameOf(reason), null, null, null, null);
    }
}
