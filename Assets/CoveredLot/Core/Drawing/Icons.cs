using System;
using PuzzleCore;

namespace CoveredLot.Core.Drawing
{
    /// <summary>The icons the design's buttons and stars use (Covered Lot v2), each drawn on a 24-unit square.</summary>
    public enum Icon
    {
        Home,
        Help,
        Restart,
        Eye,
        Pencil,
        Back,
        Next,
        Play,
        Check,
        Star,

        /// <summary>The home's SETTINGS plate in design A's bar (Q174): Lucide's settings-2, two sliders.</summary>
        Settings,

        /// <summary>The owner's LEVELS plate on the home's bar (Q179), as design C's bar has it: the level list's grid, four rounded squares.</summary>
        Levels,

        /// <summary>A level the home's strip shows locked, in its stars' place (Q181): Lucide's lock.</summary>
        Lock,
    }

    /// <summary>
    /// The outlines of the design's icons, as the prototype's inline SVG gives them on a 24-unit square: Lucide's house,
    /// circle-help's mark, rotate-ccw, eye, pencil, arrow-left, arrow-right, play, check, settings-2 and lock, the design's
    /// own star, and the levels grid of the Q173 versions' kit. Each of Lucide's separate paths starts with an absolute move
    /// here, as a relative one would count from the path before it, a circle is two arcs, a rounded square is four sides
    /// and four corner arcs, closed, and the eye's outline, which ends where it starts, is closed: left open, its
    /// two round ends overlap there, which shows as a brighter dot where Unity fades the icon (Insight with none left). The
    /// Client strokes or fills them at the widths the design sets at each place.
    /// </summary>
    public static class Icons
    {
        /// <summary>The side of the square every icon is drawn on.</summary>
        public const int Side = 24;

        private const string HomeData = "M15 21v-8a1 1 0 0 0-1-1h-4a1 1 0 0 0-1 1v8 M3 10a2 2 0 0 1 .709-1.528l7-5.999a2 2 0 0 1 2.582 0l7 5.999A2 2 0 0 1 21 10v9a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2z";
        private const string HelpData = "M9.09 9a3 3 0 0 1 5.83 1c0 2-3 3-3 3 M12 17h.01";
        private const string RestartData = "M3 12a9 9 0 1 0 9-9 9.75 9.75 0 0 0-6.74 2.74L3 8 M3 3v5h5";
        private const string EyeData = "M2.062 12.348a1 1 0 0 1 0-.696 10.75 10.75 0 0 1 19.876 0 1 1 0 0 1 0 .696 10.75 10.75 0 0 1-19.876 0z M15 12A3 3 0 1 1 9 12A3 3 0 1 1 15 12z";
        private const string PencilData = "M21.174 6.812a1 1 0 0 0-3.986-3.987L3.842 16.174a2 2 0 0 0-.5.83l-1.321 4.352a.5.5 0 0 0 .623.622l4.353-1.32a2 2 0 0 0 .83-.497z M15 5l4 4";
        private const string BackData = "m12 19-7-7 7-7 M19 12H5";
        private const string NextData = "M5 12h14 M12 5l7 7-7 7";
        private const string PlayData = "M6 3L20 12L6 21z";
        private const string CheckData = "M20 6 9 17l-5-5";
        private const string StarData = "M12 2L14.47 8.6L21.51 8.91L15.99 13.3L17.88 20.09L12 16.2L6.12 20.09L8.01 13.3L2.49 8.91L9.53 8.6z";
        private const string SettingsData = "M14 17H5 M19 7h-9 M20 17A3 3 0 1 1 14 17A3 3 0 1 1 20 17z M10 7A3 3 0 1 1 4 7A3 3 0 1 1 10 7z";

        /// <summary>The kit's four 7-unit squares at 3.5 and 13.5, their corners rounded by 1.</summary>
        private const string LevelsData =
            "M4.5 3.5h5a1 1 0 0 1 1 1v5a1 1 0 0 1-1 1h-5a1 1 0 0 1-1-1v-5a1 1 0 0 1 1-1z"
            + " M14.5 3.5h5a1 1 0 0 1 1 1v5a1 1 0 0 1-1 1h-5a1 1 0 0 1-1-1v-5a1 1 0 0 1 1-1z"
            + " M4.5 13.5h5a1 1 0 0 1 1 1v5a1 1 0 0 1-1 1h-5a1 1 0 0 1-1-1v-5a1 1 0 0 1 1-1z"
            + " M14.5 13.5h5a1 1 0 0 1 1 1v5a1 1 0 0 1-1 1h-5a1 1 0 0 1-1-1v-5a1 1 0 0 1 1-1z";

        /// <summary>Lucide's lock: its body, an 18 x 11 square at 3, 11 with corners rounded by 2, then its shackle.</summary>
        private const string LockData = "M5 11h14a2 2 0 0 1 2 2v7a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2v-7a2 2 0 0 1 2-2z M7 11V7a5 5 0 0 1 10 0v4";

        private static readonly ReadOnlyArray<PathCommand> HomePath = PathData.Parse(HomeData);
        private static readonly ReadOnlyArray<PathCommand> HelpPath = PathData.Parse(HelpData);
        private static readonly ReadOnlyArray<PathCommand> RestartPath = PathData.Parse(RestartData);
        private static readonly ReadOnlyArray<PathCommand> EyePath = PathData.Parse(EyeData);
        private static readonly ReadOnlyArray<PathCommand> PencilPath = PathData.Parse(PencilData);
        private static readonly ReadOnlyArray<PathCommand> BackPath = PathData.Parse(BackData);
        private static readonly ReadOnlyArray<PathCommand> NextPath = PathData.Parse(NextData);
        private static readonly ReadOnlyArray<PathCommand> PlayPath = PathData.Parse(PlayData);
        private static readonly ReadOnlyArray<PathCommand> CheckPath = PathData.Parse(CheckData);
        private static readonly ReadOnlyArray<PathCommand> StarPath = PathData.Parse(StarData);
        private static readonly ReadOnlyArray<PathCommand> SettingsPath = PathData.Parse(SettingsData);
        private static readonly ReadOnlyArray<PathCommand> LevelsPath = PathData.Parse(LevelsData);
        private static readonly ReadOnlyArray<PathCommand> LockPath = PathData.Parse(LockData);

        /// <summary>The icon's outline on its 24-unit square.</summary>
        public static ReadOnlyArray<PathCommand> PathOf(Icon icon) => icon switch
        {
            Icon.Home => HomePath,
            Icon.Help => HelpPath,
            Icon.Restart => RestartPath,
            Icon.Eye => EyePath,
            Icon.Pencil => PencilPath,
            Icon.Back => BackPath,
            Icon.Next => NextPath,
            Icon.Play => PlayPath,
            Icon.Check => CheckPath,
            Icon.Star => StarPath,
            Icon.Settings => SettingsPath,
            Icon.Levels => LevelsPath,
            Icon.Lock => LockPath,
            _ => throw new ArgumentOutOfRangeException(nameof(icon), "There is no outline for this icon."),
        };
    }
}
