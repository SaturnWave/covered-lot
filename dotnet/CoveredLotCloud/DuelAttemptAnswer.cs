using System;
using CoveredLot.Core.Online;
using Newtonsoft.Json;

namespace CoveredLotCloud
{
    /// <summary>
    /// An open attempt in the duels' answers: the duel, the player's seat, the board's text and par, and when the attempt's
    /// time runs out, <c>{"duel":"…","seat":"first","text":"…","par":4,"due":"2026-12-21T09:30:00Z"}</c>.
    /// </summary>
    public sealed class DuelAttemptAnswer
    {
        private DuelAttemptAnswer(string duel, string seat, string text, int par, string due)
        {
            Duel = duel;
            Seat = seat;
            Text = text;
            Par = par;
            Due = due;
        }

        [JsonProperty(DuelAnswerJson.DuelMember)]
        public string Duel { get; }

        [JsonProperty(DuelAnswerJson.SeatMember)]
        public string Seat { get; }

        [JsonProperty(DuelAnswerJson.TextMember)]
        public string Text { get; }

        [JsonProperty(DuelAnswerJson.ParMember)]
        public int Par { get; }

        [JsonProperty(DuelAnswerJson.DueMember)]
        public string Due { get; }

        public static DuelAttemptAnswer Of(DuelId duel, DuelSeat seat, PoolBoard board, DateTimeOffset due) =>
            new(duel.Hex, DuelAnswerJson.NameOf(seat), board.Text, board.Par.Bays.Value, DuelTimes.Text(due));
    }
}
