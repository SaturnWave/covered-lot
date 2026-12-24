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
        public static string SettingsHeading => Say("Settings");

        /// <summary>The heading of how a piece is sent out (U18), as the design's settings panel names it.</summary>
        public static string SlideByHeading => Say("Slide by");

        /// <summary>A piece is sent out by a slide of the finger toward its nose: the default.</summary>
        public static string SlideByDrag => Say("Drag");

        /// <summary>A piece is sent out by a tap.</summary>
        public static string SlideByTap => Say("Tap");

        /// <summary>The heading of the motion speed, as the design's settings panel names it.</summary>
        public static string MotionSpeedHeading => Say("Motion speed");

        /// <summary>The step that slows the motions by 5 percent, down to 25 percent of the design's speed.</summary>
        public static string Slower => Say("Slower");

        /// <summary>The step that speeds the motions up by 5 percent, up to 150 percent of the design's speed.</summary>
        public static string Faster => Say("Faster");

        /// <summary>The heading of reduce motion, as the design's settings panel names it.</summary>
        public static string ReduceMotionHeading => Say("Reduce motion");

        /// <summary>Reduce motion is off: the motions play in full, the default.</summary>
        public static string ReduceMotionOff => SwitchOff;

        /// <summary>Reduce motion is on: a motion lasts at most 120 ms, and the stage fades in place of flights.</summary>
        public static string ReduceMotionOn => SwitchOn;

        /// <summary>The heading of whether the game's effects sound (P15 item 3).</summary>
        public static string SoundHeading => Say("Sound");

        /// <summary>No effect sounds.</summary>
        public static string SoundOff => SwitchOff;

        /// <summary>The effects sound: the default.</summary>
        public static string SoundOn => SwitchOn;

        /// <summary>The heading of whether the music plays (P15 item 3), apart from the effects.</summary>
        public static string MusicHeading => Say("Music");

        /// <summary>No music plays.</summary>
        public static string MusicOff => SwitchOff;

        /// <summary>The music plays, softer still over a lot: the default.</summary>
        public static string MusicOn => SwitchOn;

        /// <summary>The heading of whether the Daily Lot's page shows the days in a row (Q103), shown once the player knows that page.</summary>
        public static string StreakHeading => Say("Daily streak");

        /// <summary>The page shows the totals alone.</summary>
        public static string StreakOff => SwitchOff;

        /// <summary>The page shows the days in a row, the default.</summary>
        public static string StreakOn => SwitchOn;

        /// <summary>The heading of whether the player is in the league (Q190), shown once they have been told how it works.</summary>
        public static string LeagueHeading => Say("League");

        /// <summary>The player stays out of the league, and leaves it if they were in.</summary>
        public static string LeagueOff => SwitchOff;

        /// <summary>The player is in the league.</summary>
        public static string LeagueOn => SwitchOn;

        /// <summary>The heading of whether the player is shown and offered the ready-made lines after a duel (Q232), shown once they know the duels.</summary>
        public static string LinesHeading => Say("Duel lines");

        /// <summary>None are shown or offered.</summary>
        public static string LinesOff => SwitchOff;

        /// <summary>They are, the default.</summary>
        public static string LinesOn => SwitchOn;

        /// <summary>The motion speed in percent of the design's speed: "100%", "25%", "150%".</summary>
        public static string SpeedText(MotionSpeed speed) => Percent(speed.Percent);

        /// <summary>The two choices of every switch of the settings, shown in capitals: motion, sound, music, streak, league and lines.</summary>
        private static string SwitchOff => Say("Off");

        private static string SwitchOn => Say("On");
    }
}
