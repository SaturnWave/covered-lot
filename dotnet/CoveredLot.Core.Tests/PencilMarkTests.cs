using System.Linq;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Session;
using CoveredLot.Core.Tests.Support;
using PuzzleCore;
using PuzzleCore.Rules;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// Pencil marks (P12 item 4; CoveredLot.md, "Pencil marks"), on the Example, whose vehicles 3 (blue) and 7 (red) start
    /// covered and whose colours are red, blue and yellow: the colours a cover takes and when, what the board shows of
    /// them (the letters on a covered tile, the tick on a ghost whose marks held its colour), the wheel a long press opens,
    /// and a retry's session, which starts without marks (Q42).
    /// </summary>
    public sealed class PencilMarkTests
    {
        private static readonly ColourId Red = new(1);
        private static readonly ColourId Blue = new(2);
        private static readonly ColourId Yellow = new(3);
        private static readonly ColourId Green = new(4);

        /// <summary>The Example's covered blue vehicle, which the taps 0 and 3 drive out.</summary>
        private static readonly PieceId CoveredBlue = new(3);

        /// <summary>The Example's covered red vehicle, still in the lot after the losing taps 0, 3, 1 and 8.</summary>
        private static readonly PieceId CoveredRed = new(7);

        /// <summary>An open vehicle of the Example, the blue 0.</summary>
        private static readonly PieceId OpenBlue = new(0);

        [Fact]
        public void Marked_colours_toggle_and_list_in_ascending_order_of_their_ids()
        {
            MarkedColours marks = MarkedColours.None.Toggled(Yellow).Toggled(Red).Toggled(Blue).Toggled(Yellow);

            Assert.True(MarkedColours.None.IsEmpty);
            Assert.False(marks.IsEmpty);
            Assert.Equal(new[] { Red, Blue }, marks.Colours);
            Assert.True(marks.Contains(Red));
            Assert.False(marks.Contains(Yellow));
            Assert.Equal(MarkedColours.None.Toggled(Blue).Toggled(Red), marks);
            Assert.NotEqual(MarkedColours.None, marks);
            Assert.True(marks == MarkedColours.None.Toggled(Blue).Toggled(Red));
            Assert.False(marks != MarkedColours.None.Toggled(Blue).Toggled(Red));
            Assert.True(marks != MarkedColours.None);
            Assert.True(marks.Equals((object)MarkedColours.None.Toggled(Red).Toggled(Blue)));
            Assert.False(marks.Equals((object)MarkedColours.None));
            Assert.False(marks.Equals(Red));
            Assert.Equal(new[] { new ColourId(ColourId.MaxValue) }, MarkedColours.None.Toggled(new ColourId(ColourId.MaxValue)).Colours);
        }

        [Fact]
        public void A_cover_takes_marks_of_the_level_s_colours_and_an_open_vehicle_none()
        {
            var session = new GameSession(ShippedCatalogue.Example());

            Assert.True(session.ToggleMark(CoveredBlue, Red));
            Assert.True(session.ToggleMark(CoveredBlue, Blue));
            Assert.True(session.ToggleMark(CoveredBlue, Red));
            Assert.False(session.ToggleMark(CoveredBlue, Green));
            Assert.False(session.ToggleMark(OpenBlue, Blue));

            Assert.Equal(new[] { Blue }, session.MarksOn(CoveredBlue).Colours);
            Assert.True(session.MarksOn(CoveredRed).IsEmpty);
            Assert.True(session.MarksOn(OpenBlue).IsEmpty);
        }

        [Fact]
        public void A_cover_that_has_left_keeps_its_marks_and_takes_no_more()
        {
            var session = new GameSession(ShippedCatalogue.Example());
            Assert.True(session.ToggleMark(CoveredBlue, Blue));

            Assert.Empty(SessionTaps.TapAll(session, 0, 3));

            Assert.False(session.ToggleMark(CoveredBlue, Red));
            Assert.Equal(new[] { Blue }, session.MarksOn(CoveredBlue).Colours);
        }

        [Fact]
        public void Once_the_level_is_over_no_cover_takes_a_mark_and_no_wheel_opens()
        {
            var session = new GameSession(ShippedCatalogue.Example());

            Assert.Empty(SessionTaps.TapAll(session, 0, 3, 1, 8));

            Assert.IsType<Outcome.Failed>(session.Outcome);
            Assert.True(session.IsShownCovered(CoveredRed));
            Assert.False(session.ToggleMark(CoveredRed, Red));
            Assert.True(session.MarksOn(CoveredRed).IsEmpty);
            Assert.False(PencilWheelPicture.Of(session, CoveredRed).HasValue);
        }

        [Fact]
        public void A_covered_tile_shows_its_marks_by_their_letters_and_no_other_tile_shows_any()
        {
            var session = new GameSession(ShippedCatalogue.Example());
            Assert.True(session.ToggleMark(CoveredBlue, Blue));
            Assert.True(session.ToggleMark(CoveredBlue, Red));

            BoardPicture board = BoardPicture.Of(session);

            Assert.Equal("R B", board.Tiles.Single(tile => tile.Piece == CoveredBlue).PencilMarks);
            Assert.Equal(string.Empty, board.Tiles.Single(tile => tile.Piece == CoveredRed).PencilMarks);
            Assert.All(board.Tiles.Where(tile => tile.Face is TileFace.Open), tile => Assert.Equal(string.Empty, tile.PencilMarks));
        }

        [Theory]
        [InlineData(new byte[] { 2 }, true)]
        [InlineData(new byte[] { 1, 2 }, true)]
        [InlineData(new byte[] { 1 }, false)]
        [InlineData(new byte[0], false)]
        public void A_ghost_shows_the_tick_only_when_its_marks_held_the_colour_its_cover_lifted_on(byte[] marked, bool tick)
        {
            var session = new GameSession(ShippedCatalogue.Example());
            foreach (byte colour in marked)
            {
                Assert.True(session.ToggleMark(CoveredBlue, new ColourId(colour)));
            }

            Assert.Empty(SessionTaps.TapAll(session, 0, 3));
            BoardPicture board = BoardPicture.Of(session);

            Assert.Equal(tick, board.Ghosts.Single(ghost => ghost.Piece == CoveredBlue).MarkConfirmed);
            Assert.False(board.Ghosts.Single(ghost => ghost.Piece == OpenBlue).MarkConfirmed);
        }

        [Fact]
        public void The_wheel_offers_the_level_s_colours_in_order_with_the_cover_s_marks_and_opens_on_covers_alone()
        {
            var session = new GameSession(ShippedCatalogue.Example());
            Assert.True(session.ToggleMark(CoveredRed, Yellow));

            Assert.True(PencilWheelPicture.Of(session, CoveredRed).TryGet(out PencilWheelPicture? wheel));

            Assert.Equal(CoveredRed, wheel!.Piece);
            Assert.Equal(new[] { Red, Blue, Yellow }, wheel.Options.Select(option => option.Colour));
            Assert.Equal(new[] { "R", "B", "Y" }, wheel.Options.Select(option => option.Letter));
            Assert.Equal(new[] { Swatch.Red, Swatch.Blue, Swatch.Yellow }, wheel.Options.Select(option => option.Swatch));
            Assert.Equal(new[] { false, false, true }, wheel.Options.Select(option => option.Marked));
            Assert.True(PencilWheelPicture.Of(session, CoveredBlue).TryGet(out PencilWheelPicture? unmarked));
            Assert.All(unmarked!.Options, option => Assert.False(option.Marked));
            Assert.False(PencilWheelPicture.Of(session, OpenBlue).HasValue);
        }

        [Fact]
        public void A_cover_Insight_has_shown_is_drawn_open_without_its_marks()
        {
            var navigator = new Navigator(LevelCatalogue.Load(new DiskLevelTexts(), ShippedLevels.Form));
            navigator.Open(0);
            GameSession session = Assert.IsType<AppScreen.Playing>(navigator.Screen).Session;
            Assert.True(session.ToggleMark(CoveredBlue, Red));

            Assert.True(navigator.UseInsight(CoveredBlue));

            TilePicture tile = BoardPicture.Of(session).Tiles.Single(each => each.Piece == CoveredBlue);
            Assert.IsType<TileFace.Open>(tile.Face);
            Assert.Equal(string.Empty, tile.PencilMarks);
            Assert.Equal(new[] { Red }, session.MarksOn(CoveredBlue).Colours);
        }

        [Fact]
        public void A_tile_s_mark_letters_follow_the_colours_ids_whatever_order_they_were_marked_in()
        {
            var session = new GameSession(ShippedCatalogue.Example());
            Assert.True(session.ToggleMark(CoveredRed, Yellow));
            Assert.True(session.ToggleMark(CoveredRed, Red));
            Assert.True(session.ToggleMark(CoveredRed, Blue));

            Assert.Equal("R B Y", BoardPicture.Of(session).Tiles.Single(tile => tile.Piece == CoveredRed).PencilMarks);
        }

        [Fact]
        public void Again_plays_the_level_with_a_session_that_has_no_marks()
        {
            var navigator = new Navigator(LevelCatalogue.Load(new DiskLevelTexts(), ShippedLevels.Form));
            navigator.Open(0);
            GameSession first = Assert.IsType<AppScreen.Playing>(navigator.Screen).Session;
            Assert.True(first.ToggleMark(CoveredBlue, Blue));

            navigator.Again();

            GameSession again = Assert.IsType<AppScreen.Playing>(navigator.Screen).Session;
            Assert.NotSame(first, again);
            Assert.True(again.MarksOn(CoveredBlue).IsEmpty);
        }
    }
}
