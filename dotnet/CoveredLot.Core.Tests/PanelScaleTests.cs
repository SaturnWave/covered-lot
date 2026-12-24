using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Layout;
using Xunit;
using static CoveredLot.Core.Tests.Support.Units;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The units the screens' panel has in a window (Q199), from the window's pixels and what the display's bars leave of
    /// them: the windows the design was drawn in have the size they were drawn at; a narrower one of a drawn window's shape
    /// has that one's width, and one whose bars take more has its room; and a phone's are 360 across, as they always were.
    /// </summary>
    public sealed class PanelScaleTests
    {
        /// <summary>The display's bars, at the window's top and foot, in pixels: none, a tablet's, a foldable's in a split, and as many as no display has.</summary>
        private static readonly (int Top, int Bottom)[] Bars = { (0, 0), (36, 90), (65, 140), (120, 260) };

        /// <summary>The Pixel 9 Pro Fold's cover screen, a split half of its inner screen, that screen upright and sideways, and a tablet's both ways.</summary>
        [Theory]
        [InlineData(1080, 2424, 153, 0, 360, 808)]
        [InlineData(1065, 2152, 65, 140, 396, 800)]
        [InlineData(2076, 2152, 0, 140, 772, 800)]
        [InlineData(2152, 2076, 0, 135, 829, 800)]
        [InlineData(1600, 2560, 0, 128, 500, 800)]
        [InlineData(2560, 1600, 0, 80, 1280, 800)]
        public void The_windows_of_the_design_have_the_size_they_were_drawn_at(int width, int height, int top, int bottom, int across, int down)
        {
            AssertPanel(width, height, top, bottom, across, down);
        }

        /// <summary>
        /// An older foldable's inner screen, a 4:3 tablet sideways, one of 16:10 with taller bars, a square window, phones of
        /// 20:9 and 18.5:9, and half of a phone, one over the other.
        /// </summary>
        [Theory]
        [InlineData(1812, 2176, 65, 131, 772, 927)]
        [InlineData(2048, 1536, 46, 92, 1280, 960)]
        [InlineData(1920, 1200, 36, 90, 1358, 849)]
        [InlineData(2076, 2076, 0, 136, 829, 829)]
        [InlineData(1080, 2400, 0, 0, 360, 800)]
        [InlineData(1080, 2220, 0, 0, 396, 814)]
        [InlineData(1080, 1200, 0, 0, 772, 857)]
        public void Any_other_window_has_at_least_the_room_that_its_shape_was_drawn_with(int width, int height, int top, int bottom, int across, int down)
        {
            AssertPanel(width, height, top, bottom, across, down);
        }

        /// <summary>
        /// Whatever its size and its bars, and also where it lies on the border between two shapes, a window holds the phone, and
        /// has the room of the shape that its panel then has.
        /// </summary>
        [Fact]
        public void Every_window_holds_the_phone_and_has_its_shape_s_room()
        {
            string[] cramped = Windows().Where(window => !HoldsItsShape(window.Size, window.SafeArea)).Select(window => NameOf(window.Size, window.SafeArea)).ToArray();

            Assert.Empty(cramped);
        }

        [Fact]
        public void The_insets_are_counted_in_the_window_s_own_units()
        {
            (PixelSize size, PixelRect safeArea) = Window(2048, 1536, top: 46, bottom: 92);

            SafeInsets insets = PanelScale.For(size, safeArea).InsetsOf(size, safeArea);

            Assert.Equal((29, 58), (insets.Top.Value, insets.Bottom.Value));
        }

        /// <summary>A window has no pixels before it shows, and a display may not have said yet what its bars take.</summary>
        [Fact]
        public void Without_pixels_a_unit_is_one_and_without_a_safe_area_the_window_is_all_clear()
        {
            PixelSize none = Pixels(0, 0);
            PixelSize tablet = Pixels(2560, 1600);
            var nothing = new PixelRect(PixelsAcross(0), PixelsUp(0), none);

            PanelScale ofNone = PanelScale.For(none, nothing);
            PanelSize ofTheTablet = PanelScale.For(tablet, nothing).PanelOf(tablet);

            Assert.Equal((1, 1), (ofNone.Pixels, ofNone.Units));
            Assert.Equal((1280, 800), (ofTheTablet.Width.Value, ofTheTablet.Height.Value));
        }

        private static void AssertPanel(int width, int height, int top, int bottom, int across, int down)
        {
            (PixelSize size, PixelRect safeArea) = Window(width, height, top, bottom);

            PanelSize panel = PanelScale.For(size, safeArea).PanelOf(size);

            Assert.Equal((across, down), (panel.Width.Value, panel.Height.Value));
        }

        /// <summary>Windows of every proportion from a phone's to one twice as wide as high, and those on the borders between two shapes, with each display's bars.</summary>
        private static IEnumerable<(PixelSize Size, PixelRect SafeArea)> Windows()
        {
            IEnumerable<(int Width, int Height)> sizes =
                from height in new[] { 1080, 1599, 1600, 1601, 2076, 2425 }
                from percent in Enumerable.Range(45, 156)
                from beside in new[] { -1, 0, 1 }
                select ((height * percent / 100) + beside, height);

            return from size in sizes
                   from bar in Bars
                   select Window(size.Width, size.Height, bar.Top, bar.Bottom);
        }

        private static bool HoldsItsShape(PixelSize size, PixelRect safeArea)
        {
            PanelScale scale = PanelScale.For(size, safeArea);
            WindowShape shape = WindowShape.Of(scale.PanelOf(size));
            bool HasAcross(PixelSize of, int units) => (long)of.Width.Value * scale.Units >= (long)units * scale.Pixels;
            bool HasDown(PixelSize of, int units) => (long)of.Height.Value * scale.Units >= (long)units * scale.Pixels;

            bool hasItsRoom = (shape.Form, shape.Orientation) switch
            {
                (WindowForm.Phone, _) => HasAcross(size, shape.Ticket == TicketForm.Split ? 396 : 360),
                (WindowForm.Tall, _) => HasAcross(size, 500),
                (WindowForm.Square, WindowOrientation.Upright) => HasAcross(safeArea.Size, 772) && HasDown(safeArea.Size, 748),
                (WindowForm.Square, _) => HasAcross(safeArea.Size, 829) && HasDown(safeArea.Size, 748),
                _ => HasAcross(safeArea.Size, 1280) && HasDown(safeArea.Size, 760),
            };

            return hasItsRoom && HasAcross(size, 360) && HasDown(size, 800);
        }

        private static (PixelSize Size, PixelRect SafeArea) Window(int width, int height, int top, int bottom) =>
            (Pixels(width, height), new PixelRect(PixelsAcross(0), PixelsUp(bottom), Pixels(width, height - top - bottom)));

        private static PixelSize Pixels(int width, int height) => new(PixelsAcross(width), PixelsUp(height));

        private static string NameOf(PixelSize size, PixelRect safeArea) =>
            string.Join(" ", size.Width.Value, size.Height.Value, safeArea.Y.Value, safeArea.Size.Height.Value);
    }
}
