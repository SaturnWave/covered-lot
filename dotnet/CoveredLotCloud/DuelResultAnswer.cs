using System.Collections.Generic;
using CoveredLot.Core.Online;
using Newtonsoft.Json;
using PuzzleCore;

namespace CoveredLotCloud
{
    /// <summary>
    /// A result in the duels' answers, <c>{"duel":"…","kind":"rated","outcome":"won","mine":{…},"theirs":{…},"opponent":[12,345],"rating":{"before":1500,"after":1662},"at":"…","new":true}</c>,
    /// or for a void duel <c>{"duel":"…","kind":"rated","outcome":"void","mine":{…},"at":"…"}</c>, "withdrawn" in place of "void"
    /// when it went void because the opponent deleted their online data. "opponent" is absent when the result keeps no
    /// opponent, "rating" in a friend duel, which changes none, and "new" unless the answer shows the result for the first
    /// time.
    /// </summary>
    public sealed class DuelResultAnswer
    {
        private DuelResultAnswer(
            string duel, string kind, string outcome, DuelPlayAnswer mine, DuelPlayAnswer? theirs, IReadOnlyList<int>? opponent, RatingChangeAnswer? rating,
            string at, bool? isNew)
        {
            Duel = duel;
            Kind = kind;
            Outcome = outcome;
            Mine = mine;
            Theirs = theirs;
            Opponent = opponent;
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
                return new DuelResultAnswer(kept.Duel.Hex, kind, outcome, DuelPlayAnswer.Of(kept.Mine), null, null, null, at, isNew);
            }

            IReadOnlyList<int>? opponent = kept.Opponent.TryGet(out DuelOpponent? named) ? new[] { named.Name.First, named.Name.Second } : null;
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
