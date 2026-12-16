using System;
using Newtonsoft.Json;

namespace CoveredLotCloud
{
    /// <summary>
    /// The answer of SubmitWin as the phone reads it: <c>{"verdict":"accepted","level":"greybox-jam-1-a-0000","stars":3,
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
        [JsonProperty("verdict")]
        public string Verdict { get; }

        /// <summary>The refused record's first failed check (<see cref="WireName"/>); absent when accepted.</summary>
        [JsonProperty("refusal", NullValueHandling = NullValueHandling.Ignore)]
        public string? Refusal { get; }

        /// <summary>The accepted record's level id; absent when refused.</summary>
        [JsonProperty("level", NullValueHandling = NullValueHandling.Ignore)]
        public string? Level { get; }

        /// <summary>The accepted attempt's stars; absent when refused.</summary>
        [JsonProperty("stars", NullValueHandling = NullValueHandling.Ignore)]
        public int? Stars { get; }

        /// <summary>The level's best stars after the win; absent when refused.</summary>
        [JsonProperty("levelBest", NullValueHandling = NullValueHandling.Ignore)]
        public int? LevelBest { get; }

        /// <summary>The total of the player's best stars after the win, the test board's score; absent when refused.</summary>
        [JsonProperty("totalStars", NullValueHandling = NullValueHandling.Ignore)]
        public int? TotalStars { get; }

        public static SubmitWinAnswer Accepted(WinVerdict.Accepted win, BestStars best)
        {
            int levelBest = best.For(win.Level.Level).TryGet(out var rating) ? (int)rating : throw new ArgumentException(
                "The bests after a win hold the won level.", nameof(best));
            return new SubmitWinAnswer("accepted", null, win.Level.Level.Value, (int)win.Stars, levelBest, best.Total);
        }

        public static SubmitWinAnswer Refused(Refusal reason) => new("refused", WireName(reason), null, null, null, null);

        /// <summary>The refusal as the answer spells it.</summary>
        public static string WireName(Refusal reason) => reason switch
        {
            CoveredLotCloud.Refusal.Malformed => "malformed",
            CoveredLotCloud.Refusal.UnsupportedVersion => "unsupported-version",
            CoveredLotCloud.Refusal.UnknownLevel => "unknown-level",
            CoveredLotCloud.Refusal.NotCampaign => "not-campaign",
            CoveredLotCloud.Refusal.InvalidReplay => "invalid-replay",
            CoveredLotCloud.Refusal.NotWon => "not-won",
            _ => throw new ArgumentOutOfRangeException(nameof(reason), "Not a refusal."),
        };
    }
}
