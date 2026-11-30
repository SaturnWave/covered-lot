using System.Linq;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Session;
using CoveredLot.Core.Tests.Support;
using PuzzleCore;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The ledger highlight (P12 item 4) on the Example, whose covered vehicles are the blue 3 and the red 7 and whose
    /// ledger lists red, blue and yellow: the ledger's pills carry their colours; blue marks both covers, and yellow, of
    /// which no vehicle is covered, none; once the blue 3 is seen, shown by Insight or lifted, blue marks none and red the
    /// red 7 alone; a cover whose pencil marks leave the colour out is not marked for it (the provisional rule by pencil
    /// marks, until the user chooses); and the board marks the tiles of the covers the highlight gives, and no tile
    /// without one.
    /// </summary>
    public sealed class LedgerHighlightTests
    {
        private static readonly ColourId Red = new(1);
        private static readonly ColourId Blue = new(2);
        private static readonly ColourId Yellow = new(3);
        private static readonly PieceId CoveredBlue = new(3);
        private static readonly PieceId CoveredRed = new(7);

        [Fact]
        public void The_ledger_s_pills_carry_their_colours()
        {
            HudPicture hud = HudPicture.Of(new GameSession(ShippedCatalogue.Example()));

            Assert.Equal(new[] { Red, Blue, Yellow }, hud.Ledger.Select(pill => pill.Colour));
        }

        [Fact]
        public void Blue_marks_both_covers_and_yellow_none_at_the_start()
        {
            var session = new GameSession(ShippedCatalogue.Example());

            Assert.Equal(new[] { CoveredBlue, CoveredRed }, LedgerHighlight.CoversOf(session, Blue));
            Assert.Empty(LedgerHighlight.CoversOf(session, Yellow));
        }

        [Fact]
        public void Once_Insight_has_shown_the_blue_cover_blue_marks_none_and_red_the_red_cover_alone()
        {
            var navigator = new Navigator(CatalogueOfFormA());
            navigator.Open(0);
            GameSession session = Assert.IsType<AppScreen.Playing>(navigator.Screen).Session;
            Assert.True(navigator.UseInsight(CoveredBlue));

            Assert.Empty(LedgerHighlight.CoversOf(session, Blue));
            Assert.Equal(new[] { CoveredRed }, LedgerHighlight.CoversOf(session, Red));
        }

        [Fact]
        public void Once_the_blue_cover_has_lifted_blue_marks_none_and_red_the_red_cover_alone()
        {
            var session = new GameSession(ShippedCatalogue.Example());
            Assert.Empty(SessionTaps.TapAll(session, 0, 3));

            Assert.Empty(LedgerHighlight.CoversOf(session, Blue));
            Assert.Equal(new[] { CoveredRed }, LedgerHighlight.CoversOf(session, Red));
        }

        [Fact]
        public void A_cover_whose_pencil_marks_leave_the_colour_out_is_not_marked_for_it()
        {
            var session = new GameSession(ShippedCatalogue.Example());
            Assert.True(session.ToggleMark(CoveredBlue, Red));

            Assert.Equal(new[] { CoveredRed }, LedgerHighlight.CoversOf(session, Blue));
            Assert.Equal(new[] { CoveredBlue, CoveredRed }, LedgerHighlight.CoversOf(session, Red));

            Assert.True(session.ToggleMark(CoveredRed, Yellow));
            Assert.Empty(LedgerHighlight.CoversOf(session, Blue));
            Assert.Equal(new[] { CoveredBlue }, LedgerHighlight.CoversOf(session, Red));
        }

        [Fact]
        public void The_board_marks_the_tiles_of_the_covers_the_highlight_gives_and_none_without_one()
        {
            var session = new GameSession(ShippedCatalogue.Example());

            BoardPicture lit = BoardPicture.Of(session, Option.Some(Blue));
            BoardPicture plain = BoardPicture.Of(session);

            Assert.Equal(new[] { CoveredBlue, CoveredRed }, lit.Tiles.Where(tile => tile.Highlighted).Select(tile => tile.Piece));
            Assert.DoesNotContain(plain.Tiles, tile => tile.Highlighted);
            Assert.DoesNotContain(BoardPicture.Of(session, Option.Some(Yellow)).Tiles, tile => tile.Highlighted);
        }

        private static Catalogue.CatalogueResult CatalogueOfFormA() =>
            Catalogue.LevelCatalogue.Load(new DiskLevelTexts(), Catalogue.TestForm.A);
    }
}
