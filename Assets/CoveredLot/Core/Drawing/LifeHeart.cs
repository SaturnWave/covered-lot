using PuzzleCore;

namespace CoveredLot.Core.Drawing
{
    /// <summary>
    /// The outline of the heart that stands for a life (docs/design-q198/pick/home.html, "strip"), on the icons' square of 24
    /// units: <see cref="Icon.Heart"/> in lines and curves alone, which can be cut into points. It begins on the way up from
    /// the tip, where the first of its twelve dashes begins, so that the tip and the cleft are each the middle of a dash.
    /// </summary>
    public static class LifeHeart
    {
        private const string Data = "M14.48 18.52L19 14C20.49 12.54 22 10.79 22 8.5C22 5.4624 19.5376 3 16.5 3C14.74 3 13.5 3.5 12 5"
            + "C10.5 3.5 9.26 3 7.5 3C4.4624 3 2 5.4624 2 8.5C2 10.8 3.5 12.55 5 14L12 21Z";

        public static ReadOnlyArray<PathCommand> Path { get; } = PathData.Parse(Data);
    }
}
