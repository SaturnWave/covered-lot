using System.Linq;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Session;
using CoveredLot.Core.Testing;
using CoveredLot.Core.Tests.Support;
using PuzzleCore;
using PuzzleCore.Rules;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The level's Insight (P12 item 4; CoveredLot.md, "Insight"; Q28, Q42, Q93) on form A's catalogue, whose Example has
    /// the covered blue 3 and red 7 and whose Level 12 is covered too: a navigator made over a catalogue, which plays as
    /// the owner does, uses it once per level on a cover, which then shows open in its colour, and keeps it for the level's
    /// every new session, Again and the level opened again; a tap on an open vehicle spends nothing; a level without
    /// covers, or once it is over, has none to use; and a tester has none at all.
    /// </summary>
    public sealed class NavigatorInsightTests
    {
        private static readonly OwnerCode TestOwner = new(OwnerCode.Sha256Of("TESTOWNER2345678"));

        private static readonly PieceId OpenBlue = new(0);
        private static readonly PieceId CoveredBlue = new(3);
        private static readonly PieceId CoveredRed = new(7);

        /// <summary>Form A's Level 12, slot 11, the first covered level after the warm-up.</summary>
        private const int FormALevelTwelve = 12;

        [Fact]
        public void The_owner_s_Insight_shows_one_cover_in_its_colour_and_an_open_vehicle_spends_nothing()
        {
            Navigator navigator = OnTheExample();
            GameSession session = Playing(navigator).Session;

            Assert.True(navigator.HasInsight);
            Assert.True(navigator.CanUseInsight);
            Assert.False(navigator.UseInsight(OpenBlue));
            Assert.True(navigator.CanUseInsight);
            Assert.True(navigator.UseInsight(CoveredBlue));

            Assert.False(session.IsShownCovered(CoveredBlue));
            Assert.True(session.InsightUsed);
            Assert.False(navigator.CanUseInsight);
            Assert.False(navigator.UseInsight(CoveredRed));
            Assert.True(session.IsShownCovered(CoveredRed));
            TileFace face = BoardPicture.Of(session).Tiles.Single(tile => tile.Piece == CoveredBlue).Face;
            Assert.Equal(Swatch.Blue, Assert.IsType<TileFace.Open>(face).Swatch);
        }

        [Fact]
        public void The_level_s_Insight_carries_over_to_Again_and_to_the_level_opened_again_but_not_to_another_level()
        {
            Navigator navigator = OnTheExample();
            Assert.True(navigator.UseInsight(CoveredBlue));

            navigator.Again();
            GameSession again = Playing(navigator).Session;
            Assert.False(again.IsShownCovered(CoveredBlue));
            Assert.True(again.IsShownCovered(CoveredRed));
            Assert.False(navigator.CanUseInsight);

            navigator.BackToList();
            navigator.Open(0);
            Assert.False(Playing(navigator).Session.IsShownCovered(CoveredBlue));
            Assert.False(navigator.CanUseInsight);

            navigator.Open(FormALevelTwelve);
            Assert.True(navigator.CanUseInsight);
        }

        [Fact]
        public void A_level_without_covers_and_a_level_that_is_over_have_no_Insight_to_use()
        {
            Navigator navigator = OnTheExample();
            navigator.Open(1);
            Assert.True(navigator.HasInsight);
            Assert.False(navigator.CanUseInsight);
            Assert.False(navigator.UseInsight(OpenBlue));

            navigator.Open(0);
            GameSession session = Playing(navigator).Session;
            Assert.Empty(SessionTaps.TapAll(session, 0, 3, 1, 8));

            Assert.IsType<Outcome.Failed>(session.Outcome);
            Assert.False(navigator.CanUseInsight);
            Assert.False(navigator.UseInsight(CoveredRed));
            Assert.False(session.InsightUsed);
        }

        [Fact]
        public void The_owner_s_form_switch_starts_the_new_form_s_entries_with_their_Insight_unused()
        {
            // The Example is entry 0 of both forms, so an Insight kept by index across the switch would show up on it.
            var saves = new MemorySaves(TestSave.Start(new TestPlayer.Owner(TestForm.A)));
            var navigator = new Navigator(saves, new RecordingCatalogues().Load, TestOwner);
            navigator.Open(0);
            Assert.True(navigator.UseInsight(CoveredBlue));

            navigator.SwitchForm();
            navigator.Open(0);

            GameSession formB = Playing(navigator).Session;
            Assert.False(formB.InsightUsed);
            Assert.True(formB.IsShownCovered(CoveredBlue));
            Assert.True(navigator.CanUseInsight);
        }

        [Fact]
        public void A_tester_has_no_Insight()
        {
            TesterCode code = TesterCode.Parse("K7Q2MU").TryGet(out TesterCode? parsed) ? parsed : throw new Xunit.Sdk.XunitException("no code");
            var saves = new MemorySaves(TestSave.Of(new TestPlayer.Tester(code), new LevelNumber(13)));
            var navigator = new Navigator(saves, new RecordingCatalogues().Load, TestOwner);
            navigator.Play();
            GameSession session = Playing(navigator).Session;
            var covered = new PieceId(1);
            Assert.True(session.IsShownCovered(covered), "Form B's Level 13 covers vehicle 1.");

            Assert.False(navigator.HasInsight);
            Assert.False(navigator.CanUseInsight);
            Assert.False(navigator.UseInsight(covered));
            Assert.True(session.IsShownCovered(covered));
        }

        /// <summary>A navigator over form A's catalogue, as the owner plays it, with the Example open.</summary>
        private static Navigator OnTheExample()
        {
            var navigator = new Navigator(LevelCatalogue.Load(new DiskLevelTexts(), TestForm.A));
            navigator.Open(0);
            return navigator;
        }

        private static AppScreen.Playing Playing(Navigator navigator) => Assert.IsType<AppScreen.Playing>(navigator.Screen);
    }
}
