using CoveredLot.Core.Settings;

namespace CoveredLot.Core
{
    /// <summary>
    /// The settings screen's words (P12 item 11): its heading, and for each of the three settings the user's design
    /// gives (U18: how a piece is sent out, the motion speed and reduce motion) the name the design's settings panel
    /// gives it and the words of its choices, with the switches for the sounds, the music, the streak, the league and
    /// the duels' lines after them. The user's design shows no such screen, so these are plain words for the greybox;
    /// the user decides the final ones in P15, item 0 (Q128). Every word keeps the text rules, which allow printable
    /// ASCII only, so the speed reads in percent rather than as the design's 1.00×, and its steps are words rather than
    /// signs.
    /// </summary>
    public static partial class Copy
    {
        /// <summary>The settings screen's heading, which the plate that opens it shows too.</summary>
        public const string SettingsHeading = "Settings";

        /// <summary>The heading of how a piece is sent out (U18), as the design's settings panel names it.</summary>
        public const string SlideByHeading = "Slide by";

        /// <summary>A piece is sent out by a slide of the finger toward its nose: the default.</summary>
        public const string SlideByDrag = "Drag";

        /// <summary>A piece is sent out by a tap.</summary>
        public const string SlideByTap = "Tap";

        /// <summary>The heading of the motion speed, as the design's settings panel names it.</summary>
        public const string MotionSpeedHeading = "Motion speed";

        /// <summary>The step that slows the motions by 5 percent, down to 25 percent of the design's speed.</summary>
        public const string Slower = "Slower";

        /// <summary>The step that speeds the motions up by 5 percent, up to 150 percent of the design's speed.</summary>
        public const string Faster = "Faster";

        /// <summary>The heading of reduce motion, as the design's settings panel names it.</summary>
        public const string ReduceMotionHeading = "Reduce motion";

        /// <summary>Reduce motion is off: the motions play in full, the default.</summary>
        public const string ReduceMotionOff = "Off";

        /// <summary>Reduce motion is on: a motion lasts at most 120 ms, and the stage fades in place of flights.</summary>
        public const string ReduceMotionOn = "On";

        /// <summary>The heading of whether the game's effects sound (P15 item 3).</summary>
        public const string SoundHeading = "Sound";

        /// <summary>No effect sounds.</summary>
        public const string SoundOff = "Off";

        /// <summary>The effects sound: the default.</summary>
        public const string SoundOn = "On";

        /// <summary>The heading of whether the music plays (P15 item 3), apart from the effects.</summary>
        public const string MusicHeading = "Music";

        /// <summary>No music plays.</summary>
        public const string MusicOff = "Off";

        /// <summary>The music plays, softer still over a lot: the default.</summary>
        public const string MusicOn = "On";

        /// <summary>The heading of whether the Daily Lot's page shows the days in a row (Q103), shown once the player knows that page.</summary>
        public const string StreakHeading = "Daily streak";

        /// <summary>The page shows the totals alone.</summary>
        public const string StreakOff = "Off";

        /// <summary>The page shows the days in a row, the default.</summary>
        public const string StreakOn = "On";

        /// <summary>The heading of whether the player is in the league (Q190), shown once they have been told how it works.</summary>
        public const string LeagueHeading = "League";

        /// <summary>The player stays out of the league, and leaves it if they were in.</summary>
        public const string LeagueOff = "Off";

        /// <summary>The player is in the league.</summary>
        public const string LeagueOn = "On";

        /// <summary>The heading of whether the player is shown and offered the ready-made lines after a duel (Q232), shown once they know the duels.</summary>
        public const string LinesHeading = "Duel lines";

        /// <summary>None are shown or offered.</summary>
        public const string LinesOff = "Off";

        /// <summary>They are, the default.</summary>
        public const string LinesOn = "On";

        /// <summary>The motion speed in percent of the design's speed: "100%", "25%", "150%".</summary>
        public static string SpeedText(MotionSpeed speed) => Number(speed.Percent) + "%";
    }
}
