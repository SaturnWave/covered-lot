using System;
using CoveredLot.Core.Online;
using Newtonsoft.Json;

namespace CoveredLotCloud
{
    /// <summary>
    /// An open attempt in the duels' answers: the duel and its kind, the player's seat, the board's text and par, and when the
    /// attempt's time runs out, <c>{"duel":"…","kind":"rated","seat":"first","text":"…","par":4,"due":"2026-12-21T09:30:00Z"}</c>.
    /// </summary>
    public sealed class DuelAttemptAnswer
    {
        private DuelAttemptAnswer(string duel, string kind, string seat, string text, int par, string due)
        {
            Duel = duel;
            Kind = kind;
            Seat = seat;
            Text = text;
            Par = par;
            Due = due;
        }

        [JsonProperty(DuelAnswerJson.DuelMember)]
        public string Duel { get; }

        [JsonProperty(DuelAnswerJson.KindMember)]
        public string Kind { get; }

        [JsonProperty(DuelAnswerJson.SeatMember)]
        public string Seat { get; }

        [JsonProperty(DuelAnswerJson.TextMember)]
        public string Text { get; }

        [JsonProperty(DuelAnswerJson.ParMember)]
        public int Par { get; }

        [JsonProperty(DuelAnswerJson.DueMember)]
        public string Due { get; }

        /// <summary>The duel's open attempt, the player's, whose seat is given. Throws for a duel with no attempt open.</summary>
        public static DuelAttemptAnswer Of(StoredDuel duel, DuelSeat seat)
        {
            DuelProgress progress = duel.State.Value.Progress;
            return progress is DuelProgress.FirstPlaying or DuelProgress.SecondPlaying && progress.Due.TryGet(out DateTimeOffset due)
                ? new(duel.Duel.Hex, DuelAnswerJson.NameOf(progress.Kind), DuelAnswerJson.NameOf(seat), duel.Board.Text, duel.Board.Par.Bays.Value, DuelTimes.Text(due))
                : throw new ArgumentException("The duel has no attempt open.", nameof(duel));
        }
    }
}
