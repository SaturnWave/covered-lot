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
    /// and "new" unless the answer shows the result for the first time.
    /// </summary>
    public sealed class DuelResultAnswer
    {
        private DuelResultAnswer(
            string duel, string kind, string outcome, DuelPlayAnswer mine, DuelPlayAnswer? theirs, Option<PlayerBadge> opponent, RatingChangeAnswer? rating,
            string at, bool? isNew)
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

        [JsonProperty(DuelAnswerJson.RatingMember, NullValueHandling = NullValueHandling.Ignore)]
        public RatingChangeAnswer? Rating { get; }

        [JsonProperty(DuelAnswerJson.AtMember)]
        public string At { get; }

        /// <summary>True when the answer shows the result for the first time; left out otherwise.</summary>
        [JsonProperty(DuelAnswerJson.NewMember, NullValueHandling = NullValueHandling.Ignore)]
        public bool? New { get; }

        /// <summary>The kept result as the player's answer shows it, new when it was not seen before.</summary>
        public static DuelResultAnswer Of(KeptDuel kept)
        {
            string kind = DuelAnswerJson.NameOf(kept.Kind);
            string at = DuelTimes.Text(kept.At);
            bool? isNew = kept.Seen ? null : true;
            if (!kept.Theirs.TryGet(out DuelPlay? theirs))
            {
                string outcome = kept.Stage == DuelStage.Withdrawn ? DuelAnswerJson.WithdrawnOutcome : DuelAnswerJson.VoidOutcome;
                return new DuelResultAnswer(kept.Duel.Hex, kind, outcome, DuelPlayAnswer.Of(kept.Mine), null, Option.None<PlayerBadge>(), null, at, isNew);
            }

            Option<PlayerBadge> opponent = kept.Opponent.TryGet(out DuelOpponent? named) ? Option.Some(named.Badge) : Option.None<PlayerBadge>();
            RatingChangeAnswer? rating = kept.Rating.TryGet(out DuelRatingChange change) ? new RatingChangeAnswer(change.Before, change.After) : null;
            return new DuelResultAnswer(
                kept.Duel.Hex, kind, DuelAnswerJson.NameOf(DuelRules.Compare(kept.Mine, theirs)), DuelPlayAnswer.Of(kept.Mine), DuelPlayAnswer.Of(theirs),
                opponent, rating, at, isNew);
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
