using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Tags;
using CoveredLot.Core.Tests.Support;
using PuzzleCore;
using PuzzleCore.Jam;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// Which tag of a lot the next card explains (TagDesk): the first of a kind the player does not know, a counting one with a
    /// piece to count where the lot has one, and none of a kind whose card they have read, on this start of the game or an
    /// earlier one.
    /// </summary>
    public sealed class TagDeskTests
    {
        private readonly MemoryTagBooks _books = new();

        [Fact]
        public void The_first_tag_of_each_kind_is_new_on_the_form_s_levels_and_no_other()
        {
            var desk = new TagDesk(_books);
            var met = new List<(int Level, LotClue Tag)>();
            foreach ((CatalogueEntry entry, int index) in ShippedCatalogue.Entries(TestForm.A).Select((entry, index) => (entry, index)).Skip(1))
            {
                while (desk.NewOn(entry.Level).TryGet(out LotClue? tag))
                {
                    met.Add((index, tag));
                    desk.Explained(TagKinds.Of(tag));
                }
            }

            Assert.Equal(new[] { 10, 16, 20, 30 }, met.Select(first => first.Level));
            Assert.Equal(TagKinds.All, met.Select(first => TagKinds.Of(first.Tag)));
            Assert.Equal(1, Assert.IsType<LotClue.Touch>(met[3].Tag).Count);
        }

        [Fact]
        public void A_counting_tag_with_a_piece_to_count_comes_before_the_lot_s_earlier_ones_that_count_none()
        {
            LotLevel both = LevelWith(Touch(count: 0, colour: 1), Touch(count: 2, colour: 3));
            LotLevel noneAlone = LevelWith(Touch(count: 0, colour: 1));
            var desk = new TagDesk(_books);

            Assert.Equal(Option.Some<LotClue>(Touch(count: 2, colour: 3)), desk.NewOn(both));
            Assert.Equal(Option.Some<LotClue>(Touch(count: 0, colour: 1)), desk.NewOn(noneAlone));
        }

        [Fact]
        public void A_count_the_card_s_lot_has_no_room_for_leaves_the_kind_to_a_later_lot()
        {
            LotLevel six = LevelWith(Touch(count: 6, colour: 3));
            LotLevel sixAndNot = LevelWith(Touch(count: 6, colour: 3), new LotClue.Not(Tagged, new ColourId(1)));
            LotLevel five = LevelWith(Touch(count: 5, colour: 3));
            var desk = new TagDesk(_books);

            Assert.False(desk.NewOn(six).HasValue);
            Assert.IsType<LotClue.Not>(desk.NewOn(sixAndNot).Or(Touch(count: 6, colour: 3)));
            Assert.True(desk.NewOn(five).HasValue);
        }

        [Fact]
        public void A_card_read_is_kept_at_once_and_holds_for_the_next_start()
        {
            LotLevel level = LevelWith(new LotClue.Not(Tagged, new ColourId(1)));
            var desk = new TagDesk(_books);

            desk.Explained(TagKind.NotAColour);
            desk.Explained(TagKind.NotAColour);

            Assert.False(desk.NewOn(level).HasValue);
            Assert.False(new TagDesk(_books).NewOn(level).HasValue);
            Assert.Equal(new[] { TagKind.NotAColour }, Assert.Single(_books.Written).Explained);
        }

        /// <summary>The covered piece of <see cref="LevelWith"/>.</summary>
        private static PieceId Tagged => new(0);

        private static LotClue.Touch Touch(byte count, byte colour) => new(Tagged, new ColourId(colour), count);

        /// <summary>A lot with a covered piece and two more, and these tags on it; whether they are true is nothing to the desk.</summary>
        private static LotLevel LevelWith(params LotClue[] tags)
        {
            VehicleSpec Piece(int row, bool isCovered) => new(new ColourId(2), row * 5, VehicleLength.Two, Facing.East, isCovered);
            var definition = new LotDefinition(
                5, 5, 4, ReadOnlyArray.Empty<int>(), ReadOnlyArray.Of(Piece(row: 0, isCovered: true), Piece(row: 1, isCovered: false), Piece(row: 2, isCovered: false)), ReadOnlyArray.CopyOf(tags));

            return Assert.IsType<LoadResult.Loaded>(LotLoader.Load(definition)).Level;
        }
    }
}
