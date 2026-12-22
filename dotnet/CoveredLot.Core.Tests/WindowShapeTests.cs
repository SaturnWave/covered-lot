using CoveredLot.Core.Layout;
using Xunit;
using static CoveredLot.Core.Tests.Support.Units;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The windows' forms and the layouts they call for (Q174), at the sizes the Q173 designs were drawn at
    /// (docs/design-q173/README.md) and at the edges between the forms, where the kit compares the width with 480 units and
    /// the width to the height with 0.8 and 1.25: a phone up to 480 wide, a tall window under 4:5, a square one from 4:5 to
    /// 5:4 and a wide one beyond. The panel is 800 units high once a window is wider than 9:20.
    /// </summary>
    public sealed class WindowShapeTests
    {
        [Theory]
        [InlineData(360, 808, WindowForm.Phone, WindowOrientation.Upright, ScreenLayout.Column)]
        [InlineData(396, 800, WindowForm.Phone, WindowOrientation.Upright, ScreenLayout.Column)]
        [InlineData(500, 800, WindowForm.Tall, WindowOrientation.Upright, ScreenLayout.Column)]
        [InlineData(772, 800, WindowForm.Square, WindowOrientation.Upright, ScreenLayout.Square)]
        [InlineData(800, 800, WindowForm.Square, WindowOrientation.Sideways, ScreenLayout.Square)]
        [InlineData(829, 800, WindowForm.Square, WindowOrientation.Sideways, ScreenLayout.Square)]
        [InlineData(1067, 800, WindowForm.Wide, WindowOrientation.Sideways, ScreenLayout.Wide)]
        [InlineData(1280, 800, WindowForm.Wide, WindowOrientation.Sideways, ScreenLayout.Wide)]
        public void The_designs_window_sizes_have_their_forms_and_layouts(
            int width, int height, WindowForm form, WindowOrientation orientation, ScreenLayout layout)
        {
            WindowShape shape = WindowShape.Of(new PanelSize(Across(width), Down(height)));

            Assert.Equal(form, shape.Form);
            Assert.Equal(orientation, shape.Orientation);
            Assert.Equal(layout, shape.Layout);
        }

        [Theory]
        [InlineData(480, WindowForm.Phone)]
        [InlineData(481, WindowForm.Tall)]
        [InlineData(639, WindowForm.Tall)]
        [InlineData(640, WindowForm.Square)]
        [InlineData(1000, WindowForm.Square)]
        [InlineData(1001, WindowForm.Wide)]
        public void At_800_units_high_the_forms_change_past_480_units_at_4_to_5_and_past_5_to_4(int width, WindowForm form)
        {
            Assert.Equal(form, WindowShape.Of(new PanelSize(Across(width), Down(800))).Form);
        }

        /// <summary>The fold runs down the middle of the inner screen held upright, a square window upright, and of no other window.</summary>
        [Theory]
        [InlineData(772, 800, true)]
        [InlineData(640, 700, true)]
        [InlineData(800, 800, false)]
        [InlineData(829, 800, false)]
        [InlineData(360, 808, false)]
        [InlineData(500, 800, false)]
        [InlineData(1280, 800, false)]
        public void Only_a_square_window_held_upright_may_have_a_fold_down_its_middle(int width, int height, bool folds)
        {
            Assert.Equal(folds, WindowShape.Of(new PanelSize(Across(width), Down(height))).FoldsDownTheMiddle);
        }

        /// <summary>The fold runs across the middle of the inner screen held sideways, a square window sideways, and of no other window (Q199).</summary>
        [Theory]
        [InlineData(829, 800, true)]
        [InlineData(800, 800, true)]
        [InlineData(772, 800, false)]
        [InlineData(360, 808, false)]
        [InlineData(500, 800, false)]
        [InlineData(1280, 800, false)]
        public void Only_a_square_window_held_sideways_may_have_a_fold_across_its_middle(int width, int height, bool folds)
        {
            Assert.Equal(folds, WindowShape.Of(new PanelSize(Across(width), Down(height))).FoldsAcrossTheMiddle);
        }

        /// <summary>The picked design's six windows, the edge at 380 units between a phone's two tickets, and the widest phone (Q199).</summary>
        [Theory]
        [InlineData(360, 808, TicketForm.Phone)]
        [InlineData(379, 800, TicketForm.Phone)]
        [InlineData(380, 800, TicketForm.Split)]
        [InlineData(396, 800, TicketForm.Split)]
        [InlineData(480, 800, TicketForm.Split)]
        [InlineData(500, 800, TicketForm.Tall)]
        [InlineData(772, 800, TicketForm.Square)]
        [InlineData(829, 800, TicketForm.Square)]
        [InlineData(1280, 800, TicketForm.Wide)]
        public void Each_window_has_its_size_of_the_paper_tickets(int width, int height, TicketForm ticket)
        {
            Assert.Equal(ticket, WindowShape.Of(new PanelSize(Across(width), Down(height))).Ticket);
        }

        [Fact]
        public void Two_phone_windows_with_tickets_of_two_sizes_do_not_match()
        {
            WindowShape split = WindowShape.Of(new PanelSize(Across(396), Down(800)));

            Assert.False(WindowShape.PhoneUpright.Matches(split));
            Assert.True(WindowShape.PhoneUpright.Matches(WindowShape.Of(new PanelSize(Across(360), Down(808)))));
        }

        [Fact]
        public void Shapes_match_when_their_forms_and_orientations_do()
        {
            WindowShape upright = WindowShape.Of(new PanelSize(Across(772), Down(800)));

            Assert.True(upright.Matches(WindowShape.Of(new PanelSize(Across(780), Down(800)))));
            Assert.False(upright.Matches(WindowShape.Of(new PanelSize(Across(829), Down(800)))));
            Assert.False(upright.Matches(WindowShape.Of(new PanelSize(Across(360), Down(808)))));
        }
    }
}
