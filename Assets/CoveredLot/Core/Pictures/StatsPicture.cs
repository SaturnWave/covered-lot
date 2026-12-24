using System;
using CoveredLot.Core.Stats;
using PuzzleCore;

namespace CoveredLot.Core.Pictures
{
    /// <summary>
    /// The player's stats as their page prints them (Q101; docs/design-q198/pick/stats.html): one ticket in three stubs, the
    /// campaign, the most bays used and the Daily Lot.
    /// </summary>
    public sealed class StatsPicture
    {
        private StatsPicture(PlayerStats stats)
        {
            Campaign = new StatsCampaignPicture(stats);
            Bays = new StatsBaysPicture(stats);
            Daily = StatsDailyPicture.Of(stats.Daily);
        }

        /// <summary>"STATS"</summary>
        public string Title { get; } = Copy.Caps(Copy.StatsHeading);

        public StatsCampaignPicture Campaign { get; }

        public StatsBaysPicture Bays { get; }

        public StatsDailyPicture Daily { get; }

        public static StatsPicture Of(PlayerStats stats) => new(stats);
    }

    /// <summary>A figure of the stats and its words, which stand beside it on a small ticket and under it on a large one.</summary>
    public sealed class StatsFigure
    {
        internal StatsFigure(string figure, ReadOnlyArray<string> lines)
        {
            Figure = figure;
            Lines = lines;
        }

        /// <summary>"17"</summary>
        public string Figure { get; }

        /// <summary>The words beside it: "ON THE" over "FIRST TRY".</summary>
        public ReadOnlyArray<string> Lines { get; }

        /// <summary>The words under it: "ON THE FIRST TRY".</summary>
        public string InOneLine => Copy.InOneLine(Lines);
    }

    /// <summary>The campaign's stub: the levels passed in giant print, the stars, and the covered levels won without Insight.</summary>
    public sealed class StatsCampaignPicture
    {
        internal StatsCampaignPicture(PlayerStats stats)
        {
            Passed = Copy.StatsNumber(stats.LevelsPassed);
            PassedWords = Copy.LevelsPassed(stats.LevelsPassed);
            Stars = Copy.StatsNumber(stats.Stars);
            Covered = stats.Covered.TryGet(out CoveredWins? covered)
                ? Option.Some(new StatsFigure(Copy.WithoutInsightOf(covered), ReadOnlyArray.Of(Copy.StatsCoveredLevels, Copy.StatsWithoutInsight)))
                : Option.None<StatsFigure>();
        }

        public string Heading { get; } = Copy.CampaignHeading;

        /// <summary>"33", over <see cref="PassedWords"/>.</summary>
        public string Passed { get; }

        /// <summary>"LEVELS PASSED"</summary>
        public string PassedWords { get; }

        /// <summary>"71", before a star.</summary>
        public string Stars { get; }

        /// <summary>"9 OF 12" over "COVERED LEVELS" "WITHOUT INSIGHT"; None before the first covered level is won.</summary>
        public Option<StatsFigure> Covered { get; }
    }

    /// <summary>
    /// The bays' stub: the levels passed, sorted by the most bays their best win had in use at once, each kind a piece in a bay
    /// of its own, and par's flag after the first.
    /// </summary>
    public sealed class StatsBaysPicture
    {
        internal StatsBaysPicture(PlayerStats stats) => Bays = ReadOnlyArray.Of(
            new StatsBayPicture(stats.WonAtPar, Copy.LeagueAtPar, Swatch.Blue),
            new StatsBayPicture(stats.WonOneOver, Copy.LeagueOneOver, Swatch.Yellow),
            new StatsBayPicture(stats.WonWithMore, Copy.StatsMore, Swatch.Green));

        /// <summary>"MOST BAYS USED"</summary>
        public string Heading { get; } = Copy.StatsMostBaysUsed;

        /// <summary>The flag's word.</summary>
        public string Par { get; } = Copy.ParFlag;

        /// <summary>The three bays, from the left.</summary>
        public ReadOnlyArray<StatsBayPicture> Bays { get; }
    }

    /// <summary>A bay of the stats: the levels it stands for, which its piece is as long as.</summary>
    public sealed class StatsBayPicture
    {
        internal StatsBayPicture(int levels, string word, Swatch colour)
        {
            Levels = levels;
            Count = Copy.StatsNumber(levels);
            Word = word;
            Colour = colour;
        }

        /// <summary>How many levels; with none the bay is empty.</summary>
        public int Levels { get; }

        /// <summary>"14", over the piece.</summary>
        public string Count { get; }

        /// <summary>"AT PAR", under the bay.</summary>
        public string Word { get; }

        /// <summary>The piece's colour, the bay's own and no player's choice.</summary>
        public Swatch Colour { get; }
    }

    /// <summary>The Daily Lot's stub. Closed set.</summary>
    public abstract class StatsDailyPicture
    {
        private StatsDailyPicture()
        {
        }

        public string Heading { get; } = Copy.DailyTitle;

        /// <summary>No day is solved yet: a sentence, beside the day's lot under its tarp.</summary>
        public sealed class StillToCome : StatsDailyPicture
        {
            internal StillToCome(ReadOnlyArray<string> sentence) => Sentence = sentence;

            /// <summary>The sentence in the two parts that stay whole: "Opens when you" "pass level 20."</summary>
            public ReadOnlyArray<string> Sentence { get; }
        }

        /// <summary>What the player's days have come to.</summary>
        public sealed class Totals : StatsDailyPicture
        {
            internal Totals(DailyStats.Totals daily)
            {
                Solved = new StatsFigure(Copy.StatsNumber(daily.Counts.Solved), Copy.DaysSolvedLines(daily.Counts.Solved));
                OnTheFirstTry = new StatsFigure(Copy.StatsNumber(daily.Counts.OnTheFirstTry), ReadOnlyArray.Of(Copy.StatsOnThe, Copy.StatsFirstTry));
                BestStreak = new StatsFigure(Copy.StatsNumber(daily.Counts.Best), ReadOnlyArray.Of(Copy.DailyBest, Copy.StatsStreak));
            }

            /// <summary>"23" "DAYS" "SOLVED"</summary>
            public StatsFigure Solved { get; }

            /// <summary>"17" "ON THE" "FIRST TRY"</summary>
            public StatsFigure OnTheFirstTry { get; }

            /// <summary>"11" "BEST" "STREAK": every player's, also while their streak is off, as it only ever grows (Q103).</summary>
            public StatsFigure BestStreak { get; }
        }

        internal static StatsDailyPicture Of(DailyStats daily) => daily switch
        {
            DailyStats.NotOpen waiting => new StillToCome(Copy.DailyOpensLines(waiting.OpensAt)),
            DailyStats.NoneSolved => new StillToCome(ReadOnlyArray.Of(Copy.StatsNoDay, Copy.StatsSolvedYet)),
            DailyStats.Totals totals => new Totals(totals),
            _ => throw new ArgumentOutOfRangeException(nameof(daily), "The stats have no print for this standing with the Daily Lot."),
        };
    }
}
