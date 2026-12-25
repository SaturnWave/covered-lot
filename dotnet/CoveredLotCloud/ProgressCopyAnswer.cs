using System.Collections.Generic;
using CoveredLot.Core.Online;
using CoveredLot.Core.Progress;
using Newtonsoft.Json;
using PuzzleCore;

namespace CoveredLotCloud
{
    /// <summary>
    /// GetProgress's and KeepProgress's answer, written with the names <see cref="ProgressAnswerJson"/> spells:
    /// <c>{"copy":"…","name":[12,345],"sign":"snail"}</c>, "copy" only while one is kept, "name" only for a player who has one,
    /// and "sign" only while they stand one beside it.
    /// </summary>
    public sealed class ProgressCopyAnswer
    {
        private ProgressCopyAnswer(string? copy, IReadOnlyList<int>? name, string? sign)
        {
            Copy = copy;
            Name = name;
            Sign = sign;
        }

        /// <summary>The copy in its own text (<see cref="ProgressCopyJson"/>); left out while none is kept.</summary>
        [JsonProperty(ProgressAnswerJson.CopyMember, NullValueHandling = NullValueHandling.Ignore)]
        public string? Copy { get; }

        /// <summary>The name's two numbers, first and second; left out for a player nothing has named yet.</summary>
        [JsonProperty(ProgressAnswerJson.NameMember, NullValueHandling = NullValueHandling.Ignore)]
        public IReadOnlyList<int>? Name { get; }

        /// <summary>The sign beside the name; left out when the player stands none there.</summary>
        [JsonProperty(ProgressAnswerJson.SignMember, NullValueHandling = NullValueHandling.Ignore)]
        public string? Sign { get; }

        public static ProgressCopyAnswer Of(Option<ProgressCopy> copy, Option<PlayerBadge> badge)
        {
            string? text = copy.TryGet(out ProgressCopy? kept) ? ProgressCopyJson.Write(kept) : null;
            return badge.TryGet(out PlayerBadge known)
                ? new ProgressCopyAnswer(
                    text,
                    new[] { known.Name.First, known.Name.Second },
                    known.Sign.TryGet(out PlayerSign sign) ? LeagueAnswerJson.NameOf(sign) : null)
                : new ProgressCopyAnswer(text, null, null);
        }
    }
}
