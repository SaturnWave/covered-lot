using System;
using System.Linq;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Tests.Support;
using PuzzleCore.Jam;
using Xunit;
using static CoveredLot.Core.Tests.Support.LayoutDescriptions;
using static CoveredLot.Core.Tests.Support.Units;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// Where the lot and the bays stand on the page of a duel's replay (docs/design-q198/pick/replay.css). The pinned tables are
    /// those of the design's pictures in its six windows: the room under the page's bar and over its foot, or a wide window's
    /// whole height, for a lot of eight by eight.
    /// </summary>
    public sealed class ReplayTableTests
    {
        [Theory]
        [InlineData(TicketForm.Phone, 8, 109, 344, 519, "lot (8,124,344x366), bays (8,520,344x96)")]
        [InlineData(TicketForm.Split, 8, 88, 380, 480, "lot (26,94,344x366), bays (8,468,380x96)")]
        [InlineData(TicketForm.Tall, 16, 68, 468, 518, "lot (62,74,376x398), bays (76,480,348x96)")]
        public void On_a_narrow_window_the_bays_lie_under_the_lot(TicketForm form, int x, int y, int width, int height, string expected)
        {
            ReplayTable table = ReplayTable.In(form, Room(x, y, width, height), EightByEight);

            Assert.Equal(expected, Describe(table));
            Assert.Equal(0, table.Column.Value);
        }

        [Theory]
        [InlineData(10, 68, 752, 591, "lot (54,76,560x582), bays (630,112,88x489)")]
        [InlineData(16, 68, 797, 591, "lot (83,76,560x582), bays (659,112,88x489)")]
        public void On_a_square_window_they_stand_beside_it_the_two_in_the_middle(int x, int y, int width, int height, string expected)
        {
            ReplayTable table = ReplayTable.In(TicketForm.Square, Room(x, y, width, height), EightByEight);

            Assert.Equal(expected, Describe(table));
            Assert.Equal(0, table.Column.Value);
        }

        [Fact]
        public void On_a_wide_window_the_lot_takes_the_full_height_and_the_column_the_rest_of_the_width()
        {
            ReplayTable table = ReplayTable.In(TicketForm.Wide, Room(22, 10, 1236, 734), EightByEight);

            Assert.Equal("lot (430,10,712x734), bays (1158,46,100x640)", Describe(table));
            Assert.Equal(386, table.Column.Value);
        }

        /// <summary>A low wide window: the lot is as large as its height allows, and the column at least as wide as its print needs.</summary>
        [Fact]
        public void The_column_of_a_wide_window_never_falls_under_380()
        {
            foreach (int width in new[] { 900, 1000, 1100, 1200, 1300 })
            {
                ReplayTable table = ReplayTable.In(TicketForm.Wide, Room(22, 10, width, 700), EightByEight);

                Assert.True(table.Column.Value >= 380, Number(width) + ": the column has " + Number(table.Column.Value));
                Assert.Equal(22 + width, table.Bays.X.Value + table.Bays.Size.Width.Value);
            }
        }

        /// <summary>However little is left, the lot keeps clear of the bar and of the bays, and nothing runs over the room's foot.</summary>
        [Theory]
        [InlineData(TicketForm.Phone, 344)]
        [InlineData(TicketForm.Split, 380)]
        [InlineData(TicketForm.Tall, 468)]
        public void At_least_6_units_stay_free_over_the_lot_and_under_it(TicketForm form, int width)
        {
            for (int height = 300; height <= 700; height++)
            {
                ReplayTable table = ReplayTable.In(form, Room(8, 100, width, height), EightByEight);
                int under = table.Lot.Y.Value + table.Lot.Size.Height.Value;

                Assert.True(table.Lot.Y.Value >= 106, Number(height) + ": the lot begins at " + Number(table.Lot.Y.Value));
                Assert.True(table.Bays.Y.Value >= under + 6, Number(height) + ": the bays begin at " + Number(table.Bays.Y.Value) + ", the lot ends at " + Number(under));
                Assert.True(table.Bays.Y.Value + 96 <= 100 + height, Number(height) + ": the bays run over the foot");
            }
        }

        /// <summary>Before its first layout a page can have next to no room: the table is then too large for it, and nothing throws.</summary>
        [Theory]
        [InlineData(TicketForm.Phone)]
        [InlineData(TicketForm.Split)]
        [InlineData(TicketForm.Tall)]
        [InlineData(TicketForm.Square)]
        [InlineData(TicketForm.Wide)]
        public void A_room_of_a_few_units_is_no_fault(TicketForm form)
        {
            ReplayTable table = ReplayTable.In(form, Room(0, 0, 10, 10), EightByEight);

            Assert.False(LotGeometry.Fit(new PanelRect(Across(0), Down(0), new PanelSize(Across(10), Down(10))), EightByEight, LotStage.Replay).HasValue);
            Assert.True(table.Lot.Size.Width.Value > 0, "The lot has no width.");
        }

        [Fact]
        public void A_form_that_is_none_is_refused() =>
            Assert.Throws<ArgumentOutOfRangeException>(() => ReplayTable.In((TicketForm)99, Room(0, 0, 344, 519), EightByEight));

        private static LotSize EightByEight => LotsOfEverySize.Sizes().Single(size => size.Width == 8 && size.Height == 8);

        private static PanelRect Room(int x, int y, int width, int height) => new(Across(x), Down(y), new PanelSize(Across(width), Down(height)));

        private static string Describe(ReplayTable table) => "lot " + Rect(table.Lot) + ", bays " + Rect(table.Bays);
    }
}
