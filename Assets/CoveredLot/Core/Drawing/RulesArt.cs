using PuzzleCore;

namespace CoveredLot.Core.Drawing
{
    /// <summary>
    /// The path data of the rules screen's picture (Covered Lot v2: the 328 x 116 SVG over the rules): the slab's painted
    /// lines, the dotted lane above the blue piece, the tarp's two folds, the pillar's hazard stripes and the green token's
    /// diamond. Its rectangles and polygons are numbers the Client draws as they stand.
    /// </summary>
    public static class RulesArt
    {
        public static ReadOnlyArray<PathCommand> SlabLines { get; } = PathData.Parse("M82 0V102M164 0V102M246 0V102M0 51H328");

        public static ReadOnlyArray<PathCommand> Lane { get; } = PathData.Parse("M46 14V2");

        public static ReadOnlyArray<PathCommand> Folds { get; } = PathData.Parse("M124 38Q136 32 148 42M124 58Q134 64 148 54");

        public static ReadOnlyArray<PathCommand> Hazard { get; } = PathData.Parse("M193 65l-3 7M199 65l-6 7h4l6-7M207 65l-6 7h4l6-7M215 65l-6 7h4l5-6");

        public static ReadOnlyArray<PathCommand> Diamond { get; } = PathData.Parse("M281 45.5L287.5 52L281 58.5L274.5 52Z");
    }
}
