namespace CoveredLot.Core.Layout
{
    /// <summary>
    /// The four shapes of window the Q173 designs lay the screens out for (docs/design-q173/kit/kit.js), told apart by the
    /// panel's size in its own units: the panel is 800 units high once the window is wider than 9:20, so the cover screen
    /// is 360 x 808, half of the inner screen in a split 396 x 800, a tablet upright 500 x 800, the inner screen 772 x 800
    /// upright and 829 x 800 sideways, and a tablet sideways 1280 x 800.
    /// </summary>
    public enum WindowForm
    {
        /// <summary>At most 480 units wide: a phone, the cover screen, half of the inner screen in a split.</summary>
        Phone,

        /// <summary>Wider than 480 units and narrower than 4:5: a tablet upright.</summary>
        Tall,

        /// <summary>From 4:5 to 5:4, both included: the inner screen, upright or sideways.</summary>
        Square,

        /// <summary>Wider than 5:4: a tablet sideways, and the editor's batch screen of 640 x 480 pixels.</summary>
        Wide,
    }
}
