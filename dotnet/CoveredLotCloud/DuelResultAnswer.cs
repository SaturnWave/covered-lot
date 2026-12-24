using System.Collections.Generic;
using CoveredLot.Core.Online;
using Newtonsoft.Json;
using PuzzleCore;

namespace CoveredLotCloud
{
    /// <summary>
    /// A result in the duels' answers, <c>{"duel":"…","kind":"rated","outcome":"won","mine":{…},"theirs":{…},"opponent":[12,345],"opponent-sign":"snail","rating":{"before":1500,"after":1662},"at":"…","new":true}</c>,
    /// or for a void duel <c>{"duel":"…","kind":"rated","outcome":"void","mine":{…},"at":"…"}</c>, "withdrawn" in place of "void"
    /// when it went void because the opponent deleted their online data. "opponent" is absent when the result keeps no
    /// opponent, "opponent-sign" also when they stood no sign beside their name, "rating" in a friend duel, which changes none,
    /// and "new" unless the answer shows the result for the first time. After the opponent stand the lines the two have said
    /// (Q232), <c>"said":"good-duel"</c> the player's and <c>"heard":"thanks"</c> the opponent's, each once it is said, and
    /// <c>"blocked":true</c> when the player has blocked the opponent, whose line is then left out.
    /// </summary>
    public sealed class DuelResultAnswer
    {
        private DuelResultAnswer(
            string duel, string kind, string outcome, DuelPlayAnswer mine, DuelPlayAnswer? theirs, Option<PlayerBadge> opponent, TalkAnswer talk,
            RatingChangeAnswer? rating, string at, bool? isNew)
        {
            Duel = duel;
            Kind = kind;
            Outcome = outcome;
            Mine = mine;
            Theirs = theirs;
            if (opponent.TryGet(out PlayerBadge badge))
            {
                Opponent = new[] { badge.Name.First, badge.Name.Second };
                OpponentSign = badge.Sign.TryGet(out PlayerSign sign) ? LeagueAnswerJson.NameOf(sign) : null;
            }

            Said = talk.Said;
            Heard = talk.Heard;
            Blocked = talk.Blocked;
            Rating = rating;
            At = at;
            New = isNew;
        }

        [JsonProperty(DuelAnswerJson.DuelMember)]
        public string Duel { get; }

        [JsonProperty(DuelAnswerJson.KindMember)]
        public string Kind { get; }

        [JsonProperty(DuelAnswerJson.OutcomeMember)]
        public string Outcome { get; }

        [JsonProperty(DuelAnswerJson.MineMember)]
        public DuelPlayAnswer Mine { get; }

        [JsonProperty(DuelAnswerJson.TheirsMember, NullValueHandling = NullValueHandling.Ignore)]
        public DuelPlayAnswer? Theirs { get; }

        /// <summary>The opponent's name's two numbers, first and second.</summary>
        [JsonProperty(DuelAnswerJson.OpponentMember, NullValueHandling = NullValueHandling.Ignore)]
        public IReadOnlyList<int>? Opponent { get; }

        /// <summary>The sign beside the opponent's name; left out when they stood none there.</summary>
        [JsonProperty(DuelAnswerJson.OpponentSignMember, NullValueHandling = NullValueHandling.Ignore)]
        public string? OpponentSign { get; }

        /// <summary>The player's line to the opponent; left out while they have said none.</summary>
        [JsonProperty(DuelAnswerJson.SaidMember, NullValueHandling = NullValueHandling.Ignore)]
        public string? Said { get; }

        /// <summary>The opponent's line to the player; left out while they have said none, and when the player has blocked them.</summary>
        [JsonProperty(DuelAnswerJson.HeardMember, NullValueHandling = NullValueHandling.Ignore)]
        public string? Heard { get; }

        /// <summary>True when the player has blocked the opponent; left out otherwise.</summary>
        [JsonProperty(DuelAnswerJson.BlockedMember, NullValueHandling = NullValueHandling.Ignore)]
        public bool? Blocked { get; }

        [JsonProperty(DuelAnswerJson.RatingMember, NullValueHandling = NullValueHandling.Ignore)]
        public RatingChangeAnswer? Rating { get; }

        [JsonProperty(DuelAnswerJson.AtMember)]
        public string At { get; }

        /// <summary>True when the answer shows the result for the first time; left out otherwise.</summary>
        [JsonProperty(DuelAnswerJson.NewMember, NullValueHandling = NullValueHandling.Ignore)]
        public bool? New { get; }

        /// <summary>The kept result as an answer to the record's player shows it, new when it was not seen before.</summary>
        public static DuelResultAnswer Of(KeptDuel kept, DuelRecord record)
        {
            string kind = DuelAnswerJson.NameOf(kept.Kind);
            string at = DuelTimes.Text(kept.At);
            bool? isNew = kept.Seen ? null : true;
            if (!kept.Theirs.TryGet(out DuelPlay? theirs))
            {
                string outcome = kept.Stage == DuelStage.Withdrawn ? DuelAnswerJson.WithdrawnOutcome : DuelAnswerJson.VoidOutcome;
                return new DuelResultAnswer(kept.Duel.Hex, kind, outcome, DuelPlayAnswer.Of(kept.Mine), null, Option.None<PlayerBadge>(), TalkAnswer.None, null, at, isNew);
            }

            Option<PlayerBadge> opponent = kept.Opponent.TryGet(out DuelOpponent? named) ? Option.Some(named.Badge) : Option.None<PlayerBadge>();
            RatingChangeAnswer? rating = kept.Rating.TryGet(out DuelRatingChange change) ? new RatingChangeAnswer(change.Before, change.After) : null;
            return new DuelResultAnswer(
                kept.Duel.Hex, kind, DuelAnswerJson.NameOf(DuelRules.Compare(kept.Mine, theirs)), DuelPlayAnswer.Of(kept.Mine), DuelPlayAnswer.Of(theirs),
                opponent, TalkAnswer.Of(kept, record), rating, at, isNew);
        }

        /// <summary>The names of the lines the two have said, each null while it is not to be told, and whether the player has blocked the opponent, null when not.</summary>
        private sealed record TalkAnswer(string? Said, string? Heard, bool? Blocked)
        {
            public static TalkAnswer None { get; } = new(null, null, null);

            public static TalkAnswer Of(KeptDuel kept, DuelRecord record)
            {
                bool isBlocked = kept.Opponent.TryGet(out DuelOpponent? opponent) && record.HasBlocked(opponent.Player);
                return new TalkAnswer(NameOf(kept.Said), isBlocked ? null : NameOf(kept.Heard), isBlocked ? true : null);
            }

            private static string? NameOf(Option<DuelLine> line) => line.TryGet(out DuelLine said) ? DuelAnswerJson.NameOf(said) : null;
        }

        /// <summary>A rated duel's change of the player's shown rating, <c>{"before":1500,"after":1662}</c>.</summary>
        public sealed class RatingChangeAnswer
        {
            public RatingChangeAnswer(int before, int after)
            {
                Before = before;
                After = after;
            }

            [JsonProperty(DuelAnswerJson.BeforeMember)]
            public int Before { get; }

            [JsonProperty(DuelAnswerJson.AfterMember)]
            public int After { get; }
        }
    }
}
