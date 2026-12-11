using PuzzleCore;

namespace CoveredLot.Core.Drawing
{
    /// <summary>
    /// The LOT of the home screen's title plate (Covered Lot v2): Archivo Black at 125% width, 37 units, tracked -0.02 em,
    /// drawn as the three letters' outlines, so that the plate's chamfer can cut the T as the prototype's clip-path cuts it
    /// (a label's text cannot be cut by a shape). The outlines are the glyphs of the font the game ships for that face
    /// (UI/Fonts/Archivo-900-W125.ttf), in its units of 1/1000 em, y running down from the baseline; each letter stands
    /// where the browser sets it: the advance before it, the font's kerning (L-O -50, O-T -30) and the tracking.
    /// </summary>
    public static class LotWord
    {
        /// <summary>The font's units in an em.</summary>
        public const int EmUnits = 1000;

        /// <summary>The word's size, in panel units: the design's 37px.</summary>
        public const int Size = 37;

        /// <summary>The font's ascent, as its typo metrics give it (the ones it says to use), in em units.</summary>
        public const int Ascent = 878;

        /// <summary>The font's descent, as its typo metrics give it, in em units.</summary>
        public const int Descent = 210;

        private const int Tracking = -20;
        private const string LData = "M74 0V-688H321V-189H767V0Z";
        private const string OData = "M504 12Q363 12 260 -31Q157 -74 101 -153.5Q45 -233 45 -344Q45 -455 101 -535Q157 -615 260 -657.5Q363 -700 504 -700Q646 -700 748.5 -657.5Q851 -615 907 -535Q963 -455 963 -344Q963 -233 907 -153.5Q851 -74 748.5 -31Q646 12 504 12ZM504 -159Q551 -159 589 -171.5Q627 -184 654 -207.5Q681 -231 695 -263Q709 -295 709 -333V-357Q709 -395 695 -426.5Q681 -458 654 -481Q627 -504 589 -516.5Q551 -529 504 -529Q457 -529 419 -516.5Q381 -504 354 -481Q327 -458 313 -426.5Q299 -395 299 -357V-333Q299 -295 313 -263Q327 -231 354 -207.5Q381 -184 419 -171.5Q457 -159 504 -159Z";
        private const string TData = "M315 0V-499H23V-688H854V-499H562V0Z";

        /// <summary>The letters' outlines, L, O and T, each from its own origin on the baseline.</summary>
        public static ReadOnlyArray<ReadOnlyArray<PathCommand>> Letters { get; } =
            ReadOnlyArray.Of(PathData.Parse(LData), PathData.Parse(OData), PathData.Parse(TData));

        /// <summary>Each letter's advance, in em units: where the next would start, before kerning and tracking.</summary>
        public static ReadOnlyArray<int> Advances { get; } = ReadOnlyArray.Of(786, 1008, 877);

        /// <summary>Where each letter's origin stands along the baseline, in em units from the word's start.</summary>
        public static ReadOnlyArray<int> Origins { get; } =
            ReadOnlyArray.Of(0, 786 - 50 + Tracking, 786 - 50 + Tracking + 1008 - 30 + Tracking);
    }
}
