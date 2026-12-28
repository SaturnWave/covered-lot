using System;
using System.Linq;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Daily;
using CoveredLot.Core.Leagues;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Session;
using CoveredLot.Core.Shop;
using CoveredLot.Core.Testing;
using PuzzleCore;
using PuzzleMeta;

namespace CoveredLot.Core.Development
{
    /// <summary>
    /// The player whose game the pictures on the store's page show (P15 item 10), for the run that takes them: one of the
    /// store's version, far into its campaign. What they have beside the levels is the design's player's
    /// (<see cref="DailySamples"/>, <see cref="LeagueSamples"/>, <see cref="DuelSamples"/>, <see cref="ShopSamples"/>).
    /// </summary>
    public static class StoreSamples
    {
        /// <summary>How many pieces have slid out of a level that is shown in the middle of play.</summary>
        private const int SlidesIntoALevel = 3;

        /// <summary>The ground the player has put in use, for 30 days solved.</summary>
        private const LotSkin GroundShown = LotSkin.Timber;

        private static readonly LevelNumber Covered = new(730);
        private static readonly LevelNumber InEveryColour = new(793);

        /// <summary>The save of the player with the picture's level next: every level before it is won, most of them at par.</summary>
        public static TestSave SaveOf(StorePicture picture)
        {
            LevelNumber next = picture == StorePicture.Ground ? InEveryColour : Covered;
            TestSave save = TestSave.Of(new TestPlayer.StorePlayer(), next).WithGold(new Gold(1250));
            for (int level = 1; level < next.Value; level++)
            {
                save = save.WithLevelWon(new LevelNumber(level), level % 4 == 0 ? StarRating.Two : StarRating.Three);
            }

            return save;
        }

        /// <summary>All that the full version has beside the levels.</summary>
        /// <param name="texts">Where the shipped levels' texts are read from, one of which is the day's lot.</param>
        public static Desks DesksOf(StorePicture picture, ILevelTexts texts)
        {
            DailyDesk daily = DailyOf(picture, texts);
            LeagueDesk league = picture == StorePicture.League
                ? LeagueSamples.DeskOf(LeagueSample.Week, daily)
                : LeagueSamples.DeskBeside(picture == StorePicture.DailyLot ? DailySample.Solved : DailySample.NotPlayed, daily);

            return Desks.None.With(daily).With(league)
                .With(DuelSamples.DeskOf(DuelsOf(picture), texts))
                .With(ShopSamples.DeskOf(ShopSample.Page))
                .With(InsightSamples.DeskOf(InsightSample.OneToEarn))
                .With(LivesSamples.DeskOf(LivesSample.FourHeld));
        }

        /// <summary>Presses the way from the player's home to what the picture shows.</summary>
        public static void Open(StorePicture picture, Navigator navigator)
        {
            switch (picture)
            {
                case StorePicture.CoveredLevel or StorePicture.Win:
                    navigator.Play();
                    break;
                case StorePicture.DailyLot:
                    navigator.ShowDaily();
                    break;
                case StorePicture.Duel or StorePicture.Replay:
                    DuelSamples.Open(DuelsOf(picture), navigator);
                    break;
                case StorePicture.League:
                    LeagueSamples.Open(LeagueSample.Week, navigator);
                    break;
                case StorePicture.Ground:
                    navigator.ShowShop();
                    navigator.LookAtGround(GroundShown);
                    navigator.UseGround();
                    navigator.LeaveShop();
                    navigator.LeaveShop();
                    navigator.Play();
                    break;
                case StorePicture.Home:
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(picture), picture, "Not a picture of the store's page.");
            }
        }

        /// <summary>The pieces that slide out of the picture's level before it is taken, one after the other: on the way to a win at par.</summary>
        public static ReadOnlyArray<PieceId> SlidesOf(StorePicture picture, GameSession session) => picture switch
        {
            StorePicture.CoveredLevel or StorePicture.Ground => ReadOnlyArray.CopyOf(InsightSamples.WinningOrder(session).Take(SlidesIntoALevel)),
            StorePicture.Win => InsightSamples.WinningOrder(session),
            _ => ReadOnlyArray.Empty<PieceId>(),
        };

        private static DailyDesk DailyOf(StorePicture picture, ILevelTexts texts) => picture switch
        {
            StorePicture.DailyLot => DailySamples.DeskOf(DailySample.Solved, texts),
            StorePicture.League => LeagueSamples.DailyOf(LeagueSample.Week, texts),
            StorePicture.Ground => DailySamples.DeskAfterAYear(texts),
            _ => DailySamples.DeskOf(DailySample.NotPlayed, texts),
        };

        private static DuelSample DuelsOf(StorePicture picture) => picture switch
        {
            StorePicture.Duel => DuelSample.Won,
            StorePicture.Replay => DuelSample.Watching,
            _ => DuelSample.Page,
        };
    }
}
