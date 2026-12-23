using System;
using CoveredLot.Core.Online;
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

        /// <summary>That a plate opens a page: the league's on the Daily Lot's page (Q199), the design's own chevron.</summary>
        Chevron,

        /// <summary>
        /// The eight signs a player can stand beside their name (<see cref="PlayerSign"/>), from here to Heart: Lucide's
        /// thumbs-up, hand, flag, coffee, moon, hard-hat, snail and heart.
        /// </summary>
        Thumb,
        Wave,
        Flag,
        Cup,
        Moon,
        Hat,
        Snail,
        Heart,
    }

    /// <summary>
    /// The outlines of the design's icons, as the prototype's inline SVG gives them on a 24-unit square: Lucide's house,
    /// circle-help's mark, rotate-ccw, eye, pencil, arrow-left, arrow-right, play, check, settings-2, lock and the players'
    /// eight signs, the design's own star, and the levels grid and the chevron of the versions' kit. Each of Lucide's
    /// separate paths starts with an absolute move here, as a relative one would count from the path before it, a circle is
    /// two arcs, a rounded square is four sides and four corner arcs, closed, a smooth curve has its first control point
    /// written out, and the eye's outline, which ends where it starts, is closed: left open, its two round ends overlap
    /// there, which shows as a brighter dot where Unity fades the icon (Insight with none left). The Client strokes or
    /// fills them at the widths the design sets at each place.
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

        /// <summary>The design's chevron (docs/design-q173/kit/kit.js).</summary>
        private const string ChevronData = "M9 5l7 7-7 7";

        private const string ThumbData = "M7 10v12 M15 5.88 14 10h5.83a2 2 0 0 1 1.92 2.56l-2.33 8A2 2 0 0 1 17.5 22H4a2 2 0 0 1-2-2v-8a2 2 0 0 1 2-2h2.76a2 2 0 0 0 1.79-1.11L12 2a3.13 3.13 0 0 1 3 3.88z";
        private const string WaveData = "M18 11V6a2 2 0 0 0-4 0 M14 10V4a2 2 0 0 0-4 0v2 M10 10.5V6a2 2 0 0 0-4 0v8 M18 8a2 2 0 1 1 4 0v6a8 8 0 0 1-8 8h-2c-2.8 0-4.5-.86-5.99-2.34l-3.6-3.6a2 2 0 0 1 2.83-2.82L7 15";
        private const string FlagData = "M4 15c0 0 1-1 4-1c3 0 5 2 8 2c3 0 4-1 4-1V3c0 0-1 1-4 1c-3 0-5-2-8-2c-3 0-4 1-4 1z M4 22v-7";
        private const string CupData = "M10 2v2 M14 2v2 M6 2v2 M16 8a1 1 0 0 1 1 1v8a4 4 0 0 1-4 4H7a4 4 0 0 1-4-4V9a1 1 0 0 1 1-1h14a4 4 0 1 1 0 8h-1";
        private const string MoonData = "M12 3a6 6 0 0 0 9 9 9 9 0 1 1-9-9z";

        /// <summary>Its brim is a 20 x 4 rounded square at 2, 15.</summary>
        private const string HatData = "M10 10V5a1 1 0 0 1 1-1h2a1 1 0 0 1 1 1v5 M14 6a6 6 0 0 1 6 6v3 M4 15v-3a6 6 0 0 1 6-6 M3 15h18a1 1 0 0 1 1 1v2a1 1 0 0 1-1 1H3a1 1 0 0 1-1-1v-2a1 1 0 0 1 1-1z";

        /// <summary>Its shell is a circle of 8 about 10, 13, with the whorl in it.</summary>
        private const string SnailData = "M2 13a6 6 0 1 0 12 0 4 4 0 1 0-8 0 2 2 0 0 0 4 0 M18 13A8 8 0 1 1 2 13A8 8 0 1 1 18 13z M2 21h12c4.4 0 8-3.6 8-8V7a2 2 0 1 0-4 0v6 M18 3 19.1 5.2 M22 3 20.9 5.2";
        private const string HeartData = "M19 14c1.49-1.46 3-3.21 3-5.5A5.5 5.5 0 0 0 16.5 3c-1.76 0-3 .5-4.5 2-1.5-1.5-2.74-2-4.5-2A5.5 5.5 0 0 0 2 8.5c0 2.3 1.5 4.05 3 5.5l7 7z";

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
        private static readonly ReadOnlyArray<PathCommand> ChevronPath = PathData.Parse(ChevronData);
        private static readonly ReadOnlyArray<PathCommand> ThumbPath = PathData.Parse(ThumbData);
        private static readonly ReadOnlyArray<PathCommand> WavePath = PathData.Parse(WaveData);
        private static readonly ReadOnlyArray<PathCommand> FlagPath = PathData.Parse(FlagData);
        private static readonly ReadOnlyArray<PathCommand> CupPath = PathData.Parse(CupData);
        private static readonly ReadOnlyArray<PathCommand> MoonPath = PathData.Parse(MoonData);
        private static readonly ReadOnlyArray<PathCommand> HatPath = PathData.Parse(HatData);
        private static readonly ReadOnlyArray<PathCommand> SnailPath = PathData.Parse(SnailData);
        private static readonly ReadOnlyArray<PathCommand> HeartPath = PathData.Parse(HeartData);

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
            Icon.Chevron => ChevronPath,
            Icon.Thumb => ThumbPath,
            Icon.Wave => WavePath,
            Icon.Flag => FlagPath,
            Icon.Cup => CupPath,
            Icon.Moon => MoonPath,
            Icon.Hat => HatPath,
            Icon.Snail => SnailPath,
            Icon.Heart => HeartPath,
            _ => throw new ArgumentOutOfRangeException(nameof(icon), "There is no outline for this icon."),
        };

        /// <summary>The icon of a player's sign.</summary>
        public static Icon Of(PlayerSign sign) => sign switch
        {
            PlayerSign.Thumb => Icon.Thumb,
            PlayerSign.Wave => Icon.Wave,
            PlayerSign.Flag => Icon.Flag,
            PlayerSign.Cup => Icon.Cup,
            PlayerSign.Moon => Icon.Moon,
            PlayerSign.Hat => Icon.Hat,
            PlayerSign.Snail => Icon.Snail,
            PlayerSign.Heart => Icon.Heart,
            _ => throw new ArgumentOutOfRangeException(nameof(sign), sign, "There is no icon for this sign."),
        };
    }
}
