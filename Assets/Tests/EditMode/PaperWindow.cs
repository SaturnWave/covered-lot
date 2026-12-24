using System.Linq;
using CoveredLot.Core.Layout;
using NUnit.Framework;
using UnityEngine;

namespace CoveredLot.Tests.EditMode
{
    /// <summary>Where a window's fold runs.</summary>
    public enum Fold
    {
        None,
        Down,
        Across,
    }

    /// <summary>
    /// A window the picked design was drawn in (Q199), in units: its size, what the display takes at its top and its foot,
    /// how many pixels a unit has and where it folds.
    /// </summary>
    public sealed class PaperWindow
    {
        /// <summary>Half the band around a fold that nothing to press may touch.</summary>
        private const float FoldBand = 12f;

        /// <summary>How far past an edge a rectangle may lie: layouts round to whole pixels.</summary>
        private const float Rounding = 0.5f;

        public static readonly PaperWindow Phone = new("phone", 360, 808, top: 51, bottom: 0, pixelsPerUnit: 3f, Fold.None);

        /// <summary>The Fold's inner screen held sideways: its fold runs across the window's middle.</summary>
        public static readonly PaperWindow InnerSide = new("inner-side", 829, 800, top: 0, bottom: 52, pixelsPerUnit: 2.595f, Fold.Across);

        public static readonly PaperWindow TabletSide = new("tablet-side", 1280, 800, top: 0, bottom: 40, pixelsPerUnit: 1.5f, Fold.None);

        /// <summary>Every window of the design.</summary>
        public static readonly PaperWindow[] All =
        {
            Phone,
            new("split", 396, 800, top: 24, bottom: 52, pixelsPerUnit: 2.69f, Fold.None),
            new("tablet-up", 500, 800, top: 0, bottom: 40, pixelsPerUnit: 2.4f, Fold.None),
            new("inner-up", 772, 800, top: 0, bottom: 52, pixelsPerUnit: 2.69f, Fold.Down),
            InnerSide,
            TabletSide,
        };

        /// <summary>
        /// Three displays it was not drawn on, in the units the game has there (<see cref="PanelScale"/>): an older foldable's
        /// inner screen held upright and a 4:3 tablet held sideways, both narrower for their height than the drawn ones, and a
        /// 16:10 tablet whose bars take more.
        /// </summary>
        public static readonly PaperWindow[] Others =
        {
            OnADisplay("narrow-inner", 1812, 2176, top: 65, bottom: 131, Fold.Down),
            OnADisplay("tablet-4-3", 2048, 1536, top: 46, bottom: 92, Fold.None),
            OnADisplay("tablet-with-bars", 1920, 1200, top: 36, bottom: 90, Fold.None),
        };

        /// <summary>The design's windows and the others.</summary>
        public static readonly PaperWindow[] Every = All.Concat(Others).ToArray();

        /// <summary>A usual phone held upright, 1080 x 2400 pixels, between a deep cut-out and the bar with three buttons: the least height a page has.</summary>
        public static readonly PaperWindow PhoneBetweenBars = new("phone-between-bars", 360, 800, top: 51, bottom: 48, pixelsPerUnit: 3f, Fold.None);

        private readonly string _name;
        private readonly int _width;
        private readonly int _height;
        private readonly int _top;
        private readonly int _bottom;
        private readonly Fold _fold;

        private PaperWindow(string name, int width, int height, int top, int bottom, float pixelsPerUnit, Fold fold)
        {
            _name = name;
            _width = width;
            _height = height;
            _top = top;
            _bottom = bottom;
            _fold = fold;
            PixelsPerUnit = pixelsPerUnit;
        }

        public Vector2 Size => new(_width, _height);

        public float PixelsPerUnit { get; }

        /// <summary>The form the game gives this window.</summary>
        public WindowShape Shape => WindowShape.Of(new PanelSize(new HorizontalPanelUnits(_width), new VerticalPanelUnits(_height)));

        /// <summary>A window of so many pixels, of which the display's bars take these.</summary>
        private static PaperWindow OnADisplay(string name, int width, int height, int top, int bottom, Fold fold)
        {
            var size = new PixelSize(new HorizontalPixels(width), new VerticalPixels(height));
            var clear = new PixelSize(size.Width, new VerticalPixels(height - top - bottom));
            var safeArea = new PixelRect(new HorizontalPixels(0), new VerticalPixels(bottom), clear);
            PanelScale scale = PanelScale.For(size, safeArea);
            PanelSize panel = scale.PanelOf(size);
            SafeInsets insets = scale.InsetsOf(size, safeArea);

            return new PaperWindow(name, panel.Width.Value, panel.Height.Value, insets.Top.Value, insets.Bottom.Value, (float)scale.Pixels / scale.Units, fold);
        }

        /// <summary>The same window on a display with so many pixels to a unit.</summary>
        public PaperWindow At(float pixelsPerUnit) => new(_name, _width, _height, _top, _bottom, pixelsPerUnit, _fold);

        /// <summary>What the display takes at the window's edges, as the game works it out.</summary>
        public SafeInsets Insets => SafeInsets.ToPanel(
            new PixelSize(new HorizontalPixels(_width), new VerticalPixels(_height)),
            new PixelRect(new HorizontalPixels(0), new VerticalPixels(_bottom), new PixelSize(new HorizontalPixels(_width), new VerticalPixels(_height - _top - _bottom))),
            new PanelSize(new HorizontalPanelUnits(_width), new VerticalPanelUnits(_height)));

        /// <summary>Whether this lies whole in the window.</summary>
        public bool Holds(Rect bound) =>
            bound.xMin >= -Rounding && bound.xMax <= _width + Rounding && bound.yMin >= -Rounding && bound.yMax <= _height + Rounding;

        /// <summary>Whether this fills the window.</summary>
        public bool IsFilledBy(Rect bound) => Holds(bound) && bound.width >= _width - Rounding && bound.height >= _height - Rounding;

        /// <summary>Whether this lies whole in what the display leaves of the window.</summary>
        public bool HoldsClear(Rect bound) => Holds(bound) && bound.yMin >= _top - Rounding && bound.yMax <= _height - _bottom + Rounding;

        /// <summary>Whether this lies between the window's sides, as what scrolls past its foot does.</summary>
        public bool HoldsAcross(Rect bound) => bound.xMin >= -Rounding && bound.xMax <= _width + Rounding;

        /// <summary>Whether this touches the band around the window's fold; what the design lays along the band's edge does not.</summary>
        public bool FoldsThrough(Rect bound)
        {
            const float band = FoldBand - Rounding;
            Vector2 middle = Size / 2f;
            return _fold switch
            {
                Fold.None => false,
                Fold.Down => bound.xMax > middle.x - band && bound.xMin < middle.x + band,
                Fold.Across => bound.yMax > middle.y - band && bound.yMin < middle.y + band,
                _ => throw new AssertionException("No such fold: " + _fold),
            };
        }

        public override string ToString() => _name;
    }
}
