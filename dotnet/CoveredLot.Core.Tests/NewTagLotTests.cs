using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Pictures;
using PuzzleCore;
using PuzzleCore.Jam;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The small lot on the card for a new kind of tag (NewTagLot): in every colour and with every count that a card can have,
    /// what stands on it is what the tag says of the covered piece, and what the tag speaks of stands in the light.
    /// </summary>
    public sealed class NewTagLotTests
    {
        private static readonly PieceId Tagged = new(0);

        private static readonly ColourId[] Colours = Enumerable.Range(1, 6).Select(id => new ColourId((byte)id)).ToArray();

        /// <summary>Every tag a card can explain.</summary>
        private static readonly LotClue[] Tags = Colours.Select(colour => (LotClue)new LotClue.Not(Tagged, colour))
            .Append(new LotClue.Ahead(Tagged, AheadRelation.Same))
            .Append(new LotClue.Ahead(Tagged, AheadRelation.Differs))
            .Concat(Colours.SelectMany(colour => Enumerable.Range(0, 6).Select(count => new LotClue.Touch(Tagged, colour, (byte)count))))
            .ToArray();

        [Fact]
        public void Every_piece_lies_on_the_lot_and_on_no_other()
        {
            Assert.All(Tags, tag =>
            {
                NewTagLot lot = NewTagLot.Of(tag);
                (int Row, int Column)[] cells = lot.Pieces.SelectMany(CellsOf).Concat(CellsOf(lot.Cover)).ToArray();

                Assert.All(cells, cell => Assert.True(cell.Row >= 0 && cell.Row < lot.Down && cell.Column >= 0 && cell.Column < lot.Across, tag + ": " + cell));
                Assert.Equal(cells.Length, cells.Distinct().Count());
            });
        }

        [Fact]
        public void The_farther_rows_come_first_so_that_a_nearer_piece_covers_a_farther_one_s_side()
        {
            Assert.All(Tags, tag => Assert.Equal(NewTagLot.Of(tag).Pieces.Select(piece => piece.Row).Order(), NewTagLot.Of(tag).Pieces.Select(piece => piece.Row)));
        }

        [Fact]
        public void For_a_colour_it_has_not_two_other_colours_are_lit_and_that_one_is_dark()
        {
            Assert.All(Colours, colour =>
            {
                NewTagLot lot = NewTagLot.Of(new LotClue.Not(Tagged, colour));

                Assert.Equal(Palette.SwatchOf(colour), Assert.Single(lot.Pieces, piece => !piece.IsLit).Colour);
                Assert.Equal(2, lot.Pieces.Where(piece => piece.IsLit).Select(piece => piece.Colour).Where(lit => lit != Palette.SwatchOf(colour)).Distinct().Count());
                Assert.False(lot.Link.HasValue);
                Assert.False(lot.Cover.Nose.HasValue);
            });
        }

        [Theory]
        [InlineData(AheadRelation.Same)]
        [InlineData(AheadRelation.Differs)]
        public void For_the_piece_ahead_that_one_alone_is_lit_and_the_link_ends_at_it(AheadRelation relation)
        {
            NewTagLot lot = NewTagLot.Of(new LotClue.Ahead(Tagged, relation));
            NewTagLink link = lot.Link.TryGet(out NewTagLink? found) ? found : throw new InvalidOperationException("There is no link.");
            NewTagPiece ahead = Assert.Single(lot.Pieces, piece => piece.IsLit);

            Assert.Contains((lot.Cover.Row, link.Column), CellsOf(ahead));
            Assert.Equal(relation == AheadRelation.Same, link.IsSame);
            Assert.DoesNotContain(lot.Pieces.SelectMany(CellsOf), cell => cell.Row == lot.Cover.Row && cell.Column >= lot.Cover.Column + NewTagCover.Length && cell.Column < link.Column);
        }

        [Fact]
        public void A_tag_that_says_the_same_colour_shows_it_at_the_nose_and_one_that_says_another_gives_nothing_away()
        {
            NewTagLot same = NewTagLot.Of(new LotClue.Ahead(Tagged, AheadRelation.Same));
            NewTagLot another = NewTagLot.Of(new LotClue.Ahead(Tagged, AheadRelation.Differs));

            Assert.Equal(Option.Some(Assert.Single(same.Pieces, piece => piece.IsLit).Colour), same.Cover.Nose);
            Assert.False(another.Cover.Nose.HasValue);
        }

        [Fact]
        public void For_a_count_as_many_pieces_of_the_colour_touch_the_covered_one_and_those_are_lit()
        {
            Assert.All(Tags.OfType<LotClue.Touch>(), touch =>
            {
                NewTagLot lot = NewTagLot.Of(touch);
                Swatch colour = Palette.SwatchOf(touch.Colour);
                NewTagPiece[] touching = lot.Pieces.Where(piece => Touches(piece, lot.Cover)).ToArray();

                Assert.Equal(touch.Count, touching.Count(piece => piece.Colour == colour));
                Assert.All(touching, piece => Assert.Equal(piece.Colour == colour, piece.IsLit));
                Assert.Contains(touching, piece => piece.Colour != colour);
                NewTagPiece apart = Assert.Single(lot.Pieces, piece => !Touches(piece, lot.Cover));
                Assert.Equal((colour, touch.Count == 0), (apart.Colour, apart.IsLit));
                Assert.False(lot.Cover.Nose.HasValue);
            });
        }

        [Fact]
        public void It_has_room_for_every_tag_but_one_that_counts_more_than_five()
        {
            Assert.All(Tags, tag => Assert.True(NewTagLot.HasRoomFor(tag)));
            Assert.False(NewTagLot.HasRoomFor(new LotClue.Touch(Tagged, Colours[0], 6)));
        }

        private static bool Touches(NewTagPiece piece, NewTagCover cover) =>
            CellsOf(piece).Any(cell => CellsOf(cover).Any(own => Math.Abs(cell.Row - own.Row) + Math.Abs(cell.Column - own.Column) == 1));

        private static IEnumerable<(int Row, int Column)> CellsOf(NewTagPiece piece)
        {
            bool liesAcross = piece.Facing is Facing.East or Facing.West;

            return new[] { (piece.Row, piece.Column), liesAcross ? (piece.Row, piece.Column + 1) : (piece.Row + 1, piece.Column) };
        }

        private static IEnumerable<(int Row, int Column)> CellsOf(NewTagCover cover) =>
            Enumerable.Range(cover.Column, NewTagCover.Length).Select(column => (cover.Row, column));
    }
}
