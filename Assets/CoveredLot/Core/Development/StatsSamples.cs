using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Daily;
using CoveredLot.Core.Insights;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Session;
using CoveredLot.Core.Testing;
using PuzzleCore;
using PuzzleCore.Records;

namespace CoveredLot.Core.Development
{
    /// <summary>
    /// The players whose stats the picked design draws (docs/design-q198/pick/stats.html, Q229), for the captures run and the
    /// screens' tests: a sample is a save and the desks its stats are counted from. They have data of their own, as the player
    /// of <see cref="DailySamples"/> has more stars and solved nearly every day on the first try.
    /// </summary>
    public static class StatsSamples
    {
        /// <summary>The stars of Level 1 to 33: 14 wins at par, 10 one bay over it and 9 with more, 71 stars together.</summary>
        private const string PlayersStars = "333" + "321321321321321321321321321" + "332";

        /// <summary>The stars of a new player's eight levels, 19 together.</summary>
        private const string NewPlayersStars = "33323131";

        /// <summary>
        /// The marks up to yesterday: 23 days solved in runs of 6, 11 and 6, six of them on a later try, and two days missed
        /// between the runs.
        /// </summary>
        private const string MarksToYesterday = "525255" + "00" + "52555255255" + "00" + "324545";

        public static TestSave SaveOf(StatsSample sample) => SaveWith(sample == StatsSample.NewPlayer ? NewPlayersStars : PlayersStars);

        /// <summary>The desks the sample's stats are counted from: the player's Daily Lots and their Insight.</summary>
        /// <param name="texts">Where the shipped levels' texts are read from.</param>
        public static Desks DesksOf(StatsSample sample, ILevelTexts texts) => Desks.None.With(DailyOf(sample, texts)).With(InsightOf(sample, texts));

        private static DailyDesk DailyOf(StatsSample sample, ILevelTexts texts) =>
            sample == StatsSample.Player ? DailySamples.DeskAfter(MarksToYesterday, texts) : DailySamples.DeskOf(DailySample.FirstDay, texts);

        /// <summary>The Insight that lifted a cover on each of the last three covered levels before the player won it, or a new player's.</summary>
        private static InsightDesk InsightOf(StatsSample sample, ILevelTexts texts)
        {
            InsightDesk desk = InsightSamples.DeskOver(InsightBook.Empty);
            if (sample == StatsSample.NewPlayer)
            {
                return desk;
            }

            desk.Taught();
            foreach (CatalogueEntry entry in CoveredLevelsUpTo(PlayersStars.Length, texts).TakeLast(InsightStock.Most))
            {
                if (entry.Reference.TryGet(out LevelRef? level))
                {
                    desk.Lifted(level.Level, entry.Level.Vehicles.First(vehicle => vehicle.StartsCovered).Id, afterAWin: false);
                }
            }

            return desk;
        }

        private static IEnumerable<CatalogueEntry> CoveredLevelsUpTo(int lastWon, ILevelTexts texts) =>
            LevelCatalogue.Load(texts, TestForm.A) is CatalogueResult.Ready ready
                ? ready.Entries.Take(lastWon + 1).Where(entry => entry.HasCovers && entry.Reference.HasValue)
                : throw new InvalidOperationException("The game ships no levels for the samples' stats.");

        /// <summary>The save of an owner on form A who has won as many levels as there are digits, each with so many stars.</summary>
        private static TestSave SaveWith(string stars)
        {
            TestSave save = TestSave.Start(new TestPlayer.Owner(TestForm.A));
            for (int index = 0; index < stars.Length; index++)
            {
                save = save.WithLevelWon(new LevelNumber(index + 1), (StarRating)(stars[index] - '0'));
            }

            return save;
        }
    }
}
