using System;
using System.Linq;
using CoveredLot.Core.Development;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Session;
using CoveredLot.Core.Shop;
using CoveredLot.Core.Tests.Support;
using PuzzleCore;
using PuzzleCore.Rules;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The pictures for the store's page show what they are taken for (P15 item 10). The levels are the campaign's, so a pack
    /// that has other boards at their numbers is noticed here, before pictures of them are taken.
    /// </summary>
    public sealed class StoreSamplesTests
    {
        [Theory]
        [InlineData(StorePicture.CoveredLevel, nameof(AppScreen.Playing))]
        [InlineData(StorePicture.DailyLot, nameof(AppScreen.Daily))]
        [InlineData(StorePicture.Duel, nameof(AppScreen.DuelEnded))]
        [InlineData(StorePicture.League, nameof(AppScreen.League))]
        [InlineData(StorePicture.Ground, nameof(AppScreen.Playing))]
        [InlineData(StorePicture.Win, nameof(AppScreen.Playing))]
        [InlineData(StorePicture.Home, nameof(AppScreen.Home))]
        [InlineData(StorePicture.Replay, nameof(AppScreen.Replay))]
        public void Each_picture_is_of_its_screen(StorePicture picture, string screen) => Assert.Equal(screen, Opened(picture).Screen.GetType().Name);

        [Fact]
        public void The_covered_level_is_in_the_middle_of_play_with_covers_gone_and_covers_left()
        {
            GameSession session = Played(StorePicture.CoveredLevel);

            int coveredAtFirst = session.Entry.Level.Vehicles.Count(vehicle => vehicle.StartsCovered);
            int covered = session.Entry.Level.Vehicles.Count(vehicle => session.IsShownCovered(vehicle.Id));
            Assert.IsType<Outcome.InPlay>(session.Outcome);
            Assert.InRange(covered, 2, coveredAtFirst - 1);
            Assert.InRange(session.State.OccupiedSlots, 2, session.Entry.PeakPar.Bays.Value);
        }

        [Fact]
        public void The_level_on_the_ground_has_every_colour_and_no_cover()
        {
            GameSession session = Played(StorePicture.Ground);

            Assert.IsType<Outcome.InPlay>(session.Outcome);
            Assert.Equal(6, session.Entry.Level.Vehicles.Select(vehicle => vehicle.Colour).Distinct().Count());
            Assert.DoesNotContain(session.Entry.Level.Vehicles, vehicle => vehicle.StartsCovered);
            Assert.InRange(session.State.OccupiedSlots, 2, session.Entry.PeakPar.Bays.Value);
            Assert.Equal(LotSkin.Timber, Opened(StorePicture.Ground).SkinInUse);
        }

        [Fact]
        public void The_win_is_worth_three_stars_and_gives_an_Insight()
        {
            Navigator navigator = Opened(StorePicture.Win);
            Slide(StorePicture.Win, InPlay(navigator));

            Assert.IsType<Outcome.Won>(InPlay(navigator).Outcome);
            Assert.Equal(StarRating.Three, Stars.For(InPlay(navigator).Peak, InPlay(navigator).Entry.PeakPar));
            Assert.True(EarnedPicture.Of(navigator).HasValue);
        }

        private static Navigator Opened(StorePicture picture)
        {
            Navigator navigator = SamplePlayers.Over(StoreSamples.SaveOf(picture), StoreSamples.DesksOf(picture, new DiskLevelTexts()));
            StoreSamples.Open(picture, navigator);

            return navigator;
        }

        /// <summary>The session of the picture's level once its pieces have slid out.</summary>
        private static GameSession Played(StorePicture picture)
        {
            GameSession session = InPlay(Opened(picture));
            Slide(picture, session);

            return session;
        }

        private static void Slide(StorePicture picture, GameSession session)
        {
            foreach (PieceId piece in StoreSamples.SlidesOf(picture, session))
            {
                Assert.IsType<TapFeedback.Moved>(session.Tap(piece));
            }
        }

        private static GameSession InPlay(Navigator navigator) => Assert.IsType<AppScreen.Playing>(navigator.Screen).Session;
    }
}
