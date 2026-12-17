using System;
using CoveredLot.Core.Online;
using Newtonsoft.Json;

namespace CoveredLotCloud
{
    /// <summary>
    /// The answer of SubmitWin, written with the names <see cref="WinAnswerJson"/> spells for the module and the phone: <c>{"verdict":"accepted","level":"greybox-jam-1-a-0000","stars":3,
    /// "levelBest":3,"totalStars":3}</c>, or <c>{"verdict":"refused","refusal":"not-won"}</c>. An accepted answer has no
    /// refusal and a refused one has only its refusal; each comes from its own factory.
    /// </summary>
    public sealed class SubmitWinAnswer
    {
        private SubmitWinAnswer(string verdict, string? refusal, string? level, int? stars, int? levelBest, int? totalStars)
        {
            Verdict = verdict;
            Refusal = refusal;
            Level = level;
            Stars = stars;
            LevelBest = levelBest;
            TotalStars = totalStars;
        }

        /// <summary>"accepted" or "refused".</summary>
        [JsonProperty(WinAnswerJson.VerdictMember)]
        public string Verdict { get; }

        /// <summary>The refused record's first failed check (<see cref="WinAnswerJson.NameOf"/>); absent when accepted.</summary>
        [JsonProperty(WinAnswerJson.RefusalMember, NullValueHandling = NullValueHandling.Ignore)]
        public string? Refusal { get; }

        /// <summary>The accepted record's level id; absent when refused.</summary>
        [JsonProperty(WinAnswerJson.LevelMember, NullValueHandling = NullValueHandling.Ignore)]
        public string? Level { get; }

        /// <summary>The accepted attempt's stars; absent when refused.</summary>
        [JsonProperty(WinAnswerJson.StarsMember, NullValueHandling = NullValueHandling.Ignore)]
        public int? Stars { get; }

        /// <summary>The level's best stars after the win; absent when refused.</summary>
        [JsonProperty(WinAnswerJson.LevelBestMember, NullValueHandling = NullValueHandling.Ignore)]
        public int? LevelBest { get; }

        /// <summary>The total of the player's best stars after the win, the test board's score; absent when refused.</summary>
        [JsonProperty(WinAnswerJson.TotalStarsMember, NullValueHandling = NullValueHandling.Ignore)]
        public int? TotalStars { get; }

        public static SubmitWinAnswer Accepted(WinVerdict.Accepted win, BestStars best)
        {
            int levelBest = best.For(win.Level.Level).TryGet(out var rating) ? (int)rating : throw new ArgumentException(
                "The bests after a win hold the won level.", nameof(best));
            return new SubmitWinAnswer(WinAnswerJson.AcceptedVerdict, null, win.Level.Level.Value, (int)win.Stars, levelBest, best.Total);
        }

        public static SubmitWinAnswer Refused(Refusal reason) =>
            new(WinAnswerJson.RefusedVerdict, WinAnswerJson.NameOf(reason), null, null, null, null);
    }
}
